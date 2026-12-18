using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class AuctionResultRulesTests
{
    //A set EndTime for all tests, so they all behave the same no matter what day.
    private static readonly DateTimeOffset EndTime = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    // Helper method creates reusable test car auction.
    private static Auction CreateCarAuction(int sellerId = 1) =>
    new(1, "Volvo V70 D4 Momentum 2015", "Test description", 10000m, "Manual", EndTime.AddDays(-1), EndTime, sellerId);

    // Marks method as xUnit test case to be run automatically, First test.
    [Fact]
    public void OngoingAuction_WithNoBids_HasNoPriceAndNoWinner()
    {

        var auction = CreateCarAuction();

        //Set simulated current time to an hour before end of auction.
        var now = EndTime.AddHours(-1);

        //run rule to be tested with empty list of bids
        var result = AuctionResultRules.Evaluate(auction, [], now);

        //Verify that auction isn't marked as ended.
        Assert.False(result.Ended);

        //Verify that status text is "ongoing"
        Assert.Equal("ongoing", result.Status);

        //Verify that there's no current price if no bids exist.
        Assert.Null(result.CurrentPrice);

        // Verify that there's no winner selected.
        Assert.Null(result.WinnerId);

        //Verify that returned bid list is empty.
        Assert.Empty(result.Bids);
    }

    //Test 2, A finished auction without bids.
    [Fact]
    public void EndedAuction_WithNoBids_HasNoWinner()
    {

        var auction = CreateCarAuction();

        //Set the time 1 minute after EndTime.
        var now = EndTime.AddMinutes(1);

        //Evaluates the auction without any bids.
        var result = AuctionResultRules.Evaluate(auction, [], now);

        //The CurrentPrice and winnerId are null in this context since we don't have any bids.
        Assert.True(result.Ended);
        Assert.Equal("ended", result.Status);
        Assert.Null(result.CurrentPrice);
        Assert.Null(result.WinnerId);
    }

    //Test 3: Ongoing auction with a single bid
    [Fact]
    public void OngoingAuction_WithOneBid_ShowsCurrentPriceButNoWinnerYet()
    {
        var auction = CreateCarAuction();

        //Add a valid bid of 50 000 SEK.
        var bids = new List<Bid>
        {
            new(1, 50000m, EndTime.AddHours(-2), BuyerId: 2, AuctionId: 1)
        };

        //Act: 30 minutes left until EndTime
        var result = AuctionResultRules.Evaluate(auction, bids, EndTime.AddMinutes(-30));

        // the current price is 50 000 and it's visible, but no winner is asserted while auction is ongoing.
        Assert.False(result.Ended);
        Assert.Equal("ongoing", result.Status);
        Assert.Equal(50000m, result.CurrentPrice);
        Assert.Null(result.WinnerId);
        //Makes sure that the list consists of precisely one bid.
        Assert.Single(result.Bids);
    }

    //Test 4: An ended auction with a single bidder, who wins.

    [Fact]
    public void EndedAuction_WithOneBid_ThatBidderWins()
    {

        var auction = CreateCarAuction();
        var bids = new List<Bid>
        {
            new(1, 50000m, EndTime.AddHours(-2), BuyerId: 2, AuctionId: 1)
        };

        // Act: Evaluate auction 1 minute after EndTime so it counts as ended.
        var result = AuctionResultRules.Evaluate(auction, bids, EndTime.AddMinutes(1));


        Assert.True(result.Ended);
        Assert.Equal("ended", result.Status);
        Assert.Equal(50000m, result.CurrentPrice);

        //Verify that bidder 2 is winner post EndTime.
        Assert.Equal(2, result.WinnerId);
        Assert.Single(result.Bids);
    }

    //Test 5: Ended auction with multiple bids should pick highest bid as winner.

    [Fact]
    public void EndedAuction_WithMultipleBids_HighestBidWins()
    {
        var auction = CreateCarAuction();

        // Four bids in mixed order
        var bids = new List<Bid>
        {
            new(1, 52000m, EndTime.AddHours(-4), BuyerId: 2, AuctionId: 1),
            new(2, 56001m, EndTime.AddHours(-3), BuyerId: 5, AuctionId: 1),
            new(3, 55000m, EndTime.AddHours(-2), BuyerId: 3, AuctionId: 1),
            new(4, 56000m, EndTime.AddHours(-1), BuyerId: 4, AuctionId: 1),
        };

        var result = AuctionResultRules.Evaluate(auction, bids, EndTime);

        Assert.True(result.Ended);
        Assert.Equal("ended", result.Status);

        //the winner, highest bid and their ID.
        Assert.Equal(56001m, result.CurrentPrice);
        Assert.Equal(5, result.WinnerId);
        Assert.Equal(4, result.Bids.Count);
    }

    //Test 6: Equal highest bids should pick the earlier one as winner.

    [Fact]
    public void EndedAuction_WithEqualHighestBids_TheEarlierOneWins()
    {
        var auction = CreateCarAuction();

        //two equal bids, earlier one is put last to make sure they are actually compared.
        var bids = new List<Bid>
        {
            new(1, 12345m, EndTime.AddHours(-1), BuyerId: 3, AuctionId: 1),
            new(2, 12345m, EndTime.AddHours(-2), BuyerId: 2, AuctionId: 1)
        };

        var result = AuctionResultRules.Evaluate(auction, bids, EndTime.AddSeconds(1));

        Assert.True(result.Ended);
        Assert.Equal("ended", result.Status);
        Assert.Equal(12345m, result.CurrentPrice);
        Assert.Equal(2, result.WinnerId);
        Assert.Equal(2, result.Bids.Count);
    }
    
    //Test 7: Invalid bids which are placed after EndTime/by seller will be ignored.
    [Fact]
    public void EndedAuction_IgnoresInvalidBids()
    {
        //Auction owned by seller 1
        var auction = CreateCarAuction(sellerId: 1);
        var bids = new List<Bid>
        {
            new(1, 56000m, EndTime.AddMinutes(-2), BuyerId:2, AuctionId: 1),
            //Invalid, placed a minute after EndTime
            new(2, 56600m, EndTime.AddMinutes(1), BuyerId:3, AuctionId: 1),
            //Invalid, placed by the seller
            new(3, 56500m, EndTime.AddMinutes(-1), BuyerId:1, AuctionId: 1)
        };

        var result = AuctionResultRules.Evaluate(auction, bids, EndTime.AddMinutes(2));

        Assert.True(result.Ended);
        Assert.Equal("ended", result.Status);
        Assert.Equal(56000m, result.CurrentPrice);
        Assert.Equal(2, result.WinnerId);
    }

    [Fact]
    public void NotStartedAuction_BeforeStartTime_ReturnsNotStartedStatus()
    {
        var auction = CreateCarAuction();
        var now = auction.StartTime.AddHours(-1);

        var result = AuctionResultRules.Evaluate(auction, [], now);

        Assert.False(result.Ended);
        Assert.Equal("not_started", result.Status);
        Assert.Null(result.CurrentPrice);
        Assert.Null(result.WinnerId);
    }

    [Fact]
    public void CancelledAuction_WithValidBids_NeverHasWinner()
    {
        var auction = CreateCarAuction() with { IsCancelled = true };
        var bids = new List<Bid>
        {
            new(1, 50000m, EndTime.AddHours(-2), BuyerId: 2, AuctionId: auction.Id)
        };

        var result = AuctionResultRules.Evaluate(auction, bids, EndTime.AddMinutes(1));

        Assert.True(result.Ended);
        Assert.Null(result.WinnerId);
        Assert.Equal(50000m, result.CurrentPrice);
    }
}
