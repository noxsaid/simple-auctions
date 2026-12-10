using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class AuctionResultRulesTests
{
    //A set EndTime for all tests, so they all behave the same no matter what day.
    private static readonly DateTimeOffset EndTime = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    // Helper method creates reusable test car auction.
    private static Auction CreateCarAuction(int sellerId = 1) =>
    new(1, "Volvo V70 D4 Momentum 2015", EndTime, sellerId);

    // Marks method as xUnit test case to be run automatically.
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
}