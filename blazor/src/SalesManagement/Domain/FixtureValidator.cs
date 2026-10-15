// Mirrors the reference's src/domain/validateFixtures.ts

namespace SalesManagement.Domain;

public static class FixtureValidator
{
    private static readonly string[] Req =
        ["jobTitles", "employees", "outlets", "clients", "productCategories", "products", "orders", "orderItems", "appointments"];

    private static object? ListOf(SalesData d, string k) => k switch
    {
        "jobTitles" => d.JobTitles,
        "employees" => d.Employees,
        "outlets" => d.Outlets,
        "clients" => d.Clients,
        "productCategories" => d.ProductCategories,
        "products" => d.Products,
        "orders" => d.Orders,
        "orderItems" => d.OrderItems,
        "appointments" => d.Appointments,
        _ => null,
    };

    private static IEnumerable<int> IdsOf(SalesData d, string k) => k switch
    {
        "jobTitles" => d.JobTitles.Select(r => r.Id),
        "employees" => d.Employees.Select(r => r.Id),
        "outlets" => d.Outlets.Select(r => r.Id),
        "clients" => d.Clients.Select(r => r.Id),
        "productCategories" => d.ProductCategories.Select(r => r.Id),
        "products" => d.Products.Select(r => r.Id),
        "orders" => d.Orders.Select(r => r.Id),
        "orderItems" => d.OrderItems.Select(r => r.Id),
        "appointments" => d.Appointments.Select(r => r.Id),
        _ => [],
    };

    /// <summary>Structural and business checks run once at load. Returns human-readable problems; empty means valid.</summary>
    public static IReadOnlyList<string> ValidateFixtures(SalesData d)
    {
        var p = new List<string>();
        if (d.Manifest?.SchemaVersion != 1)
            p.Add($"Unsupported schema version {(d.Manifest is null ? "undefined" : d.Manifest.SchemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture))}.");
        foreach (var k in Req) if (ListOf(d, k) is null) p.Add($"{k} is missing or not a list.");
        if (p.Count > 0) return p;
        foreach (var k in Req)
        {
            var ids = new HashSet<int>();
            foreach (var id in IdsOf(d, k))
            {
                if (id <= 0 || ids.Contains(id)) { p.Add($"{k} has an invalid or duplicate id {id}."); break; }
                ids.Add(id);
            }
        }
        var idSets = Req.ToDictionary(k => k, k => IdsOf(d, k).ToHashSet());
        bool Has(string k, int id) => idSets[k].Contains(id);
        if (d.Employees.Count(e => e.ReportsToId is null) != 1) p.Add("Exactly one employee must have no manager.");
        foreach (var o in d.Outlets)
            if (!Types.Locations.Contains(o.Location)) p.Add($"Outlet {o.Id} has unknown location {o.Location}.");
        foreach (var c in d.Clients)
            if (!Has("outlets", c.OutletId)) p.Add($"Client {c.Id} references missing outlet {c.OutletId}.");
        foreach (var pr in d.Products)
            if (!(pr.Price > 0) || !Has("productCategories", pr.CategoryId)) p.Add($"Product {pr.Id} is invalid.");
        var items = new Dictionary<int, (double Price, int Qty)>();
        foreach (var it in d.OrderItems)
        {
            if (!Has("products", it.ProductId)) p.Add($"Order item {it.Id} references missing product.");
            if (Types.Round2(it.UnitPrice * it.Qty) != it.Price) p.Add($"Order item {it.Id} price does not equal unit price × quantity.");
            var t = items.TryGetValue(it.OrderId, out var v) ? v : (0d, 0);
            items[it.OrderId] = (Types.Round2(t.Item1 + it.Price), t.Item2 + it.Qty);
        }
        foreach (var o in d.Orders)
        {
            if (!Types.OrderStatuses.Contains(o.Status)) p.Add($"Order {o.Id} has unknown status.");
            if (!Has("clients", o.ClientId) || !Has("employees", o.EmployeeId)) p.Add($"Order {o.Id} references a missing client or employee.");
            if (!items.TryGetValue(o.Id, out var t) || t.Price != o.Price || t.Qty != o.Qty) p.Add($"Order {o.Id} totals do not match its lines.");
        }
        foreach (var a in d.Appointments)
            if (string.CompareOrdinal(a.EndTime, a.StartTime) <= 0) p.Add($"Appointment {a.Id} ends before it starts.");
        return p.Take(20).ToList();
    }
}
