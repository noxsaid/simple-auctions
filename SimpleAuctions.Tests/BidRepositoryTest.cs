using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;
using Xunit;

namespace SimpleAuctions.Tests;

[Collection("Database")]
public class BidRepositoryTests
{
    // CI sets this from GitHub secrets. Locally, everyone sets it to their own TEST database.
    private static string ConnectionStr =>
        Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
        ?? throw new InvalidOperationException("Set TEST_DB_CONNECTION to a TEST database connection string.");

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

        // Create an auction that is already started and ends 2 days in the future.
        var startTime = DateTimeOffset.UtcNow.AddHours(-1);
        var endTime = DateTimeOffset.UtcNow.AddDays(2);
        var auction = await auctionRepo.Create(
            "Volvo V60",
            "Classic Swedish sedan",
            100m,
            "Manual",
            startTime,
            endTime,
            seller.Id);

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

    // Rejects bid lower or equal then current highest bid.
    [Fact]
    public async Task Create_BidLowerOrEqualToHighest_ReturnsErrorAndDoesNotSave()
    {
        // Arrange
        var (userRepo, auctionRepo, bidRepo)= await SetupCleanDatabaseAsync();

        var seller = await userRepo.Create("seller@test.se", "hashedpassword");
        var buyer1 = await userRepo.Create("buyer1@test.se", "hashedpassword");
        var buyer2 = await userRepo.Create("buyer2@test.se", "hashedpassword");

        var startTime = DateTimeOffset.UtcNow.AddHours(-1);
        var endTime = DateTimeOffset.UtcNow.AddDays(2);
        var auction = await auctionRepo.Create(
            "Audi A5",
            "Sport coupe",
            100m,
            "Automatic",
            startTime,
            endTime,
            seller.Id);

        await bidRepo.Create(auction.Id, 500m, buyer1.Id);

        // Act
        var lowResult= await bidRepo.Create(auction.Id,400m,buyer2.Id);
        var equalResult= await bidRepo.Create(auction.Id,500m,buyer2.Id);

        // Assert
        Assert.True(lowResult.Found);
        Assert.NotNull(lowResult.Error);
        Assert.Null(lowResult.Bid);

        Assert.True(equalResult.Found);
        Assert.NotNull(equalResult.Error);
        Assert.Null(equalResult.Bid);

        // Query MySQL to prove only buyer1 original 500 bid is in the table.
        var saveResult= await bidRepo.GetByAuction(auction.Id);
        Assert.Single(saveResult);
        Assert.Equal(buyer1.Id, saveResult[0].BuyerId);
    }

    // Rejects bid after endtime.
    [Fact]
    public async Task Create_BidAfterEndTime_ReturnsErrorAndDoesNotSave()
    {
        // Arrange
        var (userRepo, auctionRepo, bidRepo)= await SetupCleanDatabaseAsync();

        var seller = await userRepo.Create("seller@test.se", "hashedpassword");
        var buyer = await userRepo.Create("buyer@test.se", "hashedpassword");

        var startTime = DateTimeOffset.UtcNow.AddDays(-2);
        var endTime = DateTimeOffset.UtcNow.AddHours(-1);
        var expiredAuction = await auctionRepo.Create(
            "Expired Car",
            "Ended auction",
            100m,
            "Manual",
            startTime,
            endTime,
            seller.Id);

        // Act
        var result= await bidRepo.Create(expiredAuction.Id,1000m,buyer.Id);

        // Assert
        Assert.True(result.Found);
        Assert.NotNull(result.Error);
        Assert.Null(result.Bid);

         var savedBid= await bidRepo.GetByAuction(expiredAuction.Id);
         Assert.Empty(savedBid);

    }

    // Bidding on an auction ID that does not exist.
    [Fact]
    public async Task Create_NonExistentAuction_ReturnsNotFound()
    {
        // Arrange
        // "_" ignores userRepo and auctionRepo.
        var (_,_,bidRepo)= await SetupCleanDatabaseAsync();

        // Act
        // Try to bid on auction ID 9999 which doesn't exist.
        var fakeAuction= await bidRepo.Create(9999,1000m,buyerId:1);

        // Assert
        Assert.False(fakeAuction.Found);
        Assert.NotNull(fakeAuction.Error);
        Assert.Null(fakeAuction.Bid);
    }

    // Rejects bid that are placed before the auctions start time
    [Fact]
    public async Task Create_BidBeforeStartTime_ReturnsErrorAndDoesNotSave()
    {
        var (userRepo, auctionRepo, bidRepo) = await SetupCleanDatabaseAsync();

        var seller = await userRepo.Create("testseller@test.se", "hashedpassword");
        var buyer = await userRepo.Create("testbuyer@test.se", "hashedpassword");

        var startTime = DateTimeOffset.UtcNow.AddHours(1);
        var endTime = DateTimeOffset.UtcNow.AddDays(2);
        var futureAuction = await auctionRepo.Create(
            "Future Car",
            "Not started yet",
            100m,
            "Manual",
            startTime,
            endTime,
            seller.Id);
        // buyer places valid bid on auction that hasnt started
        var result = await bidRepo.Create(futureAuction.Id, 200m, buyer.Id);

        Assert.True(result.Found);
        Assert.NotNull(result.Error);
        Assert.Null(result.Bid);
        Assert.Empty(await bidRepo.GetByAuction(futureAuction.Id));
    }

    // test verifying bidrepository rejects first bid below start price
    [Fact]
    public async Task Create_FirstBidBelowStartPrice_ReturnsErrorAndDoesNotSave()
    {
        var (userRepo, auctionRepo, bidRepo) = await SetupCleanDatabaseAsync();

        var seller = await userRepo.Create("testseller@test.se", "hashedpassword");
        var buyer = await userRepo.Create("testbuyer@test.se", "hashedpassword");

        var startTime = DateTimeOffset.UtcNow.AddHours(-1);
        var endTime = DateTimeOffset.UtcNow.AddDays(2);
        var auction = await auctionRepo.Create(
            "Expensive Car",
            "High start price",
            50000m,
            "Automatic",
            startTime,
            endTime,
            seller.Id);
        // buyer places the first bid of 49999 which is lower than start price
        var result = await bidRepo.Create(auction.Id, 49999m, buyer.Id);

        Assert.True(result.Found);
        Assert.NotNull(result.Error);
        Assert.Null(result.Bid);
        Assert.Empty(await bidRepo.GetByAuction(auction.Id));
    }

        [Fact]
public async Task Create_BidOnCancelledAuction_ReturnsErrorAndDoesNotSave()
{
    var (userRepo, auctionRepo, bidRepo) = await SetupCleanDatabaseAsync();

    var seller = await userRepo.Create("seller@test.se", "hashedpassword");
    var buyer = await userRepo.Create("buyer@test.se", "hashedpassword");

    var auction = await auctionRepo.Create(
        "Cancelled test car",
        "Auction used to verify cancelled bidding",
        100m,
        "Manual",
        DateTimeOffset.UtcNow.AddHours(-1),
        DateTimeOffset.UtcNow.AddDays(1),
        seller.Id);

    // Cancel the auction, then confirm the repository changed it.
    bool cancelled = await auctionRepo.Cancel(auction.Id);
    Assert.True(cancelled);

    // Try to place a bid on the cancelled auction.
    var result = await bidRepo.Create(auction.Id, 200m, buyer.Id);

    Assert.True(result.Found);
    Assert.NotNull(result.Error);
    Assert.Null(result.Bid);
    Assert.Empty(await bidRepo.GetByAuction(auction.Id));
    }
}