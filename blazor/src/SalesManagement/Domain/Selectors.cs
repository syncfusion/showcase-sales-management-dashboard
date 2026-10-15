// Mirrors the reference's src/domain/selectors.ts
using System.Globalization;
using System.Runtime.CompilerServices;

namespace SalesManagement.Domain;

public sealed class Lookups
{
    public required IReadOnlyDictionary<int, Employee> Employee { get; init; }
    public required IReadOnlyDictionary<int, Location> ClientOutletLocation { get; init; }
    public required IReadOnlyDictionary<int, int> ProductCategory { get; init; }
    public required IReadOnlyDictionary<int, IReadOnlyList<OrderItem>> ItemsByOrder { get; init; }
}

public sealed record Kpis(double Gross, int Units, int Orders, double AvgOrderValue);

public sealed record KeyValue(string Key, string Label, double Value);

/// <summary>Units by category for one location. Category keys are <c>c&lt;id&gt;</c> (e.g. "c2"), in category order.</summary>
public sealed class CategoryRow
{
    public CategoryRow(Location location, IEnumerable<string> keys)
    {
        Location = location;
        foreach (var k in keys) _values[k] = 0;
    }
    private readonly Dictionary<string, int> _values = new();
    public Location Location { get; }
    /// <summary>Category key ("c1"…) to units.</summary>
    public IReadOnlyDictionary<string, int> Values => _values;
    public int this[string key]
    {
        get => _values.TryGetValue(key, out var v) ? v : 0;
        internal set => _values[key] = value;
    }
}

/// <summary>Units per location for one month (YYYY-MM).</summary>
public sealed class MonthLocationRow
{
    public MonthLocationRow(string month) => Month = month;
    public string Month { get; }
    public int TX { get; internal set; }
    public int CA { get; internal set; }
    public int NY { get; internal set; }
    public int WA { get; internal set; }
    public int this[Location l]
    {
        get => l switch { Location.TX => TX, Location.CA => CA, Location.NY => NY, _ => WA };
        internal set { switch (l) { case Location.TX: TX = value; break; case Location.CA: CA = value; break; case Location.NY: NY = value; break; default: WA = value; break; } }
    }
}

public sealed record OrderRowItem(int ProductId, string ProductName, int Qty, double UnitPrice, double Price);

public sealed record OrderRow
{
    public int Id { get; init; }
    public string OrderDateTime { get; init; } = "";
    public DateTime Date { get; init; }
    public OrderStatus Status { get; init; }
    public string StatusChangedAt { get; init; } = "";
    public int ClientId { get; init; }
    public string ClientName { get; init; } = "";
    public string OutletName { get; init; } = "";
    public Location Location { get; init; }
    public int EmployeeId { get; init; }
    public string RepName { get; init; } = "";
    public int Lines { get; init; }
    public int Qty { get; init; }
    public double Price { get; init; }
    public IReadOnlyList<OrderRowItem> Items { get; init; } = [];
}

public sealed record OrgNode(string Id, string? ParentId, string Name, string Title, string ImagePath, int TeamSize, string Email);

public static class Selectors
{
    private static readonly ConditionalWeakTable<SalesData, Lookups> LookupCache = new();

    /// <summary>String.prototype.localeCompare stand-in (culture-aware, invariant culture).</summary>
    internal static int LocaleCompare(string a, string b) => CultureInfo.InvariantCulture.CompareInfo.Compare(a, b, CompareOptions.None);

    public static Lookups Lookups(SalesData data) => LookupCache.GetValue(data, Build);

