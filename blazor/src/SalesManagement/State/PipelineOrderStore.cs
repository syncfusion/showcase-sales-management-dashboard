// Mirrors the reference ui/pipelineOrderStore.ts: the viewer's card arrangement on the order pipeline. It is a view
// preference, not business data, so it is kept per tab beside the session's demo edits and cleared by Reset.
using System.Text.Json;
using Microsoft.JSInterop;
using SalesManagement.Domain;

namespace SalesManagement.State;

public sealed class PipelineOrderStore(IJSRuntime js)
{
    private const string Key = "oexl-sales:pipeline-order:v1";
    private bool loaded;

    public IReadOnlyDictionary<OrderStatus, IReadOnlyList<int>> Current { get; private set; } = new Dictionary<OrderStatus, IReadOnlyList<int>>();
    public event Action? Changed;

    public async Task EnsureLoadedAsync()
    {
        if (loaded) return;
        loaded = true;
        try
        {
            var raw = await js.InvokeAsync<string?>("salesApp.storageGet", "session", Key);
            if (!string.IsNullOrEmpty(raw))
                Current = JsonSerializer.Deserialize<Dictionary<OrderStatus, IReadOnlyList<int>>>(raw, Json.Options) ?? new();
        }
        catch (JsonException) { Current = new Dictionary<OrderStatus, IReadOnlyList<int>>(); }
    }

    public async Task SetAsync(Func<IReadOnlyDictionary<OrderStatus, IReadOnlyList<int>>, IReadOnlyDictionary<OrderStatus, IReadOnlyList<int>>> update)
    {
        Current = update(Current);
        // Storage unavailable: the arrangement lasts until the page is reloaded.
        if (Current.Count > 0) await js.InvokeAsync<bool>("salesApp.storageSet", "session", Key, JsonSerializer.Serialize(Current, Json.Options));
        else await js.InvokeVoidAsync("salesApp.storageRemove", "session", Key);
        Changed?.Invoke();
    }

    public Task ClearAsync() => SetAsync(_ => new Dictionary<OrderStatus, IReadOnlyList<int>>());
}
