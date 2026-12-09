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
        throw new NotImplementedException();
    }
}