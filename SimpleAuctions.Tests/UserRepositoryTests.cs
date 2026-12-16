using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using Xunit;

namespace SimpleAuctions.Tests;

[Collection("Database")]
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
        Assert.Equal(passwordHash, fetched.PasswordHash);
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

    [Fact]
    public async Task Create_DuplicateEmail_ThrowsMySqlException1062()
    {
        // Arrange
        var config = BuildConfig();
        var repo = new UserRepository(config);
        var email = $"dup-{Guid.NewGuid()}@email.se";
        var passwordHash = "hashed-password-value";
        await repo.Create(email, passwordHash);

        // Act
        var exception = await Assert.ThrowsAsync<MySqlException>(() => repo.Create(email, passwordHash));

        // Assert
        Assert.Equal(1062, exception.Number);
    }

    [Fact]
    public async Task RegisterUser_SameEmailTwice_ReturnsCreatedThenConflict()
    {
        // Arrange
        var config = BuildConfig();
        var repo = new UserRepository(config);
        var hasher = new PasswordHasher<User>();
        var email = $"reg-{Guid.NewGuid()}@email.se";
        var password = "TestPassword123!";
        var data = new CreateUserDto(email, password);

        // Act
        var first = await UserEndpoints.RegisterUser(data, repo, hasher);
        var second = await UserEndpoints.RegisterUser(data, repo, hasher);

        // Assert
        var firstStatus = Assert.IsAssignableFrom<IStatusCodeHttpResult>(first);
        var secondStatus = Assert.IsAssignableFrom<IStatusCodeHttpResult>(second);
        Assert.Equal(StatusCodes.Status201Created, firstStatus.StatusCode);
        Assert.Equal(StatusCodes.Status409Conflict, secondStatus.StatusCode);
    }

    [Fact]
    public async Task Create_NewUser_IsNotAdmin()
    {
        // Arrange
        var config = BuildConfig();
        var repo = new UserRepository(config);
        var email = $"nonadmin-{Guid.NewGuid()}@email.com";
        var passwordHash = "hashed-password-value";

        // Act
        var created = await repo.Create(email, passwordHash);
        var fetched = await repo.GetByEmail(email);

        // Assert
        Assert.NotNull(created);
        Assert.False(created.IsAdmin);
        Assert.NotNull(fetched);
        Assert.False(fetched.IsAdmin);
    }

    [Fact]
    public async Task GetByEmailAndGetById_AdminUser_ReturnsIsAdminTrue()
    {
        // Arrange
        var config = BuildConfig();
        var connStr = config.GetConnectionString("AuctionDatabase")!;
        var repo = new UserRepository(config);
        var email = $"admin-{Guid.NewGuid()}@email.se";
        var passwordHash = "hashed-password-value";
        var created = await repo.Create(email, passwordHash);
        await using var connection = new MySqlConnection(connStr);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "UPDATE users SET is_admin = TRUE WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", created.Id);
        await command.ExecuteNonQueryAsync();

        // Act
        var byEmail = await repo.GetByEmail(email);
        var byId = await repo.GetById(created.Id);

        // Assert
        Assert.NotNull(byEmail);
        Assert.NotNull(byId);
        Assert.True(byEmail.IsAdmin);
        Assert.True(byId.IsAdmin);
    }
}