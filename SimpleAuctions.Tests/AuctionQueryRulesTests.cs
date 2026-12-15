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
            new() { Id = 4, Name = "Active later", EndTime = Now.AddHours(5), SellerId = 1 },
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
}