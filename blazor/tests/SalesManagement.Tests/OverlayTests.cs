// Mirrors the reference's src/state/overlay.test.ts
using System.Text.Json;
using SalesManagement.Domain;
using SalesManagement.State;
using static SalesManagement.Tests.TestFixture;

namespace SalesManagement.Tests;

public class OverlayTests
{
    [Fact]
    public void Round_trips_created_orders_and_status_changes_over_the_baseline()
    {
        var @base = MiniFixture();
        var a = Commands.CreateOrder(@base, new OrderDraft(5, 1, [new(3, 1)]), Clock);
        Assert.True(a.Ok);
        var b = Commands.MoveOrderStatus(a.Data!, 3, OrderStatus.Shipped, Clock);
        Assert.True(b.Ok);
        var json = JsonSerializer.Serialize(OverlayOps.DiffOverlay(@base, b.Data!), Json.Options);
        var overlay = JsonSerializer.Deserialize<Overlay>(json, Json.Options)!;
        var restored = OverlayOps.ApplyOverlay(@base, overlay);
        Assert.Equal(b.Data!.Orders, restored.Orders);
        Assert.Equal(b.Data!.OrderItems, restored.OrderItems);
        Assert.Equal(3, @base.Orders.Count); // baseline untouched
        // Same JSON shape as the React app writes to sessionStorage.
        Assert.Equal(
            """{"addedOrders":[{"id":4,"orderDateTime":"2026-10-06T12:00:00","employeeId":5,"clientId":1,"price":240,"qty":1,"status":"New","statusChangedAt":"2026-10-06T12:00:00"}],"addedItems":[{"id":5,"orderId":4,"productId":3,"qty":1,"unitPrice":240,"price":240}],"statusChanges":{"3":{"status":"Shipped","statusChangedAt":"2026-10-06T12:00:00"}},"employees":null,"appointments":null}""",
            json);
    }

    [Fact]
    public void Empty_overlay_returns_the_baseline()
    {
        var @base = MiniFixture();
        Assert.Equal(@base.Orders, OverlayOps.ApplyOverlay(@base, Overlay.Empty()).Orders);
    }
}
