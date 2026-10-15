// Mirrors the reference's src/domain/domain.test.ts
using SalesManagement.Domain;
using static SalesManagement.Tests.TestFixture;

namespace SalesManagement.Tests;

public class ContractVectorsTests
{
    private static readonly Scope Company = Scope.Company;
    private readonly SalesData d = MiniFixture();

    [Fact]
    public void Kpis_company() => Assert.Equal(new Kpis(816, 7, 3, 272), Selectors.Kpis(d, Company, Clock));

    [Fact]
    public void UnitsByLocation() =>
        Assert.Equal(
            new (string, double)[] { ("TX", 4), ("CA", 3), ("NY", 0), ("WA", 0) },
            Selectors.UnitsByLocation(d, Company, Clock).Select(r => (r.Key, r.Value)));

    [Fact]
    public void UnitsByLocationCategory()
    {
        var rows = Selectors.UnitsByLocationCategory(d, Company, Clock);
        Assert.Equal(Location.TX, rows[0].Location);
        Assert.Equal(3, rows[0]["c2"]); Assert.Equal(1, rows[0]["c4"]); Assert.Equal(0, rows[0]["c1"]);
        Assert.True(rows[0].Values.ContainsKey("c1"));
        Assert.Equal(Location.CA, rows[1].Location);
        Assert.Equal(3, rows[1]["c4"]); Assert.Equal(0, rows[1]["c2"]);
    }

    [Fact]
    public void GrossByMember_2() =>
        Assert.Equal(
            new (string, double)[] { ("Jamie Fisher", 0), ("Elijah Hamilton", 0), ("Noah Robinson", 552) },
            Selectors.GrossByMember(d, 2, Clock).Select(r => (r.Label, r.Value)));

    [Fact]
    public void GrossByMonth_rep5()
    {
        var m = Selectors.GrossByMonth(d, Scope.Rep(5), Clock).ToDictionary(r => r.Key, r => r.Value);
        Assert.Equal(552, m["2026-09"]); Assert.Equal(0, m["2026-10"]); Assert.Equal(12, m.Count);
    }

    [Fact]
    public void UnitsByCategory_team3()
    {
        var m = Selectors.UnitsByCategory(d, Scope.Team(3), Clock).ToDictionary(r => r.Label, r => r.Value);
        Assert.Equal(1, m["Road Bikes"]); Assert.Equal(1, m["Hiking"]); Assert.Equal(0, m["Camping"]);
    }
}

public class OrderCommandsTests
{
    private static readonly Scope Company = Scope.Company;

    [Fact]
    public void CreateOrder_totals_status_New_and_aggregate_update()
    {
        var r = Commands.CreateOrder(MiniFixture(), new OrderDraft(5, 1, [new(3, 2), new(13, 1)]), Clock);
        Assert.True(r.Ok, "expected ok");
        Assert.Equal(4, r.Value!.Id); Assert.Equal(504, r.Value.Price); Assert.Equal(3, r.Value.Qty);
        Assert.Equal(OrderStatus.New, r.Value.Status); Assert.Equal(5, r.Value.EmployeeId);
        Assert.Equal(new Kpis(1320, 10, 4, 330), Selectors.Kpis(r.Data!, Company, Clock));
        Assert.Equal(2, r.Data!.OrderItems.Count(i => i.OrderId == 4));
    }

    [Fact]
    public void Rejects_qty_0_and_leaves_data_unchanged()
    {
        var d = MiniFixture();
        var r = Commands.CreateOrder(d, new OrderDraft(5, 1, [new(3, 0)]), Clock);
        Assert.False(r.Ok);
        Assert.Contains("QTY_RANGE", r.Errors.Select(e => e.Code));
        Assert.Equal(3, d.Orders.Count);
    }

    [Fact]
    public void Requires_a_client_lines_and_a_sales_rep()
    {
        var r = Commands.CreateOrder(MiniFixture(), new OrderDraft(2, null, []), Clock);
        Assert.Equal(new[] { "REP_NOT_SR", "CLIENT_REQUIRED", "LINES_REQUIRED" }, r.Ok ? [] : r.Errors.Select(e => e.Code).ToArray());
    }

