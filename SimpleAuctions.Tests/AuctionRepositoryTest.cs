using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;
using SimpleAuctions.Models;
using Xunit;

namespace SimpleAuctions.Tests;

// Same collection as UserRepositoryTests, so the two classes never run at the same time
// (these tests empty the tables).
[Collection("Database")]
public class AuctionRepositoryTests
{
    // Same variable as CI sets. Never point it at a database with real data.
    private static string ConnectionStr =>
        Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
        ?? throw new InvalidOperationException("Set TEST_DB_CONNECTION to a TEST database connection string.");

    // builds configuration in memory to give the repositories the right connection string
    private static IConfiguration BuildConfig() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = ConnectionStr
            })
            .Build();

    // deletes rows from earlier tests. bids first, because bids point at auctions and users
    private static async Task CleanDatabase()
    {
        await using var conn = new MySqlConnection(ConnectionStr);
        await conn.OpenAsync();
        await using var clean = new MySqlCommand(
            "DELETE FROM bids; DELETE FROM auctions; DELETE FROM users;", conn);
        await clean.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task Create_SavesCarAuctionInDatabase()
    {
        await CleanDatabase();
        var config = BuildConfig();
        var userRepo = new UserRepository(config);
        var auctionRepo = new AuctionRepository(config);

        // creates test seller to create an auction
        var seller = await userRepo.Create("seller@test.se", "passwordpassword");
        // saves car into sql test database
        var savedCar = await auctionRepo.Create("Volvo 740 GL", "Classic sedan", 30000m, "Manual",
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(3), seller.Id);

        // checks that the id was actually found in MySQL with the same values
        var fetchedCar = await auctionRepo.GetById(savedCar.Id);
        Assert.NotNull(fetchedCar);
        Assert.Equal("Volvo 740 GL", fetchedCar.Name);
        Assert.Equal(seller.Id, fetchedCar.SellerId);
    }

<<<<<<< HEAD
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
=======
    // tests SQL where category returns only cars matching that same category
    [Fact]
    public async Task GetByCategory_ReturnsMatchingCategory()
    {
        await CleanDatabase();
        var config = BuildConfig();
        var userRepo = new UserRepository(config);
        var auctionRepo = new AuctionRepository(config);

        var seller = await userRepo.Create("seller@test.se", "passwordpassword");
        var startTime = DateTimeOffset.UtcNow;
        var endTime = startTime.AddDays(3);

        // saves one manual car and one automatic car into sql test database
        await auctionRepo.Create("Volvo 740", "Manual sedan", 25000m, "Manual", startTime, endTime, seller.Id);
        await auctionRepo.Create("Saab 9-5", "Automatic wagon", 45000m, "Automatic", startTime, endTime, seller.Id);

        var automaticCars = await auctionRepo.GetByCategory("Automatic");

        Assert.Single(automaticCars);
        Assert.Equal("Saab 9-5", automaticCars[0].Name);
        Assert.Equal("Automatic", automaticCars[0].Category);
    }

    // tests SQL where seller_id returns only that users auctions
    [Fact]
    public async Task GetBySellerId_ReturnsOnlySellersAuctions()
    {
        await CleanDatabase();
        var config = BuildConfig();
        var userRepo = new UserRepository(config);
        var auctionRepo = new AuctionRepository(config);

        var seller1 = await userRepo.Create("sellerdeller1@test.se", "passwordpassword");
        var seller2 = await userRepo.Create("sellerdeller2@test.se", "passwordpassword");
        var startTime = DateTimeOffset.UtcNow;
        var endTime = startTime.AddDays(3);

        // saves one car for seller1 and one car for seller2
        await auctionRepo.Create("Volvo 240", "Seller 1 car", 20000m, "Manual", startTime, endTime, seller1.Id);
        await auctionRepo.Create("BMW E46", "Seller 2 car", 50000m, "Automatic", startTime, endTime, seller2.Id);

        var seller1Cars = await auctionRepo.GetBySellerId(seller1.Id);

        Assert.Single(seller1Cars);
        Assert.Equal("Volvo 240", seller1Cars[0].Name);
        Assert.Equal(seller1.Id, seller1Cars[0].SellerId);
    }

}
>>>>>>> 0b525e849c96ff2fdeb9ca2a7c7b557d867207e5
