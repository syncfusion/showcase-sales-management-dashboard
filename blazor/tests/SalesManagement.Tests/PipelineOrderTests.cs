// Mirrors the reference's src/domain/pipelineOrder.test.ts
using SalesManagement.Domain;

namespace SalesManagement.Tests;

public class PipelineOrderTests
{
    [Fact]
    public void A_column_nobody_arranged_keeps_its_default_order()
    {
        Assert.Equal([5, 4, 3], PipelineOrderRules.ArrangeColumn([5, 4, 3]));
        Assert.Equal([5, 4, 3], PipelineOrderRules.ArrangeColumn([5, 4, 3], []));
    }

    [Fact]
    public void Placed_cards_keep_their_remembered_order() =>
        Assert.Equal([3, 5, 4], PipelineOrderRules.ArrangeColumn([5, 4, 3], [3, 5, 4]));

    [Fact]
    public void A_card_that_was_never_placed_sits_above_the_placed_ones_a_card_that_left_the_column_is_dropped()
    {
        Assert.Equal([6, 3, 5, 4], PipelineOrderRules.ArrangeColumn([6, 5, 4, 3], [3, 5, 4]));
        Assert.Equal([3, 5], PipelineOrderRules.ArrangeColumn([5, 3], [3, 9, 5]));
    }

    [Fact]
    public void A_card_lands_before_the_card_at_the_drop_index()
    {
        Assert.Equal([9, 5, 4, 3], PipelineOrderRules.PlaceInColumn([5, 4, 3], [5, 4, 3], 9, 0));
        Assert.Equal([5, 4, 9, 3], PipelineOrderRules.PlaceInColumn([5, 4, 3], [5, 4, 3], 9, 2));
    }

    [Fact]
    public void A_drop_index_past_the_last_card_lands_last()
    {
        Assert.Equal([5, 4, 3, 9], PipelineOrderRules.PlaceInColumn([5, 4, 3], [5, 4, 3], 9, 3));
        Assert.Equal([5, 4, 3, 9], PipelineOrderRules.PlaceInColumn([5, 4, 3], [5, 4, 3], 9, 99));
    }

    [Fact]
    public void Reordering_within_a_column_moves_only_that_card()
    {
        Assert.Equal([3, 5, 4], PipelineOrderRules.PlaceInColumn([5, 4, 3], [5, 4, 3], 3, 0));
        Assert.Equal([4, 5, 3], PipelineOrderRules.PlaceInColumn([5, 4, 3], [5, 4, 3], 5, 1));
        Assert.Equal([4, 3, 5], PipelineOrderRules.PlaceInColumn([5, 4, 3], [5, 4, 3], 5, 2));
    }

    [Fact]
    public void With_a_filter_on_the_drop_is_placed_among_the_cards_shown_and_hidden_cards_keep_their_places()
    {
        // Shown: 5 and 3; hidden by the filter: 4 and 2.
        Assert.Equal([5, 4, 9, 3, 2], PipelineOrderRules.PlaceInColumn([5, 4, 3, 2], [5, 3], 9, 1));
        Assert.Equal([5, 4, 3, 9, 2], PipelineOrderRules.PlaceInColumn([5, 4, 3, 2], [5, 3], 9, 2));
        Assert.Equal([9, 5, 4, 3, 2], PipelineOrderRules.PlaceInColumn([5, 4, 3, 2], [5, 3], 9, 0));
    }

    [Fact]
    public void A_drop_into_a_column_with_nothing_shown_goes_to_the_top()
    {
        Assert.Equal([9], PipelineOrderRules.PlaceInColumn([], [], 9, 0));
        Assert.Equal([9, 4, 2], PipelineOrderRules.PlaceInColumn([4, 2], [], 9, 0));
    }
}
