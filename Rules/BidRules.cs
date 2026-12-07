namespace SimpleAuctions.Rules;

public static class BidRules
{
    // 
    public static string? Validate(decimal amount, decimal? currentHighestBid, int buyerId, int sellerId, DateTimeOffset now, DateTimeOffset endTime)
    {
        // Rule that checks if the auction time has expired or not.
        // If it has then it returns the message. 
        if (now >= endTime)
            return "Auction has already ended.";
        
        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";

        
        

        return null;
    }
}
