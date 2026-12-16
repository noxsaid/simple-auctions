using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;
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

    // tests that only auctions the user has bid on come back, also when the auction has ended
    [Fact]
    public async Task GetAuctionsBidOnByUser_ReturnsOnlyAuctionsBidOnIncludingEnded()
    {
        await CleanDatabase();
        var config = BuildConfig();
        var userRepo = new UserRepository(config);
        var auctionRepo = new AuctionRepository(config);

        var bidder = await userRepo.Create("bidder@test.se", "passwordpassword");
        var seller = await userRepo.Create("seller@test.se", "passwordpassword");
        var now = DateTimeOffset.UtcNow;

        var endedAuction = await auctionRepo.Create("Ended car", "Already ended", 10000m, "Manual",
            now.AddDays(-3), now.AddDays(-1), seller.Id);
        var unbidAuction = await auctionRepo.Create("No bid car", "Nobody bid", 10000m, "Manual",
            now, now.AddDays(1), seller.Id);

        // BidRules blocks bids on ended auctions, so the old bid is saved directly with SQL
        await using (var conn = new MySqlConnection(ConnectionStr))
        {
            await conn.OpenAsync();
            await using var insertBid = new MySqlCommand(
                "INSERT INTO bids (amount, time, buyer_id, auction_id) VALUES (@amount, @time, @buyer, @auction);", conn);
            insertBid.Parameters.AddWithValue("@amount", 11000m);
            insertBid.Parameters.AddWithValue("@time", now.AddDays(-2).UtcDateTime);
            insertBid.Parameters.AddWithValue("@buyer", bidder.Id);
            insertBid.Parameters.AddWithValue("@auction", endedAuction.Id);
            await insertBid.ExecuteNonQueryAsync();
        }

        var results = await auctionRepo.GetAuctionsBidOnByUser(bidder.Id);

        Assert.Single(results);
        Assert.Equal(endedAuction.Id, results[0].Id);
        Assert.DoesNotContain(results, auction => auction.Id == unbidAuction.Id);
    }
}