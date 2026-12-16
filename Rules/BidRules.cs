namespace SimpleAuctions.Rules;

public static class BidRules
{
    // Checks all rules for placing a bid on an auction.
    // Returns null if the bid is valid or an error message string if the bid is rejected.
    public static string? Validate(decimal amount,decimal startPrice, decimal? currentHighestBid, int buyerId, int sellerId, DateTimeOffset now,DateTimeOffset startTime, DateTimeOffset endTime)
    {
        // Rule that checks if the auction time has expired or not.

        // rejects bid that are placed before auction has started
        if ( now< startTime)
            return "Auction has not started yet.";

        // If it has then it returns the message. 
        if (now >= endTime)
            return "Auction has already ended.";

        // Rule that checks if the seller is trying to bid on their own auction.
        if (buyerId == sellerId)
            return "Seller cannot bid on their own auction.";

        // Rule that checks if the amount is more then zero. 
        if (amount <= 0)
            return "The bid must be higher then zero.";

        // (Existing Rule) that checks if the amount of decimals are more then 2 or not.
        if (decimal.Round(amount, 2) != amount)
            return "Amount must have at most two decimal places.";

        // the first bid must be at least the start price
        if (currentHighestBid is null && amount < startPrice)
            return $"Bid must me atleast the start price ({startPrice:0.00})";

        // If there is already a bid on this auction (not null) then the bid must be higher then the current bid.
        // If currentHighestBid is null, this is the first bid ever placed, so any positive amount is allowed.
        if (currentHighestBid is not null && amount <= currentHighestBid.Value)
            return $"Bid must be higher then the current highest bid ({currentHighestBid.Value:0.00})";

        // All rules have passed. This tells the bidrepository that it is safe to save the bid.
        return null;
    }
}
