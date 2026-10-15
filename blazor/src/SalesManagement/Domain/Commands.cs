// Mirrors the reference's src/domain/commands.ts
// Pure, validated commands over SalesData. An invalid command returns errors and leaves data untouched.
using System.Text.RegularExpressions;

namespace SalesManagement.Domain;

/// <summary>The reference ErrorCode string literals.</summary>
public static class ErrorCodes
{
    public const string ClientRequired = "CLIENT_REQUIRED";
    public const string LinesRequired = "LINES_REQUIRED";
    public const string QtyRange = "QTY_RANGE";
    public const string UnknownProduct = "UNKNOWN_PRODUCT";
    public const string RepNotSr = "REP_NOT_SR";
    public const string InvalidTransition = "INVALID_TRANSITION";
    public const string OrderFinal = "ORDER_FINAL";
    public const string UnknownOrder = "UNKNOWN_ORDER";
    public const string NameLength = "NAME_LENGTH";
    public const string EmailInvalid = "EMAIL_INVALID";
    public const string EmailDuplicate = "EMAIL_DUPLICATE";
    public const string GenderRequired = "GENDER_REQUIRED";
    public const string ManagerCycle = "MANAGER_CYCLE";
    public const string ManagerNotEligible = "MANAGER_NOT_ELIGIBLE";
    public const string SmSingleton = "SM_SINGLETON";
    public const string HasReports = "HAS_REPORTS";
    public const string HasOrders = "HAS_ORDERS";
    public const string SubjectRequired = "SUBJECT_REQUIRED";
    public const string EndBeforeStart = "END_BEFORE_START";
}

public sealed record ValidationError(string Code, string? Field, string Message);

/// <summary>{ ok: true, data, value } | { ok: false, errors }.</summary>
public sealed class Result<T>
{
    private Result(bool ok, SalesData? data, T? value, IReadOnlyList<ValidationError> errors)
    {
        Ok = ok; Data = data; Value = value; Errors = errors;
    }
    public bool Ok { get; }
    /// <summary>The new data set; non-null when <see cref="Ok"/>.</summary>
    public SalesData? Data { get; }
    public T? Value { get; }
    /// <summary>Empty when <see cref="Ok"/>.</summary>
    public IReadOnlyList<ValidationError> Errors { get; }

    public static Result<T> Success(SalesData data, T value) => new(true, data, value, []);
    public static Result<T> Fail(params ValidationError[] errors) => new(false, null, default, errors);
    public static Result<T> Fail(IEnumerable<ValidationError> errors) => new(false, null, default, errors.ToList());
}

public sealed record OrderLine(int ProductId, int Qty);
public sealed record OrderDraft(int RepId, int? ClientId, IReadOnlyList<OrderLine> Lines);

/// <summary>JavaScript whitespace semantics (String.prototype.trim and the regex \s class).</summary>
internal static class JsText
{
    // Escapes are regex escapes (the string is verbatim): \t\n\v\f\r, space, U+00A0, U+1680, U+2000-U+200A, U+2028, U+2029, U+202F, U+205F, U+3000, U+FEFF.
    internal const string WhiteSpaceClass = @"\t\n\v\f\r \u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000\ufeff";
    private static readonly char[] WhiteSpace =
    [
        (char)0x09, (char)0x0A, (char)0x0B, (char)0x0C, (char)0x0D, (char)0x20, (char)0xA0, (char)0x1680,
        (char)0x2000, (char)0x2001, (char)0x2002, (char)0x2003, (char)0x2004, (char)0x2005, (char)0x2006, (char)0x2007,
        (char)0x2008, (char)0x2009, (char)0x200A, (char)0x2028, (char)0x2029, (char)0x202F, (char)0x205F, (char)0x3000, (char)0xFEFF,
    ];
    internal static string Trim(string? s) => (s ?? "").Trim(WhiteSpace);
}

public static class Commands
{
    private static Result<T> Fail<T>(ValidationError error) => Result<T>.Fail(error);
    private static int NextId(IEnumerable<int> ids) => ids.Aggregate(0, Math.Max) + 1;

    public static IReadOnlyList<ValidationError> ValidateOrder(SalesData data, OrderDraft d)
    {
        var errors = new List<ValidationError>();
        if (Selectors.RoleOf(data, d.RepId) != RoleCode.SR) errors.Add(new(ErrorCodes.RepNotSr, "repId", "Orders are created by a sales rep."));
        if (d.ClientId is null || !data.Clients.Any(c => c.Id == d.ClientId)) errors.Add(new(ErrorCodes.ClientRequired, "clientId", "Choose a client."));
        if (d.Lines.Count == 0) errors.Add(new(ErrorCodes.LinesRequired, "lines", "Select at least one product."));
        foreach (var l in d.Lines)
        {
            if (!data.Products.Any(p => p.Id == l.ProductId)) errors.Add(new(ErrorCodes.UnknownProduct, "lines", $"Product {l.ProductId} is not in the catalog."));
            if (l.Qty < 1 || l.Qty > 99) errors.Add(new(ErrorCodes.QtyRange, "lines", "Quantity must be a whole number from 1 to 99."));
        }
        return errors;
    }

