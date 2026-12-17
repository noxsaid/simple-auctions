using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class AuctionFilterRulesTests
{
    //Fixed reference time so active/ended checks are predictable.
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    // Sampleauctions across two categories (SUV, Sedan) and both statuses (ongoig, ended).
    private static List<Auction> SampleAuctions() =>
    [
        new(1, "Volvo XC60", "Test description", 10000m, "Automatic", Now.AddDays(-2), Now.AddDays(2), 10),
        new(2, "BMW M3", "Test description", 10000m, "Manual", Now.AddDays(-2), Now.AddDays(3), 10),
        new(3, "Audi Q7", "Test description", 10000m, "Automatic", Now.AddDays(-3), Now.AddDays(-1), 11),
        new(4, "Saab 9-5", "Test description", 10000m, "Manual", Now.AddDays(-3), Now.AddHours(-2), 12),
        new(5, "Volvo V90", "Test description", 10000m, "Automatic", Now.AddDays(1), Now.AddDays(5), 13)
    ];

    //Test 1: Filtering by category only should return both ongoing and ended matches, ignoring case
    [Fact]
    public void Filter_ByCategoryOnly_ReturnsMatchingAuctionsCaseInsensitive()
    {
        var result = AuctionFilterRules.Filter(SampleAuctions(), "automatic", null, Now);

        Assert.Null(result.Error);
        Assert.NotNull(result.Auctions);
        Assert.Equal([1, 3, 5], result.Auctions.Select(a => a.Id));
    }

    //Test 2: Filtering by status "ongoing" should only return auctions that have not ended
    [Fact]
    public void Filter_ByStatusOngoing_ReturnsOnlyOngoingAuctions()
    {
        var result = AuctionFilterRules.Filter(SampleAuctions(), null, "ongoing", Now);

        Assert.Null(result.Error);
        Assert.NotNull(result.Auctions);
        Assert.Equal([1, 2], result.Auctions.Select(a => a.Id));
        Assert.All(result.Auctions, a => Assert.False(a.Ended));
    }

    //Test 3: FIltering by status "ended" should only return auctions past EndTime
    [Fact]
    public void Filter_ByStatusEnded_ReturnsOnlyEndedAuctions()
    {
        var result = AuctionFilterRules.Filter(SampleAuctions(), null, "ended", Now);

        Assert.Null(result.Error);
        Assert.NotNull(result.Auctions);
        Assert.Equal([3, 4], result.Auctions.Select(a => a.Id));
        Assert.All(result.Auctions, a => Assert.True(a.Ended));
    }

    //Test 4: Combining category and status should only return auctions matching both criteria
    [Fact]
    public void Filter_ByCategoryAndStatus_ReturnsOnlyAuctionsMatchingBoth()
    {
        var result = AuctionFilterRules.Filter(SampleAuctions(), "Automatic", "ongoing", Now);

        Assert.Null(result.Error);
        Assert.NotNull(result.Auctions);
        var single = Assert.Single(result.Auctions);
        Assert.Equal(1, single.Id);
        Assert.Equal("ongoing", single.Status);
    }

    //Test 5: A valid filter with no matching auctions should return empty list without error.
    [Fact]
    public void Filter_WhenNothingMatches_ReturnEmptyList()
    {
        var result = AuctionFilterRules.Filter(SampleAuctions(), "Manual", "not_started", Now);

        Assert.Null(result.Error);
        Assert.NotNull(result.Auctions);
        Assert.Empty(result.Auctions);
    }

    //Test 6: Unknown status value should return validation error instead of results.
    [Fact]
    public void Filter_WithInvalidStatus_ReturnsError()
    {
        var result = AuctionFilterRules.Filter(SampleAuctions(), null, "invalid", Now);

        Assert.NotNull(result.Error);
        Assert.Null(result.Auctions);
    }

    [Fact]
    public void Filter_WithInvalidCategory_ReturnsError()
    {
        var result = AuctionFilterRules.Filter(SampleAuctions(), "Electric", null, Now);

        Assert.NotNull(result.Error);
        Assert.Null(result.Auctions);
    }

    [Fact]
    public void Filter_ByStatusNotStarted_ReturnsOnlyNotStartedAuctions()
    {
        var result = AuctionFilterRules.Filter(SampleAuctions(), null, "not_started", Now);

        Assert.Null(result.Error);
        Assert.NotNull(result.Auctions);
        var single = Assert.Single(result.Auctions);
        Assert.Equal(5, single.Id);
        Assert.False(single.Ended);
        Assert.Equal("not_started", single.Status);
    }

    [Fact]
    public void Filter_IncludesCancelledAuctionAndExposesCancellationFlag()
    {
        var cancelled = new Auction(
            6,
            "Cancelled auction",
            "Test description",
            10000m,
            "Manual",
            Now.AddHours(-1),
            Now.AddHours(1),
            10,
            IsCancelled: true);

        var result = AuctionFilterRules.Filter([cancelled], null, null, Now);

        Assert.Null(result.Error);
        var returned = Assert.Single(result.Auctions!);
        Assert.Equal(cancelled.Id, returned.Id);
        Assert.True(returned.IsCancelled);
    }
}
