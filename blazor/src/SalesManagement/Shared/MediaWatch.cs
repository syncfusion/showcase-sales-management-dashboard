namespace SalesManagement.Shared;

/// <summary>Result of salesApp.watchMedia: the watch id (for unwatch) and whether the query matches now.</summary>
public sealed record MediaWatch(int Id, bool Matches);
