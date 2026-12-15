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
            new() { Id = 1, Name = "Ended past", EndTime = Now.AddMinutes(-10), SellerId = 1 },
            new() { Id = 2, Name = "Ended exact", EndTime = Now, SellerId = 1 },
            new() { Id = 3, Name = "Active soon", EndTime = Now.AddHours(1), SellerId = 1 },
            new() { Id = 4, Name = "Active later", EndTime = Now.AddHours(5), SellerId = 1 }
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
            new() { Id = 1, Name = "With bids", EndTime = Now.AddHours(2), SellerId = 1 },
            new() { Id = 2, Name = "Without bids", EndTime = Now.AddHours(3), SellerId = 1 }
        };

        var bids = new List<Bid>
        {
            new() { Id = 1, AuctionId = 1, Amount = 50000m, BuyerId = 2, Time = Now.AddMinutes(-5) },
            new() { Id = 2, AuctionId = 1, Amount = 62000m, BuyerId = 3, Time = Now.AddMinutes(-1) }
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
            new() { Id = 1, Name = "In 1h", EndTime = Now.AddHours(5), SellerId = 1 },
            new() { Id = 2, Name = "In 2h", EndTime = Now.AddHours(1), SellerId = 1 },
            new() { Id = 3, Name = "In 3h", EndTime = Now.AddHours(3), SellerId = 1 }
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
            new() { Id = 1, Name = "Expensive", EndTime = Now.AddHours(2), SellerId = 1 },
            new() { Id = 2, Name = "No bids", EndTime = Now.AddHours(1), SellerId = 1 },
            new() { Id = 3, Name = "Cheaper", EndTime = Now.AddHours(3), SellerId = 1 }
        };

        //Added bids to expensive and cheaper auctions.
        var bids = new List<Bid>
        {
            new() { Id = 1, AuctionId = 1, Amount = 80000m, BuyerId = 2, Time = Now.AddMinutes(-2) },
            new() { Id = 2, AuctionId = 3, Amount = 25000m, BuyerId = 3, Time = Now.AddMinutes(-1) }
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
            new() { Id = 1, Name = "Expensive", EndTime = Now.AddHours(3), SellerId = 1 },
            new() { Id = 2, Name = "No bids", EndTime = Now.AddHours(1), SellerId = 1 },
            new() { Id = 3, Name = "Cheaper", EndTime = Now.AddHours(2), SellerId = 1 }
        };
        var bids = new List<Bid>
        {
            new() { Id = 1, AuctionId = 1, Amount = 80000m, BuyerId = 2, Time = Now.AddMinutes(-2) },
            new() { Id = 2, AuctionId = 3, Amount = 25000m, BuyerId = 3, Time = Now.AddMinutes(-1) }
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
            new() { Id = 10, Name = "Oldest", EndTime = Now.AddHours(1), SellerId = 1 },
            new() { Id = 30, Name = "Newest", EndTime = Now.AddHours(2), SellerId = 1 },
            new() { Id = 20, Name = "Middle", EndTime = Now.AddHours(3), SellerId = 1 }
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
            new() { Id = 1, Name = "Volvo", EndTime = Now.AddHours(1), SellerId = 1}
        };

        // Call with unsupported sort value
        var result = AuctionQueryRules.GetActiveAuctions(auctions, [], sort: "invalidSort", Now);

        // Verify error is returned and no auctions list is included.
        Assert.NotNull(result.Error);
        Assert.Null(result.Auctions);
    }
}