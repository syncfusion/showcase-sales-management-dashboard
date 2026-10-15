// Mirrors the reference's src/state/persistence.ts (Overlay, emptyOverlay, key rules) and the reference's src/state/overlay.ts
using System.Text.Json;
using SalesManagement.Domain;

namespace SalesManagement.State;

public sealed record StatusChange
{
    public OrderStatus Status { get; init; }
    public string StatusChangedAt { get; init; } = "";
}

/// <summary>Private changes layered over the immutable shipped baseline.</summary>
public sealed record Overlay
{
    public IReadOnlyList<Order> AddedOrders { get; init; } = [];
    public IReadOnlyList<OrderItem> AddedItems { get; init; } = [];
    /// <summary>Keyed by order id; serializes as {"3": {status, statusChangedAt}}.</summary>
    public IReadOnlyDictionary<int, StatusChange> StatusChanges { get; init; } = new Dictionary<int, StatusChange>();
    /// <summary>null = unchanged from the baseline.</summary>
    public IReadOnlyList<Employee>? Employees { get; init; }
    /// <summary>null = unchanged from the baseline.</summary>
    public IReadOnlyList<Appointment>? Appointments { get; init; }

    public static Overlay Empty() => new();
}

/// <summary>Storage-key and serialization rules of persistence.ts, without any browser access (the UI does that via JS interop).</summary>
public static class Persistence
{
    public const string Prefix = "oexl-sales:v1:";
    public const string StorageFullMessage = "Your browser storage is full, so changes will last only until you leave this page.";

    /// <summary>The storage key for a fixture version.</summary>
    public static string KeyFor(string fixtureVersion) => Prefix + fixtureVersion;

    /// <summary>True for an overlay written against another fixture version (stale-dataset invalidation: remove it on load).</summary>
    public static bool IsStaleKey(string? key, string fixtureVersion) =>
        key is not null && key.StartsWith(Prefix, StringComparison.Ordinal) && key != Prefix + fixtureVersion;

    public static string Serialize(Overlay overlay) => JsonSerializer.Serialize(overlay, Json.Options);

    /// <summary>Parses a stored overlay over emptyOverlay() defaults; null when absent or unreadable.</summary>
    public static Overlay? Deserialize(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        try
        {
            var o = JsonSerializer.Deserialize<Overlay>(raw, Json.Options);
            if (o is null) return null;
            return o with
            {
                AddedOrders = o.AddedOrders ?? [],
                AddedItems = o.AddedItems ?? [],
                StatusChanges = o.StatusChanges ?? new Dictionary<int, StatusChange>(),
            };
        }
        catch (Exception) { return null; }
    }
}

public static class OverlayOps
{
    public static SalesData ApplyOverlay(SalesData @base, Overlay o)
    {
        var orders = @base.Orders.Concat(o.AddedOrders)
            .Select(ord => o.StatusChanges.TryGetValue(ord.Id, out var c) ? ord with { Status = c.Status, StatusChangedAt = c.StatusChangedAt } : ord)
            .ToList();
        return @base with
        {
            Orders = orders,
            OrderItems = o.AddedItems.Count > 0 ? [.. @base.OrderItems, .. o.AddedItems] : @base.OrderItems,
            Employees = o.Employees ?? @base.Employees,
            Appointments = o.Appointments ?? @base.Appointments,
        };
    }

    /// <summary>Derives the overlay that turns <paramref name="base"/> into <paramref name="next"/> (orders/items are append-only).</summary>
    public static Overlay DiffOverlay(SalesData @base, SalesData next)
    {
        var baseOrderIds = @base.Orders.Select(x => x.Id).ToHashSet();
        var baseItemIds = @base.OrderItems.Select(x => x.Id).ToHashSet();
        var baseById = new Dictionary<int, Order>();
        foreach (var x in @base.Orders) baseById[x.Id] = x;
        var statusChanges = new SortedDictionary<int, StatusChange>(); // JS objects list integer keys in ascending order
        foreach (var ord in next.Orders)
        {
            if (baseById.TryGetValue(ord.Id, out var b) && (b.Status != ord.Status || b.StatusChangedAt != ord.StatusChangedAt))
                statusChanges[ord.Id] = new StatusChange { Status = ord.Status, StatusChangedAt = ord.StatusChangedAt };
        }
        return new Overlay
        {
            AddedOrders = next.Orders.Where(x => !baseOrderIds.Contains(x.Id)).ToList(),
            AddedItems = next.OrderItems.Where(x => !baseItemIds.Contains(x.Id)).ToList(),
            StatusChanges = statusChanges.Where(kv => baseOrderIds.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value),
            Employees = ReferenceEquals(next.Employees, @base.Employees) ? null : next.Employees,
            Appointments = ReferenceEquals(next.Appointments, @base.Appointments) ? null : next.Appointments,
        };
    }
}
