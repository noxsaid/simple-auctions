using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using NSubstitute;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Tests;

public class UserEndpointsTests
{
    [Fact]
    public async Task RegisterUser_LocalPartOver64Chars_ReturnsBadRequest()
    {
        // Arrange
        var fakeRepo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var email = new string('a', 65) + "@email.com";
        var password = "DemoPassword123!";
        var data = new CreateUserDto(email, password);
        var createdUser = new User(1, email, hasher.HashPassword(new User(0, email, ""), password));
        fakeRepo.Create(Arg.Any<string>(), Arg.Any<string>()).Returns(Task.FromResult(createdUser));

        // Act
        IResult result = await UserEndpoints.RegisterUser(data, fakeRepo, hasher);

        // Assert
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [Fact]
    public async Task RegisterUser_LocalPartExactly64Chars_ReturnsCreated()
    {
        // Arrange
        var fakeRepo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var email = new string('a', 64) + "@email.com";
        var password = "DemoPassword123!";
        var data = new CreateUserDto(email, password);
        var createdUser = new User(1, email, hasher.HashPassword(new User(0, email, ""), password));
        fakeRepo.Create(Arg.Any<string>(), Arg.Any<string>()).Returns(Task.FromResult(createdUser));

        // Act
        IResult result = await UserEndpoints.RegisterUser(data, fakeRepo, hasher);

        // Assert
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, status.StatusCode);
    }

    [Fact]
    public async Task RegisterUser_OneCharAfterLastDot_ReturnsBadRequest()
    {
        // Arrange
        var fakeRepo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var email = "abc4@email.c";
        var password = "DemoPassword123!";
        var data = new CreateUserDto(email, password);
        var createdUser = new User(1, email, hasher.HashPassword(new User(0, email, ""), password));
        fakeRepo.Create(Arg.Any<string>(), Arg.Any<string>()).Returns(Task.FromResult(createdUser));

        // Act
        IResult result = await UserEndpoints.RegisterUser(data, fakeRepo, hasher);

        // Assert
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [Fact]
    public async Task RegisterUser_TwoCharsAfterLastDot_ReturnsCreated()
    {
        // Arrange
        var fakeRepo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var email = "abc@email.se";
        var password = "DemoPassword123!";
        var data = new CreateUserDto(email, password);
        var createdUser = new User(1, email, hasher.HashPassword(new User(0, email, ""), password));
        fakeRepo.Create(Arg.Any<string>(), Arg.Any<string>()).Returns(Task.FromResult(createdUser));

        // Act
        IResult result = await UserEndpoints.RegisterUser(data, fakeRepo, hasher);

        // Assert
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, status.StatusCode);
    }

    [Fact]
    public async Task RegisterUser_NoDotInDomain_ReturnsBadRequest()
    {
        // Arrange
        var fakeRepo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var email = "abc11@abc";
        var password = "DemoPassword123!";
        var data = new CreateUserDto(email, password);
        var createdUser = new User(1, email, hasher.HashPassword(new User(0, email, ""), password));
        fakeRepo.Create(Arg.Any<string>(), Arg.Any<string>()).Returns(Task.FromResult(createdUser));

        // Act
        IResult result = await UserEndpoints.RegisterUser(data, fakeRepo, hasher);

        // Assert
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    [Fact]
    public async Task RegisterUser_TwoDotsInDomain_ReturnsCreated()
    {
        // Arrange
        var fakeRepo = Substitute.For<IUserRepository>();
        var hasher = new PasswordHasher<User>();
        var email = "abc@mail.example.se";
        var password = "DemoPassword123!";
        var data = new CreateUserDto(email, password);
        var createdUser = new User(1, email, hasher.HashPassword(new User(0, email, ""), password));
        fakeRepo.Create(Arg.Any<string>(), Arg.Any<string>()).Returns(Task.FromResult(createdUser));

        // Act
        IResult result = await UserEndpoints.RegisterUser(data, fakeRepo, hasher);

        // Assert
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, status.StatusCode);
    }
}