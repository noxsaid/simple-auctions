using SimpleAuctions.Rules;
using Xunit;

namespace SimpleAuctions.Tests;

public class BidRulesTest
{
    // Made a fixed fake timestap and stored it in now.
    private static readonly DateTimeOffset Now = new(2026,12,10,12,0,0, TimeSpan.Zero);

    //sets the auction start time 1 hour before Now so test auctions are already open to bid
    private static readonly DateTimeOffset PastStart = Now.AddHours(-1);

    // Adds 1 hour in now timestamp for the test.
    private static readonly DateTimeOffset FutureEnd= Now.AddHours(1);

    // sets minimum starting price used for the bid validation tests
    private const decimal StartPrice = 100m; 
    

    // XUnit tests. Valid Bids and Basic rules. 

    [Fact]
    public void Validate_FirstValidBid_ReturnsNull()
    {
        // Inatilised amount decimal the m in the end is for the decimal.
        // Inatilised currentHighestBid to null. So no current bid.
        decimal amount= 100m;
        decimal? currentHighestBid= null;

        // Buyer (2) and seller(1) are not the same and auction ends in 1 hour.
        string? error = BidRules.Validate(amount,StartPrice,currentHighestBid,buyerId:2, sellerId:1, Now,PastStart, FutureEnd);

        // Null means all rules passed. 
        Assert.Null(error);
    }

    [Fact]
    public void Validate_BidHigerThenCurrentHighest_ReturnsNull()
    {
        // New bid is 100.01, current highest is 100.
        string? error = BidRules.Validate(100.01m, StartPrice, currentHighestBid: 100m, buyerId: 2, sellerId: 1, Now,PastStart, FutureEnd);

        Assert.Null(error);
    }

    // test verifying bids before StartTime are rejected
    [Fact]
    public void Validate_BidBeforeStartTime_ReturnsError()
    {
        DateTimeOffset futureStart = Now.AddMinutes(10);
        string? error = BidRules.Validate(150m, StartPrice, currentHighestBid: null, buyerId: 2, sellerId: 1, Now, futureStart, FutureEnd);

        Assert.NotNull(error);
        Assert.Contains("started", error);
    }

    // a test verifying first bid below StartPrice is rejected
    [Fact]
    public void Validate_FirstBidLowerThanStartPrice_ReturnsError()
    {
        string? error = BidRules.Validate(99.99m, StartPrice, currentHighestBid: null, buyerId: 2, sellerId: 1, Now, PastStart, FutureEnd);

        Assert.NotNull(error);
        Assert.Contains("start price", error);
    }

    [Fact]
    public void Validate_SellerBidsHisOwnItem_ReturnsError()
    {
        // The seller: 1 tries to bid on his own auction buyer:1.
        string? error= BidRules.Validate(100.01m,StartPrice, currentHighestBid: null,buyerId:1, sellerId:1, Now,PastStart, FutureEnd);
        
        Assert.NotNull(error);
        Assert.Contains("Seller",error);
    }

    [Fact]
    public void Validate_ZeorOrNegativeBid_ReturnsError()
    {
        // The bid is zero or in negative.
        string? zeroError= BidRules.Validate(0m, StartPrice,currentHighestBid:null, buyerId:2, sellerId:1, Now,PastStart, FutureEnd);
        string? negativeError= BidRules.Validate(-50m,StartPrice, currentHighestBid:null, buyerId:2, sellerId:1, Now,PastStart, FutureEnd);
        
        Assert.NotNull(zeroError);
        Assert.NotNull(negativeError);
    }

    [Fact]
    public void Validate_MoreThenTwoDecimals_ReturnError()
    {
        // There are more then 2 decimals in amount.
        string? error= BidRules.Validate(99.999m, StartPrice,currentHighestBid:null, buyerId:2, sellerId:1, Now,PastStart, FutureEnd);
        
        Assert.NotNull(error);
        Assert.Contains("decimal",error);
    }

    [Fact]
    public void Validate_BidLowerThenCurrentHighest_ReturnsError()
    {
        // Here the bid is lower then currentHighestBid.
        string? error= BidRules.Validate(100m,StartPrice, currentHighestBid:200, buyerId:2, sellerId:1, Now, PastStart, FutureEnd);
        
        Assert.NotNull(error);
        Assert.Contains("higher",error);
        
    }

    [Fact]
    public void Validate_BidAfterEndTime_ReturnsError()
    {
        // Auction ended 1 minute ago.
        DateTimeOffset pastTime= Now.AddMinutes(-1); 
 
        string? error= BidRules.Validate(400m, StartPrice,currentHighestBid:null, buyerId:2, sellerId:1, Now,PastStart, pastTime);
    
        Assert.NotNull(error);
        Assert.Contains("ended",error);

    }

    [Fact]
    public void Validate_BidAtExactEndTime_ReturnsError()
    {
        // (Endtime = Now) bid at the exact time the auctions closes. 
        string? error= BidRules.Validate(300m, StartPrice, currentHighestBid:null, buyerId:2, sellerId:1, Now,PastStart, endTime:Now);

        Assert.NotNull(error);
        Assert.Contains("ended", error);
    }

}