    /// <summary>BR1–BR4: header totals from lines, price snapshot, acting rep, appended atomically.</summary>
    public static Result<Order> CreateOrder(SalesData data, OrderDraft d, DateTime now)
    {
        var errors = ValidateOrder(data, d);
        if (errors.Count > 0) return Result<Order>.Fail(errors);
        var orderId = NextId(data.Orders.Select(o => o.Id));
        var itemId = NextId(data.OrderItems.Select(i => i.Id));
        var items = d.Lines.Select(l =>
        {
            var unitPrice = data.Products.First(p => p.Id == l.ProductId).Price;
            return new OrderItem { Id = itemId++, OrderId = orderId, ProductId = l.ProductId, Qty = l.Qty, UnitPrice = unitPrice, Price = Types.Round2(unitPrice * l.Qty) };
        }).ToList();
        var stamp = Dates.ToLocalIso(now);
        var order = new Order
        {
            Id = orderId, OrderDateTime = stamp, EmployeeId = d.RepId, ClientId = d.ClientId!.Value,
            Price = Types.Round2(items.Aggregate(0d, (s, i) => s + i.Price)), Qty = items.Sum(i => i.Qty),
            Status = OrderStatus.New, StatusChangedAt = stamp,
        };
        return Result<Order>.Success(data with { Orders = [.. data.Orders, order], OrderItems = [.. data.OrderItems, .. items] }, order);
    }

    private static readonly OrderStatus[] Flow = [OrderStatus.New, OrderStatus.Processing, OrderStatus.Shipped, OrderStatus.Delivered];

    public static IReadOnlyList<OrderStatus> AllowedNextStatuses(OrderStatus status)
    {
        if (status is OrderStatus.Delivered or OrderStatus.Cancelled) return [];
        var next = Flow[Array.IndexOf(Flow, status) + 1];
        return status is OrderStatus.New or OrderStatus.Processing ? [next, OrderStatus.Cancelled] : [next];
    }

    /// <summary>
    /// Kanban transition columns for a status column: the statuses its cards may be dropped on. A final status
    /// lists only itself, because an empty list would allow every column.
    /// </summary>
    public static IReadOnlyList<OrderStatus> PipelineTransitions(OrderStatus status)
    {
        var next = AllowedNextStatuses(status);
        return next.Count > 0 ? next : [status];
    }

    public static Result<Order> MoveOrderStatus(SalesData data, int orderId, OrderStatus to, DateTime now)
    {
        var order = data.Orders.FirstOrDefault(o => o.Id == orderId);
        if (order is null) return Fail<Order>(new(ErrorCodes.UnknownOrder, null, $"Order {orderId} was not found."));
        if (order.Status is OrderStatus.Delivered or OrderStatus.Cancelled)
            return Fail<Order>(new(ErrorCodes.OrderFinal, null, $"Order #{orderId} is {order.Status.ToString().ToLowerInvariant()} and can't move."));
        var allowed = AllowedNextStatuses(order.Status);
        if (!allowed.Contains(to))
            return Fail<Order>(new(ErrorCodes.InvalidTransition, null, $"Order #{orderId} can move from {order.Status} to {string.Join(" or ", allowed)} only."));
        var updated = order with { Status = to, StatusChangedAt = Dates.ToLocalIso(now) };
        return Result<Order>.Success(data with { Orders = data.Orders.Select(o => o.Id == orderId ? updated : o).ToList() }, updated);
    }

    private static readonly Regex Email = new(
        $"^[^{JsText.WhiteSpaceClass}@]+@[^{JsText.WhiteSpaceClass}@]+\\.[^{JsText.WhiteSpaceClass}@]+\\z", RegexOptions.CultureInvariant);

    private static RoleCode? CodeOf(SalesData data, int jobTitleId) => data.JobTitles.FirstOrDefault(j => j.Id == jobTitleId)?.Code;

