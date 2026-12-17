using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

[Collection("Database")]
[Trait("Category", "Integration")]
public class AuctionIntegrationRepositoryTests
{
    private readonly IConfiguration testConfig;
    private readonly string testConnectionString;

    public AuctionIntegrationRepositoryTests()
    {
        var ciConnection = Environment.GetEnvironmentVariable("TEST_DB_CONNECTION");
        if (!string.IsNullOrWhiteSpace(ciConnection))
        {
            testConnectionString = ciConnection;
        }
        else
        {
            // Read connection string from User Secrets - no password committed to git
            var baseConfig = new ConfigurationBuilder()
            .AddUserSecrets(typeof(AuctionRepository).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

            var baseConnection = baseConfig.GetConnectionString("AuctionDatabase")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase in User Secrets.");

            // Always override database name to use separate test database.
            var builder = new MySqlConnectionStringBuilder(baseConnection)
            {
                Database = "simple_auctions_test"
            };

            //make sure tests never run against main database
            if (!builder.Database.EndsWith("_test", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Integration tests must run against a _test database.");

            testConnectionString = builder.ConnectionString;
        }

        // Build IConfiguration instance that repositories can use in tests
        testConfig = new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:AuctionDatabase"] = testConnectionString
        })
        .Build();
    }

    private async Task ResetDatabaseAsync()
    {
        await using var connection = new MySqlConnection(testConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("""
        DELETE FROM bids;
        DELETE FROM auctions;
        DELETE FROM users;
        """, connection);
        await command.ExecuteNonQueryAsync();
    }

    // Integration test 1: Ongoing auction loaded from database shows bids and price, but no winner.
    [Fact]
    public async Task OngoingAuction_LoadedFromDatabase_ShowsBidHistoryAndPriceWithoutWinner()
    {
        await ResetDatabaseAsync();

        var users = new UserRepository(testConfig);
        var auctions = new AuctionRepository(testConfig);
        var bids = new BidRepository(testConfig);

        // Create seller and buyers in test database
        var seller = await users.Create("seller@test.se", "hash1");
        var buyer1 = await users.Create("buyer1@test.se", "hash2");
        var buyer2 = await users.Create("buyer2@test.se", "hash3");

        // Create an auction ending in an hour from now and place two bids.
        var createdAuction = await auctions.Create("Volvo XC60", "Test description", 10000m, "Automatic", DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(1), seller.Id);
        var firstBid = await bids.Create(createdAuction.Id, 50000m, buyer1.Id);
        var secondBid = await bids.Create(createdAuction.Id, 62000m, buyer2.Id);
        Assert.Null(firstBid.Error);
        Assert.Null(secondBid.Error);

        // Read auctions and bids and evaluate them.
        var loadedAuction = await auctions.GetById(createdAuction.Id);
        Assert.NotNull(loadedAuction);
        var loadedBids = await bids.GetByAuction(createdAuction.Id);
        var result = AuctionResultRules.Evaluate(loadedAuction, loadedBids, DateTimeOffset.UtcNow);

        Assert.False(result.Ended);
        Assert.Equal("ongoing", result.Status);
        Assert.Equal(62000m, result.CurrentPrice);
        Assert.Null(result.WinnerId);
        Assert.Equal(2, result.Bids.Count);
    }
    //Integration test 2: Ended auction loaded from database pick highest bid as winner
    [Fact]
    public async Task EndedAuction_LoadedFromDatabase_PickHighestBidAsWinner()
    {
        await ResetDatabaseAsync();

        var users = new UserRepository(testConfig);
        var auctions = new AuctionRepository(testConfig);
        var bids = new BidRepository(testConfig);

        var seller = await users.Create("seller@test.se", "hash1");
        var buyer1 = await users.Create("buyer1@test.se", "hash2");
        var buyer2 = await users.Create("buyer2@test.se", "hash3");

        var createdAuction = await auctions.Create("BMW X5", "Test description", 10000m, "Automatic", DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(1), seller.Id);
        var firstBid = await bids.Create(createdAuction.Id, 70000m, buyer2.Id);
        var secondBid = await bids.Create(createdAuction.Id, 85000m, buyer1.Id);
        Assert.Null(firstBid.Error);
        Assert.Null(secondBid.Error);

        // Read auctions and bids and evaluate them one minute after EndTime
        var loadedAuction = await auctions.GetById(createdAuction.Id);
        Assert.NotNull(loadedAuction);
        var loadedBids = await bids.GetByAuction(createdAuction.Id);
        var result = AuctionResultRules.Evaluate(loadedAuction, loadedBids, loadedAuction.EndTime.AddMinutes(1));

        //Verify ended status, highest bid as price and buyer 1 as winner.
        Assert.True(result.Ended);
        Assert.Equal("ended", result.Status);
        Assert.Equal(85000m, result.CurrentPrice);
        Assert.Equal(buyer1.Id, result.WinnerId);
        Assert.Equal(2, result.Bids.Count);
    }
    //Integration test 3: Ended auction with no bids in database = no price and no winner
    [Fact]

    public async Task EndedAuction_WithNoBidsInDatabase_HasNoPriceAndNoWinner()
    {
        await ResetDatabaseAsync();

        var users = new UserRepository(testConfig);
        var auctions = new AuctionRepository(testConfig);
        var bids = new BidRepository(testConfig);

        // creates seller and auction without placing any bets.
        var seller = await users.Create("seller@test.se", "hash1");
        var createdAuction = await auctions.Create("Audi A4", "Test description", 10000m, "Manual", DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(1), seller.Id);

        // Loads auction and empty bid list from Mysql and evaluates 1 minute after EndTime
        var loadedAuction = await auctions.GetById(createdAuction.Id);
        Assert.NotNull(loadedAuction);
        var loadedBids = await bids.GetByAuction(createdAuction.Id);
        var result = AuctionResultRules.Evaluate(loadedAuction, loadedBids, loadedAuction.EndTime.AddMinutes(1));

        // Verify that the auction ended, no price, no winner, empty bid history.
        Assert.True(result.Ended);
        Assert.Equal("ended", result.Status);
        Assert.Null(result.CurrentPrice);
        Assert.Null(result.WinnerId);
        Assert.Empty(result.Bids);
    }
}
