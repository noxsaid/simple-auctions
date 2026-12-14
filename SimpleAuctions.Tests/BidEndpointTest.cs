using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.JSInterop.Infrastructure;
using Microsoft.VisualStudio.TestPlatform.ObjectModel;
using NSubstitute;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using Xunit;

namespace SimpleAuctions.Tests;

public class BidEndpointTest
{
    // This method creates a fake HTTP request context with an in-memory session.
    // If userId is null then simulate a visitor who is NOT logged in.
    // If userId is given (for example 2) then simulate user 2 being logged in.
    private static HttpContext CreateContextUser(int? userId=null)
    {
        var context = new DefaultHttpContext
        {
            Session= new TestSession()
        };

        if (userId is not null)
        {
            context.Session.SetInt32("UserId", userId.Value);
        }

        return context;
    }

    // User is not logged in, HTTP 401 Unauthorized.
    [Fact]
    public async Task PlaceBid_UserNotLoggedIn_Returns401Unauthorized()
    { 
        // Arrange
        // Fake database
        var fakeRepo= Substitute.For<IBidRepository>();
        // Nobody is logged in.
        var context=CreateContextUser(userId:null);
        var dto= new CreateBidDto(9000m);

        // Act
        IResult result = await BidEndpoints.PlaceBid(id: 1, dto, context, fakeRepo);

        // Assert
        // Verifies that the returned IResult actually has an HTTP status code attached to it, and stores it in status.
        // status. statusCode looks for (201, 400, 401, 404, .....)
        var status= Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, status.StatusCode);

        // Extra check, proves that the endpoint stopped early and Never called the database
        await fakeRepo.DidNotReceiveWithAnyArgs().Create(default, default, default);

    }

    [Fact]
    public async Task PlaceBid_AuctionNotFound_Returns404NotFound()
    {
        // Arrange
        var fakeRepo=Substitute.For<IBidRepository>();
        var context=CreateContextUser(userId:2);
        var dto = new CreateBidDto(500m);

        // Script the fake repo to return found=false.
        (Bid? bid, string? Error, bool Found) repoResponse= (null, "action not found", false);
        fakeRepo.Create(999,500m,2).Returns(repoResponse);

        // Act
        // Auction id= 999 doesn't exist.
        IResult result= await BidEndpoints.PlaceBid(id:999,dto,context,fakeRepo);

        // Assert
        var status= Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, status.StatusCode);
    }

    // Biding rule failed (ex: Low bid) returns 400 Bad Request
    [Fact]
    public async Task PlaceBid_RuleValidationFails_Returns400BadRequest()
    {
        // Arrange
        var fakeRepo= Substitute.For<IBidRepository>();
        var context= CreateContextUser(userId:2);
        var dto= new CreateBidDto(670m);

        // Script the fake repo to return error message.
        (Bid? bid,string? Error, bool Found) repoResponse= (null, "Bid must be higher then current highest bid", true);
        fakeRepo.Create(1,670m,2).Returns(repoResponse);

        // Act
        IResult result= await BidEndpoints.PlaceBid(id:1,dto,context,fakeRepo);
    
        // Assert
        var status =Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, status.StatusCode);
    }

    // Checks if valid bid is saved returns HTTP.
    [Fact]
    public async Task PlaceBid_ValidBid_Returns201CreatedWithBid()
    {
        // Arrange
        var fakeRepo= Substitute.For<IBidRepository>();
        var context= CreateContextUser(userId:2);
        var dto= new CreateBidDto(500m);

        var savedBid= new Bid(Id:10, Amount:500m, Time: DateTimeOffset.UtcNow, BuyerId:2, AuctionId:1);

        // Script the fake repo to return the saved bid.
        (Bid? bid,string? Error, bool Found) repoResponse= (savedBid, null, true);
        fakeRepo.Create(1,500m,2).Returns(repoResponse);

        // Act
        IResult result= await BidEndpoints.PlaceBid(id:1,dto,context,fakeRepo);

        // Assert
        var status =Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, status.StatusCode);

        // Checks if the JSON return contains savedBid.
        var body= Assert.IsAssignableFrom<IValueHttpResult>(result);
        var returnbid= Assert.IsType<Bid>(body.Value);
        Assert.Equal(10, returnbid.Id);
        Assert.Equal(500m, returnbid.Amount);
        Assert.Equal(2,returnbid.BuyerId);   
    }

    // In-memory ISession implementation for testing session state.
    private class TestSession: ISession
    {
        private readonly Dictionary<string, byte[]> _storage = new();
        public string Id => "test-session";
        public bool IsAvailable => true;
        public IEnumerable<string> Keys => _storage.Keys;
        public void Clear() => _storage.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _storage.Remove(key);
        public void Set(string key, byte[] value) => _storage[key] = value;
        public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value) => _storage.TryGetValue(key, out value);
    }
}