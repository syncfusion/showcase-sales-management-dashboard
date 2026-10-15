// Mirrors the reference's src/domain/types.ts
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SalesManagement.Domain;

public enum RoleCode { SM, TL, SR }
public enum Location { TX, CA, NY, WA }
public enum OrderStatus { New, Processing, Shipped, Delivered, Cancelled }

public sealed record FixtureManifest
{
    public int SchemaVersion { get; init; }
    public string FixtureVersion { get; init; } = "";
    public string ScenarioAnchor { get; init; } = "";
    public long GeneratorSeed { get; init; }
}

public sealed record JobTitle
{
    public int Id { get; init; }
    public RoleCode Code { get; init; }
    public string Name { get; init; } = "";
}

public sealed record Employee
{
    public int Id { get; init; }
    public string FirstName { get; init; } = "";
    public string LastName { get; init; } = "";
    public string Email { get; init; } = "";
    /// <summary>"Male" or "Female" (kept as a string, as in the reference, so a form can hold an unset value).</summary>
    public string Gender { get; init; } = "";
    public string DateOfBirth { get; init; } = "";
    public int? ReportsToId { get; init; }
    public int JobTitleId { get; init; }
    public string ImagePath { get; init; } = "";
}

public sealed record Outlet
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public Location Location { get; init; }
}

public sealed record Client
{
    public int Id { get; init; }
    public string FirstName { get; init; } = "";
    public string LastName { get; init; } = "";
    public string JobTitle { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Email { get; init; } = "";
    public int OutletId { get; init; }
}

public sealed record ProductCategory
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
}

public sealed record Product
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string ImagePath { get; init; } = "";
    public double Price { get; init; }
    public int CategoryId { get; init; }
}

public sealed record Order
{
    public int Id { get; init; }
    public string OrderDateTime { get; init; } = "";
    public int EmployeeId { get; init; }
    public int ClientId { get; init; }
    public double Price { get; init; }
    public int Qty { get; init; }
    public OrderStatus Status { get; init; }
    public string StatusChangedAt { get; init; } = "";
}

public sealed record OrderItem
{
    public int Id { get; init; }
    public int OrderId { get; init; }
    public int ProductId { get; init; }
    public int Qty { get; init; }
    public double UnitPrice { get; init; }
    public double Price { get; init; }
}

public sealed record Appointment
{
    public int Id { get; init; }
    public int EmployeeId { get; init; }
    public string Subject { get; init; } = "";
    public string? Location { get; init; }
    public string StartTime { get; init; } = "";
    public string EndTime { get; init; } = "";
    public bool IsAllDay { get; init; }
    public string? Description { get; init; }
    public string? RecurrenceRule { get; init; }
    public string? RecurrenceException { get; init; }
    public int? RecurrenceId { get; init; }
}

/// <summary>
/// The whole data set. Immutable by convention: commands return a new instance (via <c>with</c>) and new lists.
/// List properties may be null only for a malformed fixture (FixtureValidator reports it).
/// </summary>
public sealed record SalesData
{
    public FixtureManifest Manifest { get; init; } = null!;
    public IReadOnlyList<JobTitle> JobTitles { get; init; } = null!;
    public IReadOnlyList<Employee> Employees { get; init; } = null!;
    public IReadOnlyList<Outlet> Outlets { get; init; } = null!;
    public IReadOnlyList<Client> Clients { get; init; } = null!;
    public IReadOnlyList<ProductCategory> ProductCategories { get; init; } = null!;
    public IReadOnlyList<Product> Products { get; init; } = null!;
    public IReadOnlyList<Order> Orders { get; init; } = null!;
    public IReadOnlyList<OrderItem> OrderItems { get; init; } = null!;
    public IReadOnlyList<Appointment> Appointments { get; init; } = null!;
}

public enum ScopeKind { Company, Team, Rep }

/// <summary>Dashboard scope: { kind: 'company' } | { kind: 'team'; leadId } | { kind: 'rep'; repId }.</summary>
public abstract record Scope
{
    private protected Scope() { }
    public abstract ScopeKind Kind { get; }
    public static CompanyScope Company { get; } = new();
    public static TeamScope Team(int leadId) => new(leadId);
    public static RepScope Rep(int repId) => new(repId);
}
public sealed record CompanyScope : Scope { public override ScopeKind Kind => ScopeKind.Company; }
public sealed record TeamScope(int LeadId) : Scope { public override ScopeKind Kind => ScopeKind.Team; }
public sealed record RepScope(int RepId) : Scope { public override ScopeKind Kind => ScopeKind.Rep; }

/// <summary>Constants and number helpers exported by types.ts.</summary>
public static class Types
{
    public static readonly IReadOnlyList<Location> Locations = [Location.TX, Location.CA, Location.NY, Location.WA];
    public static readonly IReadOnlyList<OrderStatus> OrderStatuses =
        [OrderStatus.New, OrderStatus.Processing, OrderStatus.Shipped, OrderStatus.Delivered, OrderStatus.Cancelled];

    /// <summary>JavaScript Math.round: nearest integer, ties toward +infinity.</summary>
    public static double JsRound(double n)
    {
        if (double.IsNaN(n) || double.IsInfinity(n)) return n;
        var f = Math.Floor(n);
        return n - f >= 0.5 ? f + 1 : f;
    }

    /// <summary>round2 = Math.round(n * 100) / 100.</summary>
    public static double Round2(double n) => JsRound(n * 100) / 100;
}

/// <summary>Shared System.Text.Json options: camelCase names as in the reference JSON, enums as their string names, nulls written.</summary>
public static class Json
{
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var o = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DictionaryKeyPolicy = null,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        };
        o.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
        o.MakeReadOnly(populateMissingResolver: true);
        return o;
    }
}
