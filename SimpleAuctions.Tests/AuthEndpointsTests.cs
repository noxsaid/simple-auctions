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
}