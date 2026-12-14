using SimpleAuctions.Rules;
using Xunit;

namespace SimpleAuctions.Tests;

public class BidRulesTest
{
    // Made a fixed fake timestap and stored it in now.
    private static readonly DateTimeOffset Now = new(2026,12,10,12,0,0, TimeSpan.Zero);

    // Adds 1 hour in now timestamp for the test.
    private static readonly DateTimeOffset FutureEnd= Now.AddHours(1);
    

    // XUnit tests. Valid Bids and Basic rules. 

    [Fact]
    public void Validate_FirstValidBid_ReturnsNull()
    {
        // Inatilised amount decimal the m in the end is for the decimal.
        // Inatilised currentHighestBid to null. So no current bid.
        decimal amount= 100m;
        decimal? currentHighestBid= null;

        // Buyer (2) and seller(1) are not the same and auction ends in 1 hour.
        string? error = BidRules.Validate(amount,currentHighestBid,buyerId:2, sellerId:1, Now, FutureEnd);

        // Null means all rules passed. 
        Assert.Null(error);
    }

    [Fact]
    public void Validate_BidHigerThenCurrentHighest_ReturnsNull()
    {
        // New bid is 100.01, current highest is 100.
        string? error = BidRules.Validate(100.01m, currentHighestBid: 100m, buyerId: 2, sellerId: 1, Now, FutureEnd);

        Assert.Null(error);
    }

    [Fact]
    public void Validate_SellerBidsHisOwnItem_ReturnsError()
    {
        // The seller: 1 tries to bid on his own auction buyer:1.
        string? error= BidRules.Validate(100.01m, currentHighestBid: null,buyerId:1, sellerId:1, Now, FutureEnd);
        
        Assert.NotNull(error);
        Assert.Contains("Seller",error);
    }

    [Fact]
    public void Validate_ZeorOrNegativeBid_ReturnsError()
    {
        // The bid is zero or in negative.
        string? zeroError= BidRules.Validate(0m, currentHighestBid:null, buyerId:2, sellerId:1, Now, FutureEnd);
        string? negativeError= BidRules.Validate(-50m, currentHighestBid:null, buyerId:2, sellerId:1, Now, FutureEnd);
        
        Assert.NotNull(zeroError);
        Assert.NotNull(negativeError);
    }

    [Fact]
    public void Validate_MoreThenTwoDecimals_ReturnError()
    {
        // There are more then 2 decimals in amount.
        string? error= BidRules.Validate(99.999m, currentHighestBid:null, buyerId:2, sellerId:1, Now, FutureEnd);
        
        Assert.NotNull(error);
        Assert.Contains("decimal",error);
    }

    [Fact]
    public void Validate_BidLowerThenCurrentHighest_ReturnsError()
    {
        // Here the bid is lower then currentHighestBid.
        string? error= BidRules.Validate(100m, currentHighestBid:200, buyerId:2, sellerId:1, Now, FutureEnd);
        
        Assert.NotNull(error);
        Assert.Contains("higher",error);
        
    }

    [Fact]
    public void Validate_BidAfterEndTime_ReturnsError()
    {
        // Auction ended 1 minute ago.
        DateTimeOffset pastTime= Now.AddMinutes(-1); 
 
        string? error= BidRules.Validate(400m, currentHighestBid:null, buyerId:2, sellerId:1, Now, pastTime);
    
        Assert.NotNull(error);
        Assert.Contains("ended",error);

    }

    [Fact]
    public void Validate_BidAtExactEndTime_ReturnsError()
    {
        // (Endtime = Now) bid at the exact time the auctions closes. 
        string? error= BidRules.Validate(300m, currentHighestBid:null, buyerId:2, sellerId:1, Now, endTime:Now);

        Assert.NotNull(error);
        Assert.Contains("ended", error);
    }

}