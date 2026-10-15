// Mirrors the reference's src/data/fixtures.test.ts
using System.Text.Json;
using SalesManagement.Data;
using SalesManagement.Domain;

namespace SalesManagement.Tests;

public class FixturesTests
{
    private static readonly SalesData data = Load();
    private static readonly DateTime AnchorNow = new(2026, 10, 6, 18, 0, 0);

    private static SalesData Load()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "data");
        var texts = FixtureParser.Files.ToDictionary(n => n, n => File.ReadAllText(Path.Combine(dir, $"{n}.json")));
        // Deserialize without validation or rebasing, as the reference test reads the raw JSON.
        return System.Text.Json.Nodes.JsonNode.Parse("{" + string.Join(",", texts.Select(kv => $"\"{kv.Key}\":{kv.Value}")) + "}")!
            .Deserialize<SalesData>(Json.Options)!;
    }

    [Fact]
    public void Pass_validation() => Assert.Empty(FixtureValidator.ValidateFixtures(data));

    [Fact]
    public void Give_every_scope_non_empty_dashboards()
    {
        Assert.True(Selectors.Kpis(data, Scope.Company, AnchorNow).Orders > 300);
        foreach (var tl in Selectors.TeamLeads(data)) Assert.True(Selectors.Kpis(data, Scope.Team(tl.Id), AnchorNow).Orders > 0);
        foreach (var sr in Selectors.SalesReps(data)) Assert.True(Selectors.Kpis(data, Scope.Rep(sr.Id), AnchorNow).Orders > 0);
        Assert.True(Selectors.UnitsByMonthLocation(data, Scope.Company, AnchorNow).All(r => r.TX + r.CA + r.NY + r.WA > 0));
    }

    [Fact]
    public void Keep_client_16_as_a_prospect_with_no_orders() => Assert.DoesNotContain(data.Orders, o => o.ClientId == 16);
}
