// Mirrors the reference's src/ai/insights.test.ts
using SalesManagement.Ai;
using SalesManagement.Domain;
using static SalesManagement.Tests.TestFixture;

namespace SalesManagement.Tests;

public class InsightsTests
{
    private static readonly SampleInsightsProvider P = new(0);
    private static InsightRequest Req(string prompt, SalesData? data = null) => new(prompt, Scope.Company, "the company", data ?? MiniFixture(), Clock);

    [Fact]
    public void Top_location_is_grounded_in_session_data()
    {
        Assert.Contains("**TX** leads the company with 4 units", P.Compute(Req("Top location by units")).Text);
        var r = Commands.CreateOrder(MiniFixture(), new OrderDraft(5, 2, [new(13, 5)]), Clock);
        Assert.True(r.Ok);
        Assert.Contains("**CA** leads the company with 8 units", P.Compute(Req("top location", r.Data)).Text);
    }

    [Fact]
    public void Average_order_value() => Assert.Contains("$272.00", P.Compute(Req("Average order value")).Text);

    [Fact]
    public void Falls_back_for_unsupported_prompts() => Assert.Equal(SampleInsightsProvider.Fallback, P.Compute(Req("write me a poem")).Text);

    [Fact]
    public async Task Can_be_cancelled()
    {
        var slow = new SampleInsightsProvider(1000);
        using var c = new CancellationTokenSource();
        var pr = slow.AnswerAsync(Req("top location"), c.Token);
        c.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pr);
    }
}
