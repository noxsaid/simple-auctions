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

    // Method that cleans the database before every test.
    private static async Task<IConfiguration> SetupCleanDatabaseAsync()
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
        return new ConfigurationBuilder()
        .AddInMemoryCollection (new Dictionary<string,string?>
        {
            ["ConnectionStrings:AuctionDatabase"] = ConnectionStr
        }).Build();


    }

}