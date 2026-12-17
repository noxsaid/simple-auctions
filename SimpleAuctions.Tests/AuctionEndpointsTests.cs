using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;
using Xunit;
namespace SimpleAuctions.Tests;

public class AuctionEndpointsTests
{
    [Fact]
    public async Task GetAllAuctions_ReturnsOkWithCars()
    {
        var fakeRepo = Substitute.For<IAuctionRepository>();
        var startTime = DateTimeOffset.UtcNow.AddHours(-1);
        var endTime = DateTimeOffset.UtcNow.AddDays(5);
        // creates a fake list with a car
        var fakeCars = new List<Auction>
        {
            new(1, "Volvo V70", "Clean family car", 45000m, "Automatic", startTime, endTime, 1)
        };

        // fake database answers 
        fakeRepo.GetAll().Returns(Task.FromResult(fakeCars));

        // uses actual endpoint method to get the fake datatabase result
        IResult result = await AuctionEndpoints.GetAllAuctions(fakeRepo);

        // asserts that the result is right with http codes
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, status.StatusCode);

        // makes sure the body result is a list of cars 
        var body = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var returnedCars = Assert.IsType<List<FilteredAuction>>(body.Value);

        // makes sure the car and name are correct
        Assert.Single(returnedCars);
        Assert.Equal("Volvo V70", returnedCars[0].Name);
    }

    [Fact]
    public async Task CreateAuction_LoggedInAndValid_ReturnsCreatedCar()
    {
        // creates a fake database and sets up the input data
        var fakeRepo = Substitute.For<IAuctionRepository>();
        var startTime = DateTimeOffset.UtcNow.AddHours(1);
        var endTime = DateTimeOffset.UtcNow.AddDays(3);
        // extra space in input to check if trim works. and lowercase "automatic" to check normalization
        // expanded createAuctionDto and Auction
        var input = new CreateAuctionDto("  Saab 9-5 Aero  ", "  Full service history  ", 55000m, "automatic", startTime, endTime);
        // the value thats expected back from fake database
        var createdAuction = new Auction(42, "Saab 9-5 Aero", "Full service history", 55000m, "Automatic", startTime, endTime, 7);
        fakeRepo.Create("Saab 9-5 Aero", "Full service history", 55000m, "Automatic", startTime, endTime, 7).Returns(Task.FromResult(createdAuction));

        // passing sellerId as 7 directly to simulate a logged in user
        IResult result = await AuctionEndpoints.CreateAuction(input, 7, fakeRepo);

        // verifying 201 created and that the returned car matches
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status201Created, status.StatusCode);

        // checks that body contains an auction object & verifies returned auction has expected ID and trimmed name
        var body = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var returnedAuction = Assert.IsType<Auction>(body.Value);
        Assert.Equal(42, returnedAuction.Id);
        Assert.Equal("Saab 9-5 Aero", returnedAuction.Name);
        Assert.Equal("Automatic", returnedAuction.Category);
    }

    [Fact]
    public async Task CreateAuction_NotLoggedIn_ReturnsUnauthorized()
    {
        // creates fake database and valid car input but sellerId will be null
        var fakeRepo = Substitute.For<IAuctionRepository>();
        var input = new CreateAuctionDto("Volvo 240", "Good daily driver", 25000m, "Manual", DateTimeOffset.UtcNow.AddHours(1), DateTimeOffset.UtcNow.AddDays(2));

        // calling the endpoint with sellerId as null to act as a logged out user
        IResult result = await AuctionEndpoints.CreateAuction(input, null, fakeRepo);

        // verifies that status code is 401 unauthorized
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, status.StatusCode);

        // makes sure create() was never called on the fake database with default as placeholders
        await fakeRepo.DidNotReceiveWithAnyArgs().Create(default!, default!, default, default!, default, default, default);
    }

    // test runs once for each InlineData row

    // empty car name
    // space only car name
    // boundary value. 201 characters
    // empty description
    // startPrice 0 
    // startPrice negative
    // invalid category (not automatic or manual)
    // EndTime in the past. -1
    // EndTime before StartTime (starts in 3 days, ends in 2 days)
    [Theory]
    [InlineData("", "Nice car", 10000, "Manual", 0, 1)]
    [InlineData("   ", "Nice car", 10000, "Manual", 0, 1)]       
    [InlineData("OVER_200", "Nice car", 10000, "Manual", 0, 1)]
    [InlineData("Volvo 850", "", 10000, "Manual", 0, 1)]
    [InlineData("Volvo 850", " car", 0, "Manual", 0, 1)]
    [InlineData("Volvo 850", "Nice car", -100, "Manual", 0, 1)]
    [InlineData("Volvo 850", "Nice car", 10000, "Hybrid", 0, 1)]
    [InlineData("Volvo 850", "Nice car", 10000, "Manual", 0, -1)]
    [InlineData("Volvo 850", "Nice car", 10000, "Manual", 3, 2)]
    public async Task CreateAuction_InvalidInput_ReturnsBadReq(
        string rawName,
        string description,
        decimal startPrice,
        string category,
        int startDaysOffset,
        int endDaysOffset)
    {
        // build invalid input, creates a 201 char string for the "OVER_200" test
        var fakeRepo = Substitute.For<IAuctionRepository>();
        string name;
        if (rawName == "OVER_200")
        {
            name = new string('A', 201);
        }
        else
        {
            name = rawName;
        }
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var input = new CreateAuctionDto(name, description, startPrice, category, now.AddDays(startDaysOffset), now.AddDays(endDaysOffset));

        // logged in userId 7 tries to create the invalid auction
        IResult result = await AuctionEndpoints.CreateAuction(input, 7, fakeRepo);

        // verify 400 Bad Request
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, status.StatusCode);

        // makes sure create() was never called on the fake database, with default as placeholders
        await fakeRepo.DidNotReceiveWithAnyArgs().Create(default!, default!, default, default!, default, default, default);
    }

    // tests all 4 states returned by GET /api/auctions/myauction
    [Theory]
    [InlineData(1, 3, false, "not_started")]
    [InlineData(-1, 3, false, "ongoing")]
    [InlineData(-3, -1, true, "ended_with_bids")]
    [InlineData(-3, -1, false, "ended_without_bids")]
    public void GetAuctionState_ReturnsExpectedLifecycleState(
        int startDaysOffset,
        int endDaysOffset,
        bool hasBids,
        string expectedState)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var auction = new Auction(
            1,
            "Saab 900 Turbo",
            "Classic hatchback",
            80000m,
            "Manual",
            now.AddDays(startDaysOffset),
            now.AddDays(endDaysOffset),
            7);

        string state = AuctionEndpoints.GetAuctionState(auction, hasBids, now);

        Assert.Equal(expectedState, state);
    }

    // tests get auctions by category 
    [Fact]
    public async Task GetAuctions_WithCategory()
    {
        var fakeRepo = Substitute.For<IAuctionRepository>();
        var startTime = DateTimeOffset.UtcNow.AddHours(-1);
        var endTime = DateTimeOffset.UtcNow.AddDays(3);
        var fakeCars = new List<Auction>
        {
            new(2, "BMW 325i", "6-speed gearbox", 62000m, "Manual", startTime, endTime, 1)
        };

        // fake database returns only manual cars
        fakeRepo.GetByCategory("Manual").Returns(Task.FromResult(fakeCars));

        // pass lowercase "manual" to verify CategoryNormalized fixes the casing
        IResult result = await AuctionEndpoints.GetAllAuctions(fakeRepo, "manual");

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, status.StatusCode);

        var body = Assert.IsAssignableFrom<IValueHttpResult>(result);
        var returnedCars = Assert.IsType<List<FilteredAuction>>(body.Value);
        Assert.Single(returnedCars);
        Assert.Equal("Manual", returnedCars[0].Category);
    }

    // tests invalid category, returns 400 Bad Request without calling the database
    [Fact]
    public async Task GetAuctions_InvalidCategory_ReturnsBadRequest()
    {
        var fakeRepo = Substitute.For<IAuctionRepository>();

        IResult result = await AuctionEndpoints.GetAllAuctions(fakeRepo, "Electric");

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, status.StatusCode);

        // makes sure GetByCategory was never called on the fake database
        await fakeRepo.DidNotReceiveWithAnyArgs().GetByCategory(default!);
    }

    // tests that logged out user gets 401 unauthorized when trying to get /myauction
    [Fact]
    public async Task GetMyAuctions_NotLoggedIn_ReturnsUnauthorized()
    {
        var fakeRepo = Substitute.For<IAuctionRepository>();

        IResult result = await AuctionEndpoints.GetMyAuctions(null, fakeRepo, null!);

        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, status.StatusCode);
    }
}
