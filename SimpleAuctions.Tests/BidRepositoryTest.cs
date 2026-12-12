using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;
using Xunit;

namespace SimpleAuctions.Tests;

public class BidRepositoryTest
{
    // Testing the rules with an empty/test database in datagrip.
    private const string ConnectionStr = 
    "Server=localhost;Port=3306;Database=simple_auctions_test;User ID=auctionuser;Password=testing8934;";

    // Method that cleans the database before every test and returns all 3 repositories that are ready to use.
    private static async Task<(UserRepository userRepo, AuctionRepository auctionRepo, BidRepository bidRepo)> SetupCleanDatabaseAsync()
    {
        await using (var conn=new MySqlConnection(ConnectionStr))
        {
            await conn.OpenAsync();
            // Deletes bids first because bids (foreign key) refrences both auction and user.
            await using var clean = new MySqlCommand("DELETE FROM bids; DELETE FROM auctions; DELETE FROM users;", conn);
            await clean.ExecuteNonQueryAsync();
        }

        // Because Program.cs doesn't run during tests we build an IConfiguration object.
        // with the exact key ("ConnectionStrings:AuctionDatabase") that our repositories look for.
        var config= new ConfigurationBuilder()
        .AddInMemoryCollection (new Dictionary<string,string?>
        {
            ["ConnectionStrings:AuctionDatabase"] = ConnectionStr
        }).Build();

        // Create all 3 repositories and return them together.
        return
        ( new UserRepository(config),
        new AuctionRepository(config),
        new BidRepository(config) );
    }

    // Placing an active bid on an auction.
    [Fact]
    public async Task Create_ValidBidOnActiveAuction_SavesBidInDatabase()
    {
        // Arrange
        var (userRepo, auctionRepo, bidRepo)= await SetupCleanDatabaseAsync();
    
        // Create a seller and a buyer before auction/bids.
        var seller= await userRepo.Create("seller@test.se","hashedpassword");
        var buyer= await userRepo.Create("buyer@test.se","hashedpassword");

        // Create an auction that ends 2 days in the future
        var auction= await auctionRepo.Create("Volvo v60",DateTimeOffset.UtcNow.AddDays(2), seller.Id);

        // Act
        // Create a bid, buyer places the first bid of 500.
        var result= await bidRepo.Create(auction.Id, 500m, buyer.Id);

        // Assert
        // BidRepository.Create returns a 3-slot tuple (Bid, Error, Found).
        // Here we verify it took the SUCCESS path: return (bid, null, true)
        // Slot 3 (Found): True if MySQL found the auction ID.
        Assert.True(result.Found);           
        // Slot 2 (Error): Null if all 5 rules in BidRules passed 
        Assert.Null(result.Error);
        // Slot 1 (Bid): NotNull if a real Bid object was created
        Assert.NotNull(result.Bid);            

        // Checks if the bid and buyer id matches the one in mysql.
        Assert.Equal(500m, result.Bid.Amount);
        Assert.Equal(buyer.Id, result.Bid.BuyerId);

        // Query MySQL directly to prove the row is actually saved in the (bids) table.
        var savedBid= await bidRepo.GetByAuction(auction.Id);
        // Passes only if 1 row is saved in auction.
        Assert.Single(savedBid);


    }
}