using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using NSubstitute;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests;

public class AuthEndpointsTests
{
    [Fact]
    public async Task Login_MissingPassword_ReturnsBadRequest()
    {
        var fakeRepo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var context = new DefaultHttpContext();
        var data = new LoginDto("user@email.se", "");

        IResult result = await AuthEndpoints.Login(data, context, fakeRepo, hasher);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        var fakeRepo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var context = new DefaultHttpContext();
        var email = "user@email.se";
        var userForHash = new User(0, email, "");
        var hash = hasher.HashPassword(userForHash, "DemoPassword123!");
        var existingUser = new User(1, email, hash);
        fakeRepo.GetByEmail(email).Returns(Task.FromResult<User?>(existingUser));
        var data = new LoginDto(email, "WrongPassword1!");

        IResult result = await AuthEndpoints.Login(data, context, fakeRepo, hasher);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, status.StatusCode);
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsUnauthorized()
    {
        var fakeRepo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var context = new DefaultHttpContext();
        var data = new LoginDto("unknown@email.se", "DemoPassword123!");

        IResult result = await AuthEndpoints.Login(data, context, fakeRepo, hasher);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, status.StatusCode);
    }

    [Fact]
    public async Task Login_CorrectCredentials_ReturnsOk()
    {
        var fakeRepo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var context = new DefaultHttpContext();
        context.Session = Substitute.For<ISession>();
        var email = "user@email.se";
        var password = "DemoPassword123!";
        var userForHash = new User(0, email, "");
        var hash = hasher.HashPassword(userForHash, password);
        var existingUser = new User(1, email, hash);
        fakeRepo.GetByEmail(email).Returns(Task.FromResult<User?>(existingUser));
        var data = new LoginDto(email, password);

        IResult result = await AuthEndpoints.Login(data, context, fakeRepo, hasher);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, status.StatusCode);
    }

    [Fact]
    public async Task Login_PlainTextStoredPassword_ReturnsUnauthorized()
    {
        var fakeRepo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var context = new DefaultHttpContext();
        context.Session = Substitute.For<ISession>();
        var email = "user@email.se";
        var password = "DemoPassword123!";
        var existingUser = new User(1, email, password);
        fakeRepo.GetByEmail(email).Returns(Task.FromResult<User?>(existingUser));
        var data = new LoginDto(email, password);

        IResult result = await AuthEndpoints.Login(data, context, fakeRepo, hasher);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, status.StatusCode);
    }
}