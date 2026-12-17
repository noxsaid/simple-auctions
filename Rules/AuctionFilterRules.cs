using SimpleAuctions.Models;

namespace SimpleAuctions.Rules;

public record FilteredAuction(
int Id,
string Name,
string Description,
decimal StartPrice,
string Category,
DateTimeOffset StartTime,
DateTimeOffset EndTime,
int SellerId,
bool IsCancelled,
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
            if (normalizedStatus is not ("not_started" or "ongoing" or "ended"))
            {
                return new AuctionFilterResult("Invalid status parameter. Allowed values: not_started, ongoing, ended", null);
            }
        }

        string? normalizedCategory = null;
        if (!string.IsNullOrWhiteSpace(category))
        {
            string trimmed = category.Trim();
            if (trimmed.Equals("Automatic", StringComparison.OrdinalIgnoreCase))
            {
                normalizedCategory = "Automatic";
            }
            else if (trimmed.Equals("Manual", StringComparison.OrdinalIgnoreCase))
            {
                normalizedCategory = "Manual";
            }
            else
            {
                return new AuctionFilterResult("Category needs to be Automatic or Manual", null);
            }
        }

        //Project auctions with calculated status, apply category/status filters
        var filtered = auctions
        .Select(a =>
        {
            bool ended = a.EndTime <= now;
            string auctionStatus = now < a.StartTime
                ? "not_started"
                : ended ? "ended" : "ongoing";
            return new FilteredAuction(
                a.Id,
                a.Name,
                a.Description,
                a.StartPrice,
                a.Category,
                a.StartTime,
                a.EndTime,
                a.SellerId,
                a.IsCancelled,
                ended,
                auctionStatus);
        })
        .Where(a => normalizedCategory is null ||
        string.Equals(a.Category, normalizedCategory, StringComparison.OrdinalIgnoreCase))
        .Where(a => normalizedStatus is null || a.Status == normalizedStatus)
        .OrderBy(a => a.Id)
        .ToList();

        return new AuctionFilterResult(null, filtered);
    }
}
