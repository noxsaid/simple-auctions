using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

public record FilteredAuction(
int Id,
string Name,
DateTimeOffset EndTime,
int SellerId,
string Category,
bool Ended,
string Status);

public record AuctionFilterResult(string? Error, List<FilteredAuction>? Auctions);

public static class AuctionFilterRules
{
    public static AuctionFilterResult Filter(
IEnumerable<Auction> auctions,
string? category,
string? status,
DateTimeOffset now)
    {
        // Validate status if provided. only ongoing and ended are allowed.
        string? normalizedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            normalizedStatus = status.Trim().ToLowerInvariant();
            if (normalizedStatus is not ("ongoing" or "ended"))
            {
                return new AuctionFilterResult("Invalid status parameter. Allowed values: ongoing, ended", null);
            }
        }

        string? trimmedCategory = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
    }
}