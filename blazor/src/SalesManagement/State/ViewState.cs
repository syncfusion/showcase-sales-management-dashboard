// Mirrors the reference ui/viewState.tsx: the shared persona selection. The Dashboard privilege and pickers and the
// Orders acting rep stay in sync across pages.
using SalesManagement.Domain;

namespace SalesManagement.State;

public sealed class ViewState
{
    public RoleCode Privilege { get; private set; } = RoleCode.SM;
    public int LeadId { get; private set; } = 2;
    public int RepId { get; private set; } = 5;
    public event Action? Changed;

    public Scope Scope => Privilege switch
    {
        RoleCode.SM => Scope.Company,
        RoleCode.TL => Scope.Team(LeadId),
        _ => Scope.Rep(RepId),
    };

    public void SetPrivilege(RoleCode value) { if (value == Privilege) return; Privilege = value; Changed?.Invoke(); }
    public void SetLeadId(int value) { if (value == LeadId) return; LeadId = value; Changed?.Invoke(); }
    public void SetRepId(int value) { if (value == RepId) return; RepId = value; Changed?.Invoke(); }

    private static string Person(SalesData? data, int id) =>
        data?.Employees.FirstOrDefault(e => e.Id == id) is { } e ? Selectors.FullName(e) : "Unknown";

    /// <summary>"the company", "&lt;lead&gt;'s team" or the rep's name.</summary>
    public string ScopeLabel(SalesData? data) => Privilege switch
    {
        RoleCode.SM => "the company",
        RoleCode.TL => $"{Person(data, LeadId)}'s team",
        _ => Person(data, RepId),
    };

    /// <summary>The acting-as text in the top bar and the assistant scope line.</summary>
    public string ViewLabel(SalesData? data) => Privilege switch
    {
        RoleCode.SM => "Sales Manager view",
        RoleCode.TL => $"Team Lead view · {Person(data, LeadId)}",
        _ => $"Sales Rep view · {Person(data, RepId)}",
    };
}