    [Fact]
    public void Board_moves_equal_the_order_life_cycle()
    {
        Assert.Equal([OrderStatus.Processing, OrderStatus.Cancelled], Commands.PipelineTransitions(OrderStatus.New));
        Assert.Equal([OrderStatus.Shipped, OrderStatus.Cancelled], Commands.PipelineTransitions(OrderStatus.Processing));
        Assert.Equal([OrderStatus.Delivered], Commands.PipelineTransitions(OrderStatus.Shipped));
        Assert.Equal([OrderStatus.Delivered], Commands.PipelineTransitions(OrderStatus.Delivered));
        Assert.Equal([OrderStatus.Cancelled], Commands.PipelineTransitions(OrderStatus.Cancelled));
        foreach (var status in Types.OrderStatuses)
        {
            var allowed = Commands.AllowedNextStatuses(status);
            Assert.Equal(allowed.Count > 0 ? allowed : [status], Commands.PipelineTransitions(status));
        }
    }

    [Fact]
    public void Status_transitions()
    {
        var created = Commands.CreateOrder(MiniFixture(), new OrderDraft(5, 1, [new(3, 2), new(13, 1)]), Clock);
        Assert.True(created.Ok);
        var bad = Commands.MoveOrderStatus(created.Data!, 4, OrderStatus.Shipped, Clock);
        Assert.Equal("INVALID_TRANSITION", bad.Ok ? "" : bad.Errors[0].Code);
        Assert.Equal("Order #4 can move from New to Processing or Cancelled only.", bad.Errors[0].Message);
        var p = Commands.MoveOrderStatus(created.Data!, 4, OrderStatus.Processing, Clock);
        Assert.True(p.Ok);
        var c = Commands.MoveOrderStatus(p.Data!, 4, OrderStatus.Cancelled, Clock);
        Assert.True(c.Ok);
        var k = Selectors.Kpis(c.Data!, Company, Clock);
        Assert.Equal(816, k.Gross); Assert.Equal(3, k.Orders);
        var final = Commands.MoveOrderStatus(c.Data!, 1, OrderStatus.New, Clock);
        Assert.Equal("ORDER_FINAL", final.Ok ? "" : final.Errors[0].Code);
        Assert.Equal("Order #1 is delivered and can't move.", final.Errors[0].Message);
    }

    [Fact]
    public void Pipeline_includes_recent_orders_only() =>
        // order 1 placed 26 days ago but delivered 21 days ago -> hidden
        Assert.Equal([3, 2], Selectors.Pipeline(MiniFixture(), Clock).Select(r => r.Id));
}

public class EmployeeAndAppointmentRulesTests
{
    private static readonly Appointment Appt = new()
    {
        Id = 0, EmployeeId = 1, Subject = "Review", Location = null, StartTime = "2026-10-06T10:00:00", EndTime = "2026-10-06T11:00:00",
        IsAllDay = false, Description = null, RecurrenceRule = null, RecurrenceException = null, RecurrenceId = null,
    };

    [Fact]
    public void Blocks_manager_cycles_and_deleting_managers()
    {
        var d = MiniFixture();
        var jenny = d.Employees.First(e => e.Id == 2);
        var r = Commands.UpsertEmployee(d, jenny with { JobTitleId = 2, ReportsToId = 2 });
        Assert.Contains("MANAGER_CYCLE", r.Ok ? [] : r.Errors.Select(e => e.Code));
        var del = Commands.DeleteEmployee(d, 2);
        Assert.Equal("HAS_REPORTS", del.Ok ? "" : del.Errors[0].Code);
        Assert.Equal("Reassign Noah Robinson, Elijah Hamilton, Jamie Fisher before deleting.", del.Errors[0].Message);
        Assert.False(Commands.DeleteEmployee(d, 5).Ok);
        Assert.True(Commands.DeleteEmployee(d, 6).Ok);
    }

