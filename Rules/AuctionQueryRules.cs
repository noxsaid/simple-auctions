using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

// Summary returned for each active auction in the listing.
public record ActiveAuctionSummary(
int Id,
string Name,
DateTimeOffset EndTime,
int SellerId,
bool Ended,
string Status,
decimal? CurrentPrice,
int BidCount
);

// Result wrapper containing either the sorted auctions or validation error
public record AuctionQueryResult(
    List<ActiveAuctionSummary>? Auctions,
    string? Error
);

public static class AuctionQueryRules
{
    public static AuctionQueryResult GetActiveAuctions(
        IEnumerable<Auction> auctions,
        IEnumerable<Bid> bids,
        string? sort,
        DateTimeOffset now)
    {

        // Default to endingSoon if no sort parameter is provided.
        var normalizedSort = string.IsNullOrWhiteSpace(sort) ? "endingSoon" : sort.Trim();

        if (!IsValidSort(normalizedSort))
        {
            return new AuctionQueryResult(
                null,
                "Invalid sort parameter. Allowed values: EndingSoon, priceAsc, priceDesc, newest"
            );
        }
        return new AuctionQueryResult([], null);
    }

    private static bool IsValidSort(string sort) =>
    sort.Equals("endingSoon", StringComparison.OrdinalIgnoreCase) ||
    sort.Equals("priceAsc", StringComparison.OrdinalIgnoreCase) ||
    sort.Equals("priceDesc", StringComparison.OrdinalIgnoreCase) ||
    sort.Equals("newest", StringComparison.OrdinalIgnoreCase);
}