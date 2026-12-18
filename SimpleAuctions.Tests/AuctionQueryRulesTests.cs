using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class AuctionQueryRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    // Unit test 1: Active auctions exclude ended auctions.
    [Fact]
    public void GetActiveAuctions_ExcludesEndedAuctions()
    {
        // Create two ended and two ongoing auctions.
        var auctions = new List<Auction>
        {
            new Auction(2, "Ended exact", "Test description", 10000m, "Manual", Now.AddDays(-1), Now, 1),
            new Auction(1, "Ended past", "Test description", 10000m, "Manual", Now.AddDays(-1), Now.AddMinutes(-10), 1),
            new Auction(3, "Active soon", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(1), 1),
            new Auction(4, "Active later", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(5), 1)
        };

        // Filter active auctions without sorting.
        var result = AuctionQueryRules.GetActiveAuctions(auctions, [], sort: null, Now);

        // Verify only ongoing auctions remain and their status is correct.
        Assert.Null(result.Error);
        Assert.NotNull(result.Auctions);
        Assert.Equal([3, 4], result.Auctions.Select(a => a.Id));
        Assert.All(result.Auctions, a =>
        {
            Assert.False(a.Ended);
            Assert.Equal("ongoing", a.Status);
        });
    }

    // Unit test 2: Active auctions calculate highest bid as current price and count bids.
    [Fact]
    public void GetActiveAuctions_CalculatesCurrentPriceAndBidCount()
    {
        //Create one auction with and one without bids.
        var auctions = new List<Auction>
        {
            new Auction(1, "With bids", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(2), 1),
            new Auction(2, "Without bids", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(3), 1)
        };

        var bids = new List<Bid>
        {
            new Bid(1, 50000m, Now.AddMinutes(-5), BuyerId:2, AuctionId:1),
            new Bid(2, 62000m, Now.AddMinutes(-1), BuyerId:3, AuctionId:1)
        };

        var result = AuctionQueryRules.GetActiveAuctions(auctions, bids, sort: null, Now);

        Assert.Null(result.Error);
        var withBids = Assert.Single(result.Auctions!, a => a.Id == 1);
        Assert.Equal(62000m, withBids.CurrentPrice);
        Assert.Equal(2, withBids.BidCount);

        var withoutBids = Assert.Single(result.Auctions!, a => a.Id == 2);
        Assert.Null(withoutBids.CurrentPrice);
        Assert.Equal(0, withoutBids.BidCount);
    }

    // Unit test 3: Default sorting orders active auctions by ending soonest first
    [Fact]
    public void GetActiveAuctions_DefaultSort_OrdersByEndingSoonestFirst()
    {
        // Create three active auctions with different EndTimes.
        var auctions = new List<Auction>
        {
            new Auction(1, "In 1h", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(5), 1),
            new Auction(2, "In 2h", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(1), 1),
            new Auction(3, "In 3h", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(3), 1)
        };

        // Fetch active auctions with no sort parameter.
        var result = AuctionQueryRules.GetActiveAuctions(auctions, [], sort: null, Now);

        // Verify the auctions are ordered from earliest to latest EndTime.
        Assert.Null(result.Error);
        Assert.Equal([2, 3, 1], result.Auctions!.Select(a => a.Id));
    }

    //Test 4: Sorting by priceAsc orders active auctions from lowest to highest price.
    [Fact]
    public void GetActiveAuctions_SortByPriceAsc_OrdersLowestPriceFirst()
    {
        var auctions = new List<Auction>
        {
            new Auction(1, "Expensive", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(2), 1),
            new Auction(2, "No bids", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(1), 1),
            new Auction(3, "Cheaper", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(3), 1)
        };

        //Added bids to expensive and cheaper auctions.
        var bids = new List<Bid>
        {
            new Bid(1, 80000m, Now.AddMinutes(-2), BuyerId:2, AuctionId:1),
            new Bid(2, 25000m, Now.AddMinutes(-1), BuyerId:3, AuctionId:3)
        };

        // Fetch active auctions sorted by ascending price.
        var result = AuctionQueryRules.GetActiveAuctions(auctions, bids, sort: "priceAsc", Now);

        // Verify the auctions are ordered from no bids/lowest price to highest.
        Assert.Null(result.Error);
        Assert.Equal([2, 3, 1], result.Auctions!.Select(a => a.Id));
    }

    //Test 5: Sorting by priceDesc orders active auctions from highest to lowest price.
    [Fact]
    public void GetActiveAuctions_SortByPriceDesc_OrdersHighestPriceFirst()
    {
        var auctions = new List<Auction>
        {
            new Auction(1, "Expensive", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(3), 1),
            new Auction(2, "No bids", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(1), 1),
            new Auction(3, "Cheaper", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(2), 1)
        };
        var bids = new List<Bid>
        {
            new Bid(1, 80000m, Now.AddMinutes(-2), BuyerId:2, AuctionId:1),
            new Bid(2, 25000m, Now.AddMinutes(-1), BuyerId:3, AuctionId:3)
        };

        var result = AuctionQueryRules.GetActiveAuctions(auctions, bids, sort: "priceDesc", Now);

        Assert.Null(result.Error);
        Assert.Equal([1, 3, 2], result.Auctions!.Select(a => a.Id));
    }

    //Test 6: Sorting by newest orders active auctions by highest ID first.
    [Fact]
    public void GetActiveAuctions_SortByNewest_OrdersByIdDescending()
    {
        //Three different active auctions with different IDs and EndTimes.
        var auctions = new List<Auction>
        {
            new Auction(10, "Oldest", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(1), 1),
            new Auction(30, "Newest", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(2), 1),
            new Auction(20, "Middle", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(3), 1)
        };

        //Fetch auctions by newest first
        var result = AuctionQueryRules.GetActiveAuctions(auctions, [], sort: "newest", Now);

        //Verify that auctions are ordered highest to lowest ID.
        Assert.Null(result.Error);
        Assert.Equal([30, 20, 10], result.Auctions!.Select(a => a.Id));
    }

    //Test 7: Invalid sort parameter returns error
    [Fact]
    public void GetActiveAuctions_InvalidSortParameter_ReturnsError()
    {
        // Create valid active auction
        var auctions = new List<Auction>
        {
            new Auction(1, "Volvo", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(1), 1)
        };

        // Call with unsupported sort value
        var result = AuctionQueryRules.GetActiveAuctions(auctions, [], sort: "invalidSort", Now);

        // Verify error is returned and no auctions list is included.
        Assert.NotNull(result.Error);
        Assert.Null(result.Auctions);
    }

    [Fact]
    public void GetActiveAuctions_ExcludesNotStartedAuctions()
    {
        var auctions = new List<Auction>
        {
            new Auction(1, "Active", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(2), 1),
            new Auction(2, "Starts next week", "Test description", 10000m, "Automatic", Now.AddDays(7), Now.AddDays(10), 1)
        };

        var result = AuctionQueryRules.GetActiveAuctions(auctions, [], sort: null, Now);

        Assert.Null(result.Error);
        var single = Assert.Single(result.Auctions!);
        Assert.Equal(1, single.Id);
    }

    [Fact]
    public void GetActiveAuctions_SortByPriceAsc_UsesStartPriceWhenNoBids()
    {
        var auctions = new List<Auction>
        {
            new Auction(1, "High start price no bids", "Test description", 90000m, "Automatic", Now.AddHours(-1), Now.AddHours(2), 1),
            new Auction(2, "Lower bid", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(3), 1)
        };
        var bids = new List<Bid>
        {
            new Bid(1, 20000m, Now.AddMinutes(-5), BuyerId: 2, AuctionId: 2)
        };

        var result = AuctionQueryRules.GetActiveAuctions(auctions, bids, sort: "priceAsc", Now);

        Assert.Null(result.Error);
        Assert.Equal([2, 1], result.Auctions!.Select(a => a.Id));
    }

    [Fact]
    public void GetActiveAuctions_ExcludesCancelledAuctions()
    {
        var auctions = new List<Auction>
        {
            new(1, "Active", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(2), 1),
            new(2, "Cancelled", "Test description", 10000m, "Manual", Now.AddHours(-1), Now.AddHours(2), 1, IsCancelled: true)
        };

        var result = AuctionQueryRules.GetActiveAuctions(auctions, [], sort: null, Now);

        Assert.Null(result.Error);
        var returned = Assert.Single(result.Auctions!);
        Assert.Equal(1, returned.Id);
    }
}
