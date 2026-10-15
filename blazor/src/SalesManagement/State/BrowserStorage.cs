// The persistence adapters of the reference state/persistence.ts, over sessionStorage ("session", the public default)
// or localStorage ("browser", customer persistence) through wwwroot/js/app.js. Storage can be unavailable or full;
// every call degrades to keeping changes in memory.
using Microsoft.JSInterop;

namespace SalesManagement.State;

public enum PersistenceKind { Session, Browser }

public sealed class BrowserStorage(IJSRuntime js, PersistenceKind kind)
{
    public PersistenceKind Kind { get; } = kind;
    private string Area => Kind == PersistenceKind.Browser ? "browser" : "session";

    public async Task<Overlay?> LoadAsync(string fixtureVersion)
    {
        // Drop overlays written against another fixture version (stale-dataset invalidation).
        await js.InvokeVoidAsync("salesApp.storageRemoveOthers", Area, Persistence.Prefix, Persistence.KeyFor(fixtureVersion));
        return Persistence.Deserialize(await js.InvokeAsync<string?>("salesApp.storageGet", Area, Persistence.KeyFor(fixtureVersion)));
    }

    /// <summary>Returns the warning to show when the change could not be stored, or null.</summary>
    public async Task<string?> SaveAsync(string fixtureVersion, Overlay overlay)
    {
        var ok = await js.InvokeAsync<bool>("salesApp.storageSet", Area, Persistence.KeyFor(fixtureVersion), Persistence.Serialize(overlay));
        return ok ? null : Persistence.StorageFullMessage;
    }

    public Task ClearAsync(string fixtureVersion) => js.InvokeVoidAsync("salesApp.storageRemove", Area, Persistence.KeyFor(fixtureVersion)).AsTask();
}
