using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;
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
        var startTime = DateTimeOffset.UtcNow;
        var endTime = DateTimeOffset.UtcNow.AddDays(3);
        var savedCar = await auctionRepo.Create(
            "Volvo 740 GL",
            "Classic Swedish sedan",
            25000m,
            "Manual",
            startTime,
            endTime,
            seller.Id);

        // checks that the id was actually fount in Mysql with the same values
        var fetchedCar = await auctionRepo.GetById(savedCar.Id);
        Assert.NotNull(fetchedCar);
        Assert.Equal("Volvo 740 GL", fetchedCar.Name);
        Assert.Equal("Classic Swedish sedan", fetchedCar.Description);
        Assert.Equal(25000m, fetchedCar.StartPrice);
        Assert.Equal("Manual", fetchedCar.Category);
        Assert.Equal(seller.Id, fetchedCar.SellerId);
    }

    // tests SQL where category returns only cars matching that same category
    [Fact]
    public async Task GetByCategory_ReturnsMatchingCategory()
    {
        await using (var conn = new MySqlConnection(ConnectionStr))
        {
            await conn.OpenAsync();
            await using var clean = new MySqlCommand("DELETE FROM auctions; DELETE FROM users;", conn);
            await clean.ExecuteNonQueryAsync();
        }

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = ConnectionStr
            })
            .Build();

        var userRepo = new UserRepository(config);
        var auctionRepo = new AuctionRepository(config);

        var seller = await userRepo.Create("seller@test.se", "passwordpassword");
        var startTime = DateTimeOffset.UtcNow;
        var endTime = DateTimeOffset.UtcNow.AddDays(3);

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
        await using (var conn = new MySqlConnection(ConnectionStr))
        {
            await conn.OpenAsync();
            await using var clean = new MySqlCommand("DELETE FROM auctions; DELETE FROM users;", conn);
            await clean.ExecuteNonQueryAsync();
        }

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = ConnectionStr
            })
            .Build();

        var userRepo = new UserRepository(config);
        var auctionRepo = new AuctionRepository(config);

        var seller1 = await userRepo.Create("sellerdeller1@test.se", "passwordpassword");
        var seller2 = await userRepo.Create("sellerdeller2@test.se", "passwordpassword");
        var startTime = DateTimeOffset.UtcNow;
        var endTime = DateTimeOffset.UtcNow.AddDays(3);

        // saves one car for seller1 and one car for seller2
        await auctionRepo.Create("Volvo 240", "Seller 1 car", 20000m, "Manual", startTime, endTime, seller1.Id);
        await auctionRepo.Create("BMW E46", "Seller 2 car", 50000m, "Automatic", startTime, endTime, seller2.Id);

        var seller1Cars = await auctionRepo.GetBySellerId(seller1.Id);

        Assert.Single(seller1Cars);
        Assert.Equal("Volvo 240", seller1Cars[0].Name);
        Assert.Equal(seller1.Id, seller1Cars[0].SellerId);
    }
}