namespace SimpleAuctions.Rules;

public static class BidRules
{
    public static string? Validate(decimal amount, decimal? currentHighestBid, int buyerId, int sellerId, DateTimeOffset now, DateTimeOffset endTime)
    {
        if (now >= endTime)
            return "Auction has already ended.";
        
        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";

        
        

        return null;
    }
}