    public static IReadOnlyList<ValidationError> ValidateEmployee(SalesData data, Employee e)
    {
        var errors = new List<ValidationError>();
        foreach (var (f, value) in new[] { ("firstName", e.FirstName), ("lastName", e.LastName) })
        {
            var v = JsText.Trim(value);
            if (v.Length < 2 || v.Length > 100)
                errors.Add(new(ErrorCodes.NameLength, f, $"{(f == "firstName" ? "First" : "Last")} name must be 2 to 100 characters."));
        }
        if (!Email.IsMatch(e.Email ?? "")) errors.Add(new(ErrorCodes.EmailInvalid, "email", "Enter a valid email address."));
        else if (data.Employees.Any(x => x.Id != e.Id && x.Email.ToLowerInvariant() == e.Email!.ToLowerInvariant()))
            errors.Add(new(ErrorCodes.EmailDuplicate, "email", "Another employee already uses this email."));
        if (e.Gender != "Male" && e.Gender != "Female") errors.Add(new(ErrorCodes.GenderRequired, "gender", "Choose a gender."));
        var isSM = CodeOf(data, e.JobTitleId) == RoleCode.SM;
        if (isSM && data.Employees.Any(x => x.Id != e.Id && CodeOf(data, x.JobTitleId) == RoleCode.SM))
            errors.Add(new(ErrorCodes.SmSingleton, "jobTitleId", "There is already a Sales Manager."));
        if (e.ReportsToId is int reportsTo)
        {
            var mgrRole = Selectors.RoleOf(data, reportsTo);
            if (mgrRole != RoleCode.SM && mgrRole != RoleCode.TL)
                errors.Add(new(ErrorCodes.ManagerNotEligible, "reportsToId", "Reports to must be a Sales Manager or Team Leader."));
            int? cursor = reportsTo;
            var seen = new HashSet<int>();
            while (cursor is int cur && !seen.Contains(cur))
            {
                if (cur == e.Id)
                {
                    errors.Add(new(ErrorCodes.ManagerCycle, "reportsToId", "An employee cannot report to themselves or to someone who reports to them."));
                    break;
                }
                seen.Add(cur);
                cursor = data.Employees.FirstOrDefault(x => x.Id == cur)?.ReportsToId;
            }
        }
        else if (!isSM)
        {
            errors.Add(new(ErrorCodes.ManagerNotEligible, "reportsToId", "Choose who this employee reports to."));
        }
        return errors;
    }

    public static Result<Employee> UpsertEmployee(SalesData data, Employee e)
    {
        var isNew = !data.Employees.Any(x => x.Id == e.Id);
        var row = e with
        {
            FirstName = JsText.Trim(e.FirstName), LastName = JsText.Trim(e.LastName),
            Id = isNew ? NextId(data.Employees.Select(x => x.Id)) : e.Id,
        };
        var errors = ValidateEmployee(data, row);
        if (errors.Count > 0) return Result<Employee>.Fail(errors);
        IReadOnlyList<Employee> employees = isNew ? [.. data.Employees, row] : data.Employees.Select(x => x.Id == row.Id ? row : x).ToList();
        return Result<Employee>.Success(data with { Employees = employees }, row);
    }

    public static Result<int> DeleteEmployee(SalesData data, int id)
    {
        var reports = data.Employees.Where(x => x.ReportsToId == id).ToList();
        if (reports.Count > 0)
            return Fail<int>(new(ErrorCodes.HasReports, null, $"Reassign {string.Join(", ", reports.Select(r => $"{r.FirstName} {r.LastName}"))} before deleting."));
        if (data.Orders.Any(o => o.EmployeeId == id))
            return Fail<int>(new(ErrorCodes.HasOrders, null, "This rep has orders on record, so they stay in the team list."));
        return Result<int>.Success(data with { Employees = data.Employees.Where(x => x.Id != id).ToList() }, id);
    }

    public static IReadOnlyList<ValidationError> ValidateAppointment(Appointment a)
    {
        var errors = new List<ValidationError>();
        if (JsText.Trim(a.Subject).Length == 0) errors.Add(new(ErrorCodes.SubjectRequired, "subject", "Add a subject."));
        if (Dates.ParseLocal(a.EndTime) <= Dates.ParseLocal(a.StartTime)) errors.Add(new(ErrorCodes.EndBeforeStart, "endTime", "End must be after start."));
        return errors;
    }

    public static Result<Appointment> UpsertAppointment(SalesData data, Appointment a)
    {
        var isNew = !data.Appointments.Any(x => x.Id == a.Id);
        var row = a with { Id = isNew ? NextId(data.Appointments.Select(x => x.Id)) : a.Id };
        var errors = ValidateAppointment(row);
        if (errors.Count > 0) return Result<Appointment>.Fail(errors);
        IReadOnlyList<Appointment> appointments = isNew ? [.. data.Appointments, row] : data.Appointments.Select(x => x.Id == row.Id ? row : x).ToList();
        return Result<Appointment>.Success(data with { Appointments = appointments }, row);
    }

    public static Result<int> DeleteAppointment(SalesData data, int id) =>
        Result<int>.Success(data with { Appointments = data.Appointments.Where(x => x.Id != id && x.RecurrenceId != id).ToList() }, id);
}
