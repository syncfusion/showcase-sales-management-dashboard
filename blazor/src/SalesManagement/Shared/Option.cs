namespace SalesManagement.Shared;

/// <summary>A value and its visible text, for DropDownList and ComboBox data sources.</summary>
public sealed record Option<T>(T Value, string Text);
