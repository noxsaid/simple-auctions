using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class AuctionIntegrationTests
{
    private readonly IConfiguration testConfig;
private readonly string testConnectionString;

public AuctionIntegrationTests()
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
    
    // Build IConfiguration instance that repositories can use in tests
    testConfig = new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ConnectionStrings:AuctionDatabase"] = testConnectionString
    })
    .Build();
}
}