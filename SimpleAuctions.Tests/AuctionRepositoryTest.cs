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
}