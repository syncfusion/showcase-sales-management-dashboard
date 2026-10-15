// Mirrors the reference's src/ai/InsightsProvider.ts
using SalesManagement.Domain;

namespace SalesManagement.Ai;

public sealed record InsightRequest(string Prompt, Scope Scope, string ScopeLabel, SalesData Data, DateTime Now);
public sealed record InsightEvidence(string Selector, string Key, double Value);
/// <summary><see cref="Kind"/> is "sample" or "live".</summary>
public sealed record InsightResponse(string Text, string Kind, IReadOnlyList<InsightEvidence> Evidence);

/// <summary>Replaceable AI boundary. A customer implementation calls its own server, which holds any model credentials.</summary>
public interface IInsightsProvider
{
    string Label { get; }
    IReadOnlyList<string> Suggestions(Scope scope);
    /// <summary>Cancelling <paramref name="ct"/> throws OperationCanceledException (the reference rejects with 'Cancelled').</summary>
    Task<InsightResponse> AnswerAsync(InsightRequest request, CancellationToken ct);
}
