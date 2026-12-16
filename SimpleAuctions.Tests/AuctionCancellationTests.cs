using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Repositories;
using Xunit;

namespace SimpleAuctions.Tests;

public class AuctionCancellationTests
{
    [Fact]
    public void CancelAuction_LoggedOutUser_ReturnsUnauthorized()
    {
        var repository = Substitute.For<IAuctionRepository>();

        IResult result = AuctionEndpoints.CancelAuction(
            auctionId: 1,
            userId: null,
            isAdmin: false,
            repository);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, status.StatusCode);
    }

    [Fact]
    public void CancelAuction_LoggedInNonAdmin_ReturnsForbidden()
    {
        var repository = Substitute.For<IAuctionRepository>();

        IResult result = AuctionEndpoints.CancelAuction(
            auctionId: 1,
            userId: 2,
            isAdmin: false,
            repository);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, status.StatusCode);
    }
}