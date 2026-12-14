using Microsoft.Extensions.Configuration;
using SimpleAuctions.Repositories;
using Xunit;

namespace SimpleAuctions.Tests;

public class UserRepositoryTests
{
    private static IConfiguration BuildConfig()
    {
        var connStr = Environment.GetEnvironmentVariable("TEST_DB_CONNECTION");
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = connStr
            })
            .Build();
    }

    [Fact]
    public async Task Create_ThenGetByEmail_ReturnsSameUser()
    {
        // Arrange
        var config = BuildConfig();
        var repo = new UserRepository(config);
        var email = $"user-{Guid.NewGuid()}@email.se";
        var passwordHash = "hashed-password-value";

        // Act
        var created = await repo.Create(email, passwordHash);
        var fetched = await repo.GetByEmail(email);

        // Assert
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);
        Assert.Equal(email, fetched.Email);
    }

    [Fact]
    public async Task GetByEmail_UnknownEmail_ReturnsNull()
    {
        // Arrange 
        var config = BuildConfig();
        var repo = new UserRepository(config);
        var email = $"unknown-{Guid.NewGuid()}@email.se";

        // Act
        var fetched = await repo.GetByEmail(email);

        // Assert
        Assert.Null(fetched);
    }
}