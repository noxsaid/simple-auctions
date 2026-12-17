using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

// Summary returned for each active auction in the listing.
public record ActiveAuctionSummary(
int Id,
string Name,
decimal StartPrice,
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

        // Group bids per auction to get highest bid and bid count.
        var bidsByAuction = bids.GroupBy(b => b.AuctionId)
        .ToDictionary(g => g.Key, g => g.ToList());

        //Filter out ended auctions and build summaries.
        var activeAuctions = auctions
        .Where(a => !a.IsCancelled && a.StartTime <= now && a.EndTime > now)
        .Select(a =>
        {
            bidsByAuction.TryGetValue(a.Id, out var auctionBids);
            decimal? currentPrice = auctionBids is { Count: > 0 }
            ? auctionBids.Max(b => b.Amount)
            : null;

            return new ActiveAuctionSummary(
a.Id,
a.Name,
a.StartPrice,
a.EndTime,
a.SellerId,
false,
"ongoing",
currentPrice,
auctionBids?.Count ?? 0
            );
        });


        //Apply the requested sort order.
        var sorted = normalizedSort.ToLowerInvariant() switch
        {
            "priceasc" => activeAuctions
            .OrderBy(a => a.CurrentPrice ?? a.StartPrice)
            .ThenBy(a => a.EndTime),

            "pricedesc" => activeAuctions
            .OrderByDescending(a => a.CurrentPrice ?? a.StartPrice)
            .ThenBy(a => a.EndTime),

            "newest" => activeAuctions
            .OrderByDescending(a => a.Id),
            _ => activeAuctions
            .OrderBy(a => a.EndTime)
            .ThenBy(a => a.Id)
        };

        return new AuctionQueryResult(sorted.ToList(), null);
    }


    private static bool IsValidSort(string sort) =>
    sort.Equals("endingSoon", StringComparison.OrdinalIgnoreCase) ||
    sort.Equals("priceAsc", StringComparison.OrdinalIgnoreCase) ||
    sort.Equals("priceDesc", StringComparison.OrdinalIgnoreCase) ||
    sort.Equals("newest", StringComparison.OrdinalIgnoreCase); 
}