    private static Lookups Build(SalesData data)
    {
        var outletLoc = new Dictionary<int, Location>();
        foreach (var o in data.Outlets) outletLoc[o.Id] = o.Location;
        var itemsByOrder = new Dictionary<int, List<OrderItem>>();
        foreach (var it in data.OrderItems)
        {
            if (itemsByOrder.TryGetValue(it.OrderId, out var list)) list.Add(it); else itemsByOrder[it.OrderId] = [it];
        }
        var employee = new Dictionary<int, Employee>();
        foreach (var e in data.Employees) employee[e.Id] = e;
        var clientLoc = new Dictionary<int, Location>();
        foreach (var c in data.Clients) if (outletLoc.TryGetValue(c.OutletId, out var l)) clientLoc[c.Id] = l;
        var productCategory = new Dictionary<int, int>();
        foreach (var p in data.Products) productCategory[p.Id] = p.CategoryId;
        return new Lookups
        {
            Employee = employee,
            ClientOutletLocation = clientLoc,
            ProductCategory = productCategory,
            ItemsByOrder = itemsByOrder.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<OrderItem>)kv.Value),
        };
    }

    public static RoleCode? RoleOf(SalesData data, int employeeId)
    {
        var jobTitleId = data.Employees.FirstOrDefault(e => e.Id == employeeId)?.JobTitleId;
        if (jobTitleId is null) return null;
        return data.JobTitles.FirstOrDefault(j => j.Id == jobTitleId)?.Code;
    }

    public static IReadOnlyList<Employee> DirectReports(SalesData data, int leadId) =>
        data.Employees.Where(e => e.ReportsToId == leadId).OrderBy(e => e.LastName, Comparer<string>.Create(LocaleCompare)).ToList();

    public static IReadOnlyList<Employee> TeamLeads(SalesData data) => data.Employees.Where(e => RoleOf(data, e.Id) == RoleCode.TL).ToList();
    public static IReadOnlyList<Employee> SalesReps(SalesData data) => data.Employees.Where(e => RoleOf(data, e.Id) == RoleCode.SR).ToList();
    public static string FullName(Employee e) => $"{e.FirstName} {e.LastName}";
    public static string FullName(string firstName, string lastName) => $"{firstName} {lastName}";

    /// <summary>Orders counted by analytics: in scope and not cancelled (BR5, contract status rule).</summary>
    public static IReadOnlyList<Order> ScopedOrders(SalesData data, Scope scope)
    {
        var live = data.Orders.Where(o => o.Status != OrderStatus.Cancelled);
        switch (scope)
        {
            case CompanyScope: return live.ToList();
            case RepScope r: return live.Where(o => o.EmployeeId == r.RepId).ToList();
            case TeamScope t:
                var team = DirectReports(data, t.LeadId).Select(e => e.Id).ToHashSet();
                return live.Where(o => team.Contains(o.EmployeeId)).ToList();
            default: throw new ArgumentOutOfRangeException(nameof(scope));
        }
    }

    private static List<Order> InWindow(IEnumerable<Order> orders, DateTime now)
    {
        var months = Dates.TrailingMonths(now).ToHashSet();
        return orders.Where(o => months.Contains(Dates.MonthKey(o.OrderDateTime)) && Dates.ParseLocal(o.OrderDateTime) <= now).ToList();
    }

    private static IEnumerable<(OrderItem Item, Order Order)> ScopedItems(SalesData data, IEnumerable<Order> orders)
    {
        var itemsByOrder = Lookups(data).ItemsByOrder;
        return orders.SelectMany(o => (itemsByOrder.TryGetValue(o.Id, out var l) ? l : []).Select(it => (it, o)));
    }

    public static Kpis Kpis(SalesData data, Scope scope, DateTime now)
    {
        var orders = InWindow(ScopedOrders(data, scope), now);
        var gross = Types.Round2(orders.Aggregate(0d, (s, o) => s + o.Price));
        var units = orders.Sum(o => o.Qty);
        return new Kpis(gross, units, orders.Count, orders.Count > 0 ? Types.Round2(gross / orders.Count) : 0);
    }

    /// <summary>Units by location × category; every location and category present. Category keys are <c>c&lt;id&gt;</c>.</summary>
    public static IReadOnlyList<CategoryRow> UnitsByLocationCategory(SalesData data, Scope scope, DateTime now)
    {
        var l = Lookups(data);
        var keys = data.ProductCategories.Select(c => $"c{c.Id}").ToList();
        var rows = Types.Locations.ToDictionary(loc => loc, loc => new CategoryRow(loc, keys));
        foreach (var (it, order) in ScopedItems(data, InWindow(ScopedOrders(data, scope), now)))
        {
            var row = rows[l.ClientOutletLocation[order.ClientId]];
            var key = $"c{(l.ProductCategory.TryGetValue(it.ProductId, out var c) ? c.ToString(CultureInfo.InvariantCulture) : "undefined")}";
            row[key] = row[key] + it.Qty;
        }
        return Types.Locations.Select(loc => rows[loc]).ToList();
    }

    public static IReadOnlyList<KeyValue> UnitsByLocation(SalesData data, Scope scope, DateTime now) =>
        UnitsByLocationCategory(data, scope, now).Select(r => new KeyValue(
            r.Location.ToString(), r.Location.ToString(),
            data.ProductCategories.Aggregate(0d, (s, c) => s + r[$"c{c.Id}"]))).ToList();

    public static IReadOnlyList<MonthLocationRow> UnitsByMonthLocation(SalesData data, Scope scope, DateTime now)
    {
        var l = Lookups(data);
        var months = Dates.TrailingMonths(now);
        var rows = months.ToDictionary(m => m, m => new MonthLocationRow(m));
        foreach (var o in InWindow(ScopedOrders(data, scope), now))
        {
            if (rows.TryGetValue(Dates.MonthKey(o.OrderDateTime), out var row))
            {
                var loc = l.ClientOutletLocation[o.ClientId];
                row[loc] = row[loc] + o.Qty;
            }
        }
        return months.Select(m => rows[m]).ToList();
    }

    private static IReadOnlyList<KeyValue> ByMonth(SalesData data, Scope scope, DateTime now, Func<Order, double> value)
    {
        var months = Dates.TrailingMonths(now);
        var rows = months.ToDictionary(m => m, _ => 0d);
        foreach (var o in InWindow(ScopedOrders(data, scope), now))
        {
            var k = Dates.MonthKey(o.OrderDateTime);
            if (rows.ContainsKey(k)) rows[k] += value(o);
        }
        return months.Select(m => new KeyValue(m, m, Types.Round2(rows[m]))).ToList();
    }

    public static IReadOnlyList<KeyValue> GrossByMonth(SalesData data, Scope scope, DateTime now) => ByMonth(data, scope, now, o => o.Price);
    public static IReadOnlyList<KeyValue> UnitsByMonth(SalesData data, Scope scope, DateTime now) => ByMonth(data, scope, now, o => o.Qty);

    public static IReadOnlyList<KeyValue> UnitsByCategory(SalesData data, Scope scope, DateTime now)
    {
        var productCategory = Lookups(data).ProductCategory;
        var totals = new Dictionary<int, int>();
        foreach (var c in data.ProductCategories) totals[c.Id] = 0;
        foreach (var (it, _) in ScopedItems(data, InWindow(ScopedOrders(data, scope), now)))
        {
            var c = productCategory[it.ProductId];
            totals[c] = totals[c] + it.Qty;
        }
        return data.ProductCategories.Select(c => new KeyValue($"c{c.Id}", c.Name, totals[c.Id])).ToList();
    }

    public static IReadOnlyList<KeyValue> GrossByMember(SalesData data, int leadId, DateTime now)
    {
        var orders = InWindow(ScopedOrders(data, Scope.Team(leadId)), now);
        return DirectReports(data, leadId).Select(e => new KeyValue(
            e.Id.ToString(CultureInfo.InvariantCulture), FullName(e),
            Types.Round2(orders.Where(o => o.EmployeeId == e.Id).Aggregate(0d, (s, o) => s + o.Price)))).ToList();
    }

    public static IReadOnlyList<OrderRow> OrderRows(SalesData data)
    {
        var l = Lookups(data);
        var clients = data.Clients.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.Last());
        var outlets = data.Outlets.GroupBy(o => o.Id).ToDictionary(g => g.Key, g => g.Last());
        var products = data.Products.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.Last());
        return data.Orders
            .Select(o =>
            {
                var c = clients[o.ClientId];
                var outlet = outlets[c.OutletId];
                l.Employee.TryGetValue(o.EmployeeId, out var rep);
                var items = (l.ItemsByOrder.TryGetValue(o.Id, out var list) ? list : [])
                    .Select(it => new OrderRowItem(it.ProductId,
                        products.TryGetValue(it.ProductId, out var p) ? p.Name : $"#{it.ProductId}",
                        it.Qty, it.UnitPrice, it.Price))
                    .ToList();
                return new OrderRow
                {
                    Id = o.Id, OrderDateTime = o.OrderDateTime, Date = Dates.ParseLocal(o.OrderDateTime), Status = o.Status,
                    StatusChangedAt = o.StatusChangedAt, ClientId = c.Id, ClientName = $"{c.FirstName} {c.LastName}",
                    OutletName = outlet.Name, Location = outlet.Location, EmployeeId = o.EmployeeId,
                    RepName = rep is not null ? FullName(rep) : "Former employee", Lines = items.Count, Qty = o.Qty,
                    Price = o.Price, Items = items,
                };
            })
            .OrderBy(r => r, Comparer<OrderRow>.Create((a, b) =>
            {
                var c = LocaleCompare(b.OrderDateTime, a.OrderDateTime);
                return c != 0 ? c : b.Id.CompareTo(a.Id);
            }))
            .ToList();
    }

    /// <summary>Kanban: orders placed within 30 days; Delivered only when delivered within 14 days.</summary>
    public static IReadOnlyList<OrderRow> Pipeline(SalesData data, DateTime now) =>
        OrderRows(data).Where(r =>
        {
            if (Dates.DaysBetween(r.Date, now) > 30) return false;
            if (r.Status == OrderStatus.Delivered) return Dates.DaysBetween(Dates.ParseLocal(r.StatusChangedAt), now) <= 14;
            return true;
        }).ToList();

    /// <summary>Count of rows per status, every status present, in OrderStatuses order.</summary>
    public static IReadOnlyDictionary<OrderStatus, int> StatusCounts(IEnumerable<OrderRow> rows)
    {
        var list = rows as IReadOnlyCollection<OrderRow> ?? rows.ToList();
        var result = new Dictionary<OrderStatus, int>();
        foreach (var s in Types.OrderStatuses) result[s] = list.Count(r => r.Status == s);
        return result;
    }

    public static IReadOnlyList<OrgNode> Hierarchy(SalesData data) =>
        data.Employees
            .OrderBy(e => e.LastName, Comparer<string>.Create(LocaleCompare))
            .Select(e => new OrgNode(
                e.Id.ToString(CultureInfo.InvariantCulture),
                e.ReportsToId is null ? null : e.ReportsToId.Value.ToString(CultureInfo.InvariantCulture),
                FullName(e),
                data.JobTitles.FirstOrDefault(j => j.Id == e.JobTitleId)?.Name ?? "",
                e.ImagePath,
                data.Employees.Count(x => x.ReportsToId == e.Id),
                e.Email))
            .ToList();
}