    [Fact]
    public void Validates_names_email_and_reports_to()
    {
        var r = Commands.UpsertEmployee(MiniFixture(), new Employee
        {
            Id = 0, FirstName = "A", LastName = "Smith", Email = "bad", Gender = "Female", DateOfBirth = "1995-01-01", ReportsToId = 5, JobTitleId = 3, ImagePath = "",
        });
        Assert.Equal(new[] { "NAME_LENGTH", "EMAIL_INVALID", "MANAGER_NOT_ELIGIBLE" }, r.Ok ? [] : r.Errors.Select(e => e.Code).ToArray());
        var ok = Commands.UpsertEmployee(MiniFixture(), new Employee
        {
            Id = 0, FirstName = "Ana", LastName = "Smith", Email = "ana.smith@oexl.example.com", Gender = "Female", DateOfBirth = "1995-01-01", ReportsToId = 2, JobTitleId = 3, ImagePath = "",
        });
        Assert.True(ok.Ok);
        Assert.Equal(9, ok.Value!.Id);
    }

    [Fact]
    public void Appointment_end_must_be_after_start()
    {
        var r = Commands.UpsertAppointment(MiniFixture(), Appt with { Subject = "x", StartTime = "2026-10-06T10:00:00", EndTime = "2026-10-06T09:00:00" });
        Assert.Equal("END_BEFORE_START", r.Ok ? "" : r.Errors[0].Code);
    }

    [Fact]
    public void Rejects_a_deletion_of_a_rep_who_has_orders()
    {
        var del = Commands.DeleteEmployee(MiniFixture(), 5);
        Assert.Equal("HAS_ORDERS", del.Ok ? "" : del.Errors[0].Code);
    }

    [Fact]
    public void Appointment_subject_is_required()
    {
        var r = Commands.UpsertAppointment(MiniFixture(), Appt with { Subject = "  " });
        Assert.Equal("SUBJECT_REQUIRED", r.Ok ? "" : r.Errors[0].Code);
    }

    [Fact]
    public void Adds_edits_and_deletes_a_recurring_series_with_its_exceptions()
    {
        var added = Commands.UpsertAppointment(MiniFixture(), Appt with { RecurrenceRule = "FREQ=WEEKLY;BYDAY=TU;COUNT=4" });
        Assert.True(added.Ok, "add failed");
        var id = added.Value!.Id;
        var exception = Commands.UpsertAppointment(added.Data!, Appt with { StartTime = "2026-10-13T14:00:00", EndTime = "2026-10-13T15:00:00", RecurrenceId = id });
        Assert.True(exception.Ok, "exception failed");
        var edited = Commands.UpsertAppointment(exception.Data!, added.Value with { Subject = "Weekly review", RecurrenceException = "20261013T100000" });
        Assert.True(edited.Ok);
        Assert.Equal("Weekly review", edited.Data!.Appointments.First(a => a.Id == id).Subject);
        var removed = Commands.DeleteAppointment(edited.Ok ? edited.Data! : exception.Data!, id);
        Assert.True(removed.Ok);
        Assert.Empty(removed.Data!.Appointments);
    }
}

public class RebaseAndFixtureValidationTests
{
    [Fact]
    public void Rebases_in_whole_weeks()
    {
        Assert.Equal(0, Rebasing.RebaseOffsetDays("2026-10-06", new DateTime(2026, 10, 6)));
        Assert.Equal(7, Rebasing.RebaseOffsetDays("2026-10-06", new DateTime(2026, 10, 16)));
        Assert.Equal(0, Rebasing.RebaseOffsetDays("2026-10-06", new DateTime(2026, 10, 9)));
        var d = Rebasing.Rebase(MiniFixture(), new DateTime(2026, 10, 20));
        Assert.Equal("2026-09-24T10:00:00", d.Orders[0].OrderDateTime);
    }

    [Fact]
    public void Accepts_the_mini_fixture_and_rejects_broken_totals()
    {
        Assert.Empty(FixtureValidator.ValidateFixtures(MiniFixture()));
        var bad = MiniFixture();
        bad = bad with { Orders = [bad.Orders[0] with { Price = 1 }, .. bad.Orders.Skip(1)] };
        Assert.Contains("totals do not match", string.Join(" ", FixtureValidator.ValidateFixtures(bad)));
    }
}
