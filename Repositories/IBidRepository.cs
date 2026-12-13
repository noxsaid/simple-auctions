using SimpleAuctions.Models;
namespace SimpleAuctions.Repositories;

// Interface lets BidEndpoints ask for IBidRepository instead of the real MySQL BidRepository,
// so we can plug in a fake NSubstitute repository during unit tests.
public interface IBidRepository
{
    // Gets all bids placed on a specific auction, ordered from highest to lowest.
    Task<List<Bid>> GetByAuction(int auctionId);
    // Checks all bidding rules and saves a valid bid returning (Bid, Error, Found).
    Task<(Bid? Bid, string? Error, bool Found)> Create(int auctionId, decimal amount, int buyerId);

}