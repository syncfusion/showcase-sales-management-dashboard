// Mirrors the reference ui/theme.tsx: exactly light and dark, kept in localStorage['oexl-theme'], with the
// Syncfusion stylesheet swapped by wwwroot/js/app.js (Blazor ships the two themes as separate files).
using Microsoft.JSInterop;

namespace SalesManagement.State;

public enum AppTheme { Light, Dark }

public sealed class ThemeService(IJSRuntime js)
{
    public AppTheme Theme { get; private set; } = AppTheme.Light;
    public event Action? Changed;

    /// <summary>Reads the theme the inline script in index.html applied before first paint.</summary>
    public void Initialize()
    {
        // Synchronous (WebAssembly in-process interop), so the first render already uses the right theme.
        Theme = ((IJSInProcessRuntime)js).Invoke<string>("salesApp.currentTheme") == "dark" ? AppTheme.Dark : AppTheme.Light;
    }

    public async Task ToggleAsync()
    {
        Theme = Theme == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark;
        await js.InvokeVoidAsync("salesApp.applyTheme", Theme == AppTheme.Dark ? "dark" : "light");
        Changed?.Invoke();
    }

    /// <summary>Resolved value of a CSS token on &lt;html&gt; (SVG attributes cannot use CSS variables).</summary>
    public ValueTask<string> ReadTokenAsync(string name) => js.InvokeAsync<string>("salesApp.readToken", name);
}
