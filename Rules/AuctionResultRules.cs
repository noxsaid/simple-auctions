using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

//using record as a lightweight container for holding data
public record AuctionEvaluation(
bool Ended,
string Status,

//nullable in case no bids are set.
decimal? CurrentPrice,

//null while ongoing until finished.
int? WinnerId,

//ordered list of bids for this auction.
List<Bid> Bids
);

public static class AuctionResultRules
{
    public static AuctionEvaluation Evaluate(Auction auction, IEnumerable<Bid> bids, DateTimeOffset now)
    {
        //Check if current time has reached or passed EndTime
        var ended = now >= auction.EndTime;
        var status = now < auction.StartTime
            ? "not_started"
            : ended ? "ended" : "ongoing";

        var validBids = bids
        // Keep only the bids that meet all rules.
        .Where(b =>
        b.AuctionId == auction.Id && //Gives the auction specificity
        b.BuyerId != auction.SellerId && // Seller can't be a bidder
        b.Amount > 0 && // bid must be greater than 0
        b.Time >= auction.StartTime &&
        b.Time < auction.EndTime //bid must be placed before the auction ends
        )
        .OrderByDescending(b => b.Amount)
        .ThenBy(b => b.Time)
        .ThenBy(b => b.Id)
        .ToList();

        var LeadingBid = validBids // Find the winning bid
        .OrderByDescending(b => b.Amount)// Put biggest bid first
        .ThenBy(b => b.Time) // If there are multiple equal highest bids, earliest one wins
        .ThenBy(b => b.Id) // If both time and amount match, then the winner is based on ID.
        .FirstOrDefault(); // Take top bid/null if no bids exist.

        decimal? currentPrice = LeadingBid?.Amount;
        int? winnerId = ended && !auction.IsCancelled ? LeadingBid?.BuyerId : null;
        return new AuctionEvaluation(ended, status, currentPrice, winnerId, validBids);
    }
}
