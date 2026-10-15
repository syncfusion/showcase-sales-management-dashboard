namespace SalesManagement.Pages.Dashboard;

/// <summary>One point on a category axis (a month, a location or a person).</summary>
public sealed record ChartPoint(string X, double Y);

/// <summary>One series of a category chart (reference charts.tsx SeriesSpec, with its own points).</summary>
public sealed record SeriesSpec(string Name, string Color, IReadOnlyList<ChartPoint> Points);

/// <summary>One doughnut slice, largest first; Text is its share and Tip the tooltip text.</summary>
public sealed record SliceRow(string Label, double Value, string Text, string Color, string Tip);
