// Mirrors the reference's src/domain/testFixture.ts
using SalesManagement.Domain;

namespace SalesManagement.Tests;

public static class TestFixture
{
    /// <summary>Mini-fixture from contracts/data-contract.md "Expected-value vectors".</summary>
    public static SalesData MiniFixture()
    {
        static Employee E(int id, string firstName, string lastName, int? reportsToId, int jobTitleId) => new()
        {
            Id = id, FirstName = firstName, LastName = lastName, Email = $"{firstName}.{lastName}@oexl.example.com".ToLowerInvariant(),
            Gender = "Male", DateOfBirth = "1990-01-01", ReportsToId = reportsToId, JobTitleId = jobTitleId, ImagePath = "",
        };
        static Order O(int id, string at, int emp, int client, double price, int qty, OrderStatus status, string changed) => new()
        {
            Id = id, OrderDateTime = at, EmployeeId = emp, ClientId = client, Price = price, Qty = qty, Status = status, StatusChangedAt = changed,
        };
        static OrderItem I(int id, int orderId, int productId, int qty, double unitPrice, double price) => new()
        {
            Id = id, OrderId = orderId, ProductId = productId, Qty = qty, UnitPrice = unitPrice, Price = price,
        };
        return new SalesData
        {
            Manifest = new FixtureManifest { SchemaVersion = 1, FixtureVersion = "test", ScenarioAnchor = "2026-10-06", GeneratorSeed = 1 },
            JobTitles =
            [
                new JobTitle { Id = 1, Code = RoleCode.SM, Name = "Sales Manager" },
                new JobTitle { Id = 2, Code = RoleCode.TL, Name = "Team Leader" },
                new JobTitle { Id = 3, Code = RoleCode.SR, Name = "Sales Rep" },
            ],
            Employees =
            [
                E(1, "Bob", "Jones", null, 1), E(2, "Jenny", "Marks", 1, 2), E(3, "Henry", "Andrews", 1, 2),
                E(5, "Noah", "Robinson", 2, 3), E(6, "Elijah", "Hamilton", 2, 3), E(7, "Jamie", "Fisher", 2, 3), E(8, "Olivia", "Mills", 3, 3),
            ],
            Outlets =
            [
                new Outlet { Id = 1, Name = "Texas Outdoor Store", Location = Location.TX },
                new Outlet { Id = 2, Name = "California Outdoor Store", Location = Location.CA },
                new Outlet { Id = 3, Name = "New York Outdoor Store", Location = Location.NY },
                new Outlet { Id = 4, Name = "Washington Outdoor Store", Location = Location.WA },
            ],
            Clients =
            [
                new Client { Id = 1, FirstName = "James", LastName = "Tailor", JobTitle = "Buyer", Phone = "555-0110", Email = "james.tailor@example.com", OutletId = 1 },
                new Client { Id = 2, FirstName = "Jill", LastName = "Hutton", JobTitle = "Buyer", Phone = "555-0111", Email = "jill.hutton@example.com", OutletId = 2 },
            ],
            ProductCategories =
            [
                new ProductCategory { Id = 1, Name = "Mountain Bikes" }, new ProductCategory { Id = 2, Name = "Road Bikes" },
                new ProductCategory { Id = 3, Name = "Camping" }, new ProductCategory { Id = 4, Name = "Hiking" }, new ProductCategory { Id = 5, Name = "Boots" },
            ],
            Products =
            [
                new Product { Id = 3, Name = "Road Bike 1", Description = "", ImagePath = "", Price = 240, CategoryId = 2 },
                new Product { Id = 13, Name = "Pack 1", Description = "", ImagePath = "", Price = 24, CategoryId = 4 },
            ],
            Orders =
            [
                O(1, "2026-09-10T10:00:00", 5, 1, 480, 2, OrderStatus.Delivered, "2026-09-15T10:00:00"),
                O(2, "2026-09-22T10:00:00", 5, 2, 72, 3, OrderStatus.Delivered, "2026-09-28T10:00:00"),
                O(3, "2026-10-02T10:00:00", 8, 1, 264, 2, OrderStatus.Processing, "2026-10-03T10:00:00"),
            ],
            OrderItems = [I(1, 1, 3, 2, 240, 480), I(2, 2, 13, 3, 24, 72), I(3, 3, 3, 1, 240, 240), I(4, 3, 13, 1, 24, 24)],
            Appointments = [],
        };
    }

    public static readonly DateTime Clock = new(2026, 10, 6, 12, 0, 0);
}
