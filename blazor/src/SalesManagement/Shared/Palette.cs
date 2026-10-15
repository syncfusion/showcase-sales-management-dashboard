// Colour values for what Syncfusion Charts draw in SVG, which takes values, not CSS variables. Mirrors the
// reference ui/palette.ts (factory bds-sales-crm.tokens.css 1.3.0). Colour that only tells categories apart
// uses Series, never the status tones; charts take ChartTheme for the frame and their data colours from here.
using SalesManagement.State;

namespace SalesManagement.Shared;

public sealed record Palette(string Success, string Warning, string Danger, string Info, string Neutral, string Reference, IReadOnlyList<string> Series)
{
    private static readonly Palette Light = new("#027a48", "#b54708", "#b42318", "#175cd3", "#667085", "#667085",
        ["#3b82f6", "#0d9488", "#a21caf", "#334155", "#0369a1", "#0891b2", "#a855f7", "#4f46e5"]);
    private static readonly Palette Dark = new("#86efac", "#fbbf24", "#fca5a5", "#93c5fd", "#94a3b8", "#94a3b8",
        ["#3b82f6", "#2dd4bf", "#e879f9", "#64748b", "#0ea5e9", "#22d3ee", "#a855f7", "#6366f1"]);

    public static Palette For(AppTheme theme) => theme == AppTheme.Dark ? Dark : Light;

    /// <summary>The Syncfusion chart theme for the frame (axis labels, gridlines, tooltip, legend text).</summary>
    public static Syncfusion.Blazor.Theme ChartTheme(AppTheme theme) =>
        theme == AppTheme.Dark ? Syncfusion.Blazor.Theme.Tailwind3Dark : Syncfusion.Blazor.Theme.Tailwind3;
}
