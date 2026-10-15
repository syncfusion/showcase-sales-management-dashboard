// Mirrors the reference state/SalesStore.tsx: loads the shipped JSON baseline once, applies the stored overlay, runs
// pure commands against the current data and commits only successful ones, saving the overlay after each change.
using System.Net.Http;
using SalesManagement.Data;
using SalesManagement.Domain;

namespace SalesManagement.State;

public enum LoadStatus { Loading, Error, Ready }

public sealed class SalesStore(HttpClient http, IClock clock, BrowserStorage storage)
{
    private SalesData? baseline;
    private int attempt;

    public LoadStatus Status { get; private set; } = LoadStatus.Loading;
    public string? ErrorMessage { get; private set; }
    public SalesData? Data { get; private set; }
    public string? StorageWarning { get; private set; }
    public PersistenceKind PersistenceKind => storage.Kind;
    public IClock Clock => clock;

    /// <summary>Raised after any change of status, data or warning.</summary>
    public event Action? Changed;

    public async Task LoadAsync()
    {
        var mine = ++attempt;
        Status = LoadStatus.Loading;
        Changed?.Invoke();
        try
        {
            var texts = await Task.WhenAll(FixtureParser.Files.Select(async name =>
            {
                using var res = await http.GetAsync($"data/{name}.json");
                if (!res.IsSuccessStatusCode) throw new FixtureException(FixtureParser.LoadFailedMessage(name, (int)res.StatusCode));
                return (name, text: await res.Content.ReadAsStringAsync());
            }));
            var loaded = FixtureParser.Parse(texts.ToDictionary(t => t.name, t => t.text), clock.Now);
            var overlay = await storage.LoadAsync(loaded.Manifest.FixtureVersion);
            if (mine != attempt) return;
            baseline = loaded;
            Data = overlay is null ? loaded : OverlayOps.ApplyOverlay(loaded, overlay);
            Status = LoadStatus.Ready;
        }
        catch (Exception e)
        {
            if (mine != attempt) return;
            Status = LoadStatus.Error;
            ErrorMessage = e is FixtureException ? e.Message : "The demo data could not be loaded.";
        }
        Changed?.Invoke();
    }

    public Task RetryAsync() => LoadAsync();

    /// <summary>Runs a pure command against current data; commits only when it succeeds.</summary>
    public async Task<Result<T>> RunAsync<T>(Func<SalesData, DateTime, Result<T>> command)
    {
        if (Data is null || baseline is null)
            return Result<T>.Fail(new ValidationError(ErrorCodes.UnknownOrder, null, "Data is still loading."));
        var result = command(Data, clock.Now);
        if (result.Ok && result.Data is not null)
        {
            Data = result.Data;
            StorageWarning = await storage.SaveAsync(baseline.Manifest.FixtureVersion, OverlayOps.DiffOverlay(baseline, Data));
            Changed?.Invoke();
        }
        return result;
    }

    public async Task ResetAsync()
    {
        if (baseline is null) return;
        await storage.ClearAsync(baseline.Manifest.FixtureVersion);
        Data = baseline;
        StorageWarning = null;
        Changed?.Invoke();
    }

    /// <summary>Orders added, statuses changed, plus one for each edited list (employees, appointments).</summary>
    public int ChangeCount
    {
        get
        {
            if (baseline is null || Data is null || ReferenceEquals(baseline, Data)) return 0;
            var o = OverlayOps.DiffOverlay(baseline, Data);
            return o.AddedOrders.Count + o.StatusChanges.Count + (o.Employees is null ? 0 : 1) + (o.Appointments is null ? 0 : 1);
        }
    }
}
