using SimpleAuctions.Models;
namespace SimpleAuctions.Repositories;

// lets us use a fake database in unit tests instead of the real Mysql one
public interface IAuctionRepository
{
    // a list of all auctions
    Task<List<Auction>> GetAll();

    Task<List<Auction>> GetAuctionsBidOnByUser(int userId);

    // finds one auction by its id
    Task<Auction?> GetById(int id);

    // marks an auction as cancelled without deleting its bids
    Task<bool> Cancel(int auctionId);

    // saves a new auction and returns it with its new id
    Task<Auction> Create(
        string name,
        string description,
        decimal startPrice,
        string category,
        DateTimeOffset startTime,
        DateTimeOffset endTime,
        int sellerId);

    // filters the auctions by car category, manual or automatic
    Task<List<Auction>> GetByCategory(string category);

    // finds auctions created by one seller
    Task<List<Auction>> GetBySellerId(int sellerId);
}