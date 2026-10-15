// Mirrors the reference's src/domain/pipelineOrder.ts
namespace SalesManagement.Domain;

/// <summary>
/// Card order on the order pipeline board. Order status is business data and lives in the store; where a card
/// sits inside its column is the viewer's arrangement, remembered per column as a list of order ids
/// (the reference's <c>PipelineOrder = Partial&lt;Record&lt;OrderStatus, number[]&gt;&gt;</c>; use
/// <c>Dictionary&lt;OrderStatus, IReadOnlyList&lt;int&gt;&gt;</c>, which serializes with Json.Options as {"New": [..]}).
/// </summary>
public static class PipelineOrderRules
{
    /// <summary>
    /// The order of one column's cards. <paramref name="ids"/> is the column in its default order (newest first). Cards the
    /// viewer has placed keep their remembered order; cards that were never placed (a new order, or one moved with a
    /// button instead of a drop) sit above them in the default order.
    /// </summary>
    public static IReadOnlyList<int> ArrangeColumn(IReadOnlyList<int> ids, IReadOnlyList<int>? remembered = null)
    {
        var present = ids.ToHashSet();
        var kept = (remembered ?? []).Where(present.Contains).ToList();
        var placed = kept.ToHashSet();
        return [.. ids.Where(id => !placed.Contains(id)), .. kept];
    }

    /// <summary>
    /// Puts <paramref name="id"/> into a column at the position where it was dropped. <paramref name="column"/> is the whole
    /// column in display order and <paramref name="visible"/> the cards currently shown (a filter may hide some), both without
    /// the id. <paramref name="dropIndex"/> counts visible cards: the card lands just before the visible card at that index,
    /// or after the last visible one.
    /// </summary>
    public static IReadOnlyList<int> PlaceInColumn(IReadOnlyList<int> column, IReadOnlyList<int> visible, int id, int dropIndex)
    {
        var rest = column.Where(x => x != id).ToList();
        var shown = visible.Where(x => x != id).ToList();
        var index = Math.Max(0, Math.Min(dropIndex, shown.Count));
        int at;
        if (index < shown.Count) at = rest.IndexOf(shown[index]);
        else if (shown.Count > 0) at = rest.IndexOf(shown[^1]) + 1;
        else at = 0;
        if (at < 0) at = rest.Count;
        return [.. rest.Take(at), id, .. rest.Skip(at)];
    }
}
