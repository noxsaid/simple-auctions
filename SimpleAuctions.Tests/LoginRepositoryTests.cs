using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using NSubstitute;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using Xunit;

namespace SimpleAuctions.Tests;

[Collection("Database")]
public class LoginRepositoryTests
{
    private static IConfiguration BuildConfig()
    {
        var connStr = Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
            ?? throw new InvalidOperationException("Set TEST_DB_CONNECTION to a TEST database connection string.");

        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuctionDatabase"] = connStr
            })
            .Build();
    }

    [Fact]
    public async Task Login_CorrectPassword_ReturnsOk()
    {
        // Arrange
        var config = BuildConfig();
        var repo = new UserRepository(config);
        var hasher = new PasswordHasher<User>();
        var email = $"login-{Guid.NewGuid()}@email.se";
        var password = "DemoPassword123!";
        var hash = hasher.HashPassword(new(0, email, ""), password);
        await repo.Create(email, hash);

        var context = new DefaultHttpContext
        {
            Session = new TestSession()
        };
        var data = new LoginDto(email, password);

        // Act
        var result = await AuthEndpoints.Login(data, context, repo, hasher);

        // Assert
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, status.StatusCode);
    }

    private sealed class TestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _storage = new();
        public string Id => "test_session";
        public bool IsAvailable => true;
        public IEnumerable<string> Keys => _storage.Keys;
        public void Clear() => _storage.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _storage.Remove(key);
        public void Set(string key, byte[] value) => _storage[key] = value;
        public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value) => _storage.TryGetValue(key, out value);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        // Arrange 
        var config = BuildConfig();
        var repo = new UserRepository(config);
        var hasher = new PasswordHasher<User>();
        var email = $"login-{Guid.NewGuid()}@email.se";
        var password = "DemoPassword123!";
        var hash = hasher.HashPassword(new(0, email, ""), password);
        await repo.Create(email, hash);

        var context = new DefaultHttpContext();
        var data = new LoginDto(email, "WrongPassword123!");

        // Act
        var result = await AuthEndpoints.Login(data, context, repo, hasher);

        // Assert
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, status.StatusCode);
    }
}