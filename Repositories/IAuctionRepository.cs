using SimpleAuctions.Models;
namespace SimpleAuctions.Repositories;

// lets us use a fake database in unit tests instead of the real Mysql one
public interface IAuctionRepository
{
    // a list of all auctions
    Task<List<Auction>> GetAll();
    Task<List<Auction>> GetAuctionsBidOnByUser(int userId);
    Task<Auction?> GetById(int id);
    //saves a new auction and returns it with its new id
    Task<Auction> Create(string name, DateTimeOffset endTime, int sellerId);
}