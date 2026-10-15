// Mirrors the reference's src/domain/rebase.ts
namespace SalesManagement.Domain;

public static class Rebasing
{
    /// <summary>Whole-week offset from the scenario anchor to <paramref name="today"/>, so weekdays are preserved.</summary>
    public static int RebaseOffsetDays(string scenarioAnchor, DateTime today)
    {
        var days = Dates.DaysBetween(Dates.ParseLocal($"{scenarioAnchor}T00:00:00"), today);
        return 7 * (int)Types.JsRound(days / 7.0);
    }

    public static SalesData Rebase(SalesData data, DateTime today)
    {
        var offset = RebaseOffsetDays(data.Manifest.ScenarioAnchor, today);
        if (offset == 0) return data;
        return data with
        {
            Orders = data.Orders.Select(o => o with
            {
                OrderDateTime = Dates.AddDays(o.OrderDateTime, offset),
                StatusChangedAt = Dates.AddDays(o.StatusChangedAt, offset),
            }).ToList(),
            Appointments = data.Appointments.Select(a => a with
            {
                StartTime = Dates.AddDays(a.StartTime, offset),
                EndTime = Dates.AddDays(a.EndTime, offset),
            }).ToList(),
        };
    }
}
