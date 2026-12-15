using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;
using SimpleAuctions.Models;
using Xunit;
namespace SimpleAuctions.Tests;

public class AuctionRepositoryTests
{
    // testing with empty test database in datagrip
    private const string ConnectionStr = "Server=localhost;Port=3306;Database=simple_auctions_test;User ID=auctionuser;Password=12334;";

    [Fact]
    public async Task Create_SavesCarAuctionInDatabase()
    {   // delets any row from previous test if there are any
        await using (var conn = new MySqlConnection(ConnectionStr))
        {
            await conn.OpenAsync();
            await using var clean = new MySqlCommand("DELETE FROM auctions; DELETE FROM users;", conn);
            await clean.ExecuteNonQueryAsync();
        }

        // builds configuration in memmory som to give repository the right connection string
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = ConnectionStr
            })
            .Build();

        //instantiating real repository classes
        var userRepo = new UserRepository(config);
        var auctionRepo = new AuctionRepository(config);

        // creates test seller to create an auction
        var seller = await userRepo.Create("seller@test.se", "passwordpassword");
        // saves car into sql test database 
        var savedCar = await auctionRepo.Create("Volvo 740 GL", DateTimeOffset.UtcNow.AddDays(3), seller.Id);

        // checks that the id was actually fount in Mysql with the same values
        var fetchedCar = await auctionRepo.GetById(savedCar.Id);
        Assert.NotNull(fetchedCar);
        Assert.Equal("Volvo 740 GL", fetchedCar.Name);
        Assert.Equal(seller.Id, fetchedCar.SellerId);
    }

    [Fact]
public async Task GetAuctionsBidOnByUser_ReturnsOnlyAuctionsBidOnIncludingEnded()
{
    var config = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:AuctionDatabase"] = ConnectionStr
        })
        .Build();

    var userRepo = new UserRepository(config);
    var auctionRepo = new AuctionRepository(config);
    var bidRepo = new BidRepository(config);

    var unique = Guid.NewGuid().ToString("N");
    var bidder = await userRepo.Create($"{unique}@test.se", "test-hash");
    var seller = await userRepo.Create($"{Guid.NewGuid():N}@test.se", "test-hash");

    Auction? endedAuction = null;
    Auction? unbidAuction = null;

    try
    {
        endedAuction = await auctionRepo.Create(
            $"Ended {unique}", DateTimeOffset.UtcNow.AddDays(-1), seller.Id);
        unbidAuction = await auctionRepo.Create(
            $"No bid {unique}", DateTimeOffset.UtcNow.AddDays(1), seller.Id);

        var bid = await bidRepo.Create(endedAuction.Id, 10.00m, bidder.Id);
        Assert.Null(bid.Error);
        Assert.NotNull(bid.Bid);

        var results = await auctionRepo.GetAuctionsBidOnByUser(bidder.Id);

        Assert.Contains(results, auction => auction.Id == endedAuction.Id);
        Assert.DoesNotContain(results, auction => auction.Id == unbidAuction.Id);
        Assert.Single(results, auction => auction.Id == endedAuction.Id);
    }
    finally
    {
        await using var connection = new MySqlConnection(ConnectionStr);
        await connection.OpenAsync();

        if (endedAuction is not null && unbidAuction is not null)
        {
            await using var deleteBids = new MySqlCommand(
                "DELETE FROM bids WHERE auction_id IN (@ended, @unbid);", connection);
            deleteBids.Parameters.AddWithValue("@ended", endedAuction.Id);
            deleteBids.Parameters.AddWithValue("@unbid", unbidAuction.Id);
            await deleteBids.ExecuteNonQueryAsync();

            await using var deleteAuctions = new MySqlCommand(
                "DELETE FROM auctions WHERE id IN (@ended, @unbid);", connection);
            deleteAuctions.Parameters.AddWithValue("@ended", endedAuction.Id);
            deleteAuctions.Parameters.AddWithValue("@unbid", unbidAuction.Id);
            await deleteAuctions.ExecuteNonQueryAsync();
        }

        await using var deleteUsers = new MySqlCommand(
            "DELETE FROM users WHERE id IN (@bidder, @seller);", connection);
        deleteUsers.Parameters.AddWithValue("@bidder", bidder.Id);
        deleteUsers.Parameters.AddWithValue("@seller", seller.Id);
        await deleteUsers.ExecuteNonQueryAsync();
    }
}
}