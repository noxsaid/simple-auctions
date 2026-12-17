using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using Xunit;

namespace SimpleAuctions.Tests;

public class AuctionCancellationTests
{
    [Fact]
    public async Task CancelAuction_LoggedOutUser_ReturnsUnauthorized()
    {
        var users = Substitute.For<IUserRepository>();
        var auctions = Substitute.For<IAuctionRepository>();

        IResult result = await AuctionEndpoints.CancelAuction(
            auctionId: 1,
            userId: null,
            users,
            auctions);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, status.StatusCode);
    }

    [Fact]
    public async Task CancelAuction_LoggedInNonAdmin_ReturnsForbidden()
    {
        var users = Substitute.For<IUserRepository>();
        var auctions = Substitute.For<IAuctionRepository>();
        users.GetById(2).Returns(Task.FromResult<User?>(
            new User(2, "user@example.test", "hash", IsAdmin: false)));

        IResult result = await AuctionEndpoints.CancelAuction(
            auctionId: 1,
            userId: 2,
            users,
            auctions);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, status.StatusCode);
    }

    [Fact]
    public async Task CancelAuction_AdminWithMissingAuction_ReturnsNotFound()
    {
        var users = Substitute.For<IUserRepository>();
        var auctions = Substitute.For<IAuctionRepository>();
        users.GetById(1).Returns(Task.FromResult<User?>(
            new User(1, "admin@example.test", "hash", IsAdmin: true)));

        IResult result = await AuctionEndpoints.CancelAuction(
            auctionId: 99,
            userId: 1,
            users,
            auctions);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, status.StatusCode);
    }

    [Fact]
    public async Task CancelAuction_AdminWithEndedAuction_ReturnsConflict()
    {
        var users = Substitute.For<IUserRepository>();
        var auctions = Substitute.For<IAuctionRepository>();
        users.GetById(1).Returns(Task.FromResult<User?>(
            new User(1, "admin@example.test", "hash", IsAdmin: true)));

        var endedAuction = new Auction(
            Id: 99,
            Name: "Ended test auction",
            Description: "Test auction",
            StartPrice: 10m,
            Category: "Manual",
            StartTime: DateTimeOffset.UtcNow.AddDays(-2),
            EndTime: DateTimeOffset.UtcNow.AddDays(-1),
            SellerId: 2);

        auctions.GetById(99).Returns(Task.FromResult<Auction?>(endedAuction));

        IResult result = await AuctionEndpoints.CancelAuction(
            auctionId: 99,
            userId: 1,
            users,
            auctions);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, status.StatusCode);
    }

    [Fact]
    public async Task CancelAuction_AdminWithAlreadyCancelledAuction_ReturnsConflict()
    {
        var users = Substitute.For<IUserRepository>();
        var auctions = Substitute.For<IAuctionRepository>();
        users.GetById(1).Returns(Task.FromResult<User?>(
            new User(1, "admin@example.test", "hash", IsAdmin: true)));

        var cancelledAuction = new Auction(
            Id: 100,
            Name: "Cancelled test auction",
            Description: "Test auction",
            StartPrice: 10m,
            Category: "Manual",
            StartTime: DateTimeOffset.UtcNow.AddDays(-1),
            EndTime: DateTimeOffset.UtcNow.AddDays(1),
            SellerId: 2,
            IsCancelled: true);

        auctions.GetById(100).Returns(Task.FromResult<Auction?>(cancelledAuction));

        IResult result = await AuctionEndpoints.CancelAuction(
            auctionId: 100,
            userId: 1,
            users,
            auctions);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, status.StatusCode);
    }

    [Fact]
    public async Task CancelAuction_AdminWithOngoingAuction_CancelsAndReturnsOk()
    {
        var users = Substitute.For<IUserRepository>();
        var auctions = Substitute.For<IAuctionRepository>();
        users.GetById(1).Returns(Task.FromResult<User?>(
            new User(1, "admin@example.test", "hash", IsAdmin: true)));

        var ongoingAuction = new Auction(
            Id: 101,
            Name: "Ongoing test auction",
            Description: "Test auction",
            StartPrice: 10m,
            Category: "Manual",
            StartTime: DateTimeOffset.UtcNow.AddHours(-1),
            EndTime: DateTimeOffset.UtcNow.AddHours(1),
            SellerId: 2);

        auctions.GetById(101).Returns(Task.FromResult<Auction?>(ongoingAuction));
        auctions.Cancel(101).Returns(Task.FromResult(true));

        IResult result = await AuctionEndpoints.CancelAuction(
            auctionId: 101,
            userId: 1,
            users,
            auctions);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, status.StatusCode);
        await auctions.Received(1).Cancel(101);
    }
}