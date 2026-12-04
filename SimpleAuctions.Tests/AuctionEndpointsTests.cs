using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.DTOs;
using SimpleAuctions.Endpoints;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using Xunit;
namespace SimpleAuctions.Tests;

public class AuctionEndpointsTests
{
    [Fact]
    public async Task GetAllAuctions_ReturnsOkWithCars()
    {
        var fakeRepo = Substitute.For<IAuctionRepository>();
        // creates a fake list with a car
        var fakeCars = new List<Auction>
        {
            new(1, "Volvo V70", DateTimeOffset.UtcNow.AddDays(5), 1)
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
        var returnedCars = Assert.IsType<List<Auction>>(body.Value);

        // makes sure the car and name are correct
        Assert.Single(returnedCars);
        Assert.Equal("Volvo V70", returnedCars[0].Name);
    }

    [Fact]
    public async Task CreateAuction_LoggedInAndValid_ReturnsCreatedCar()
    {
        // creates a fake database and sets up the input data
        var fakeRepo = Substitute.For<IAuctionRepository>();
        var endTime = DateTimeOffset.UtcNow.AddDays(3);
        // extra space in input to check if trim works
        var input = new CreateAuctionDto("  Saab 9-5 Aero  ", endTime);
        // the value thats expected back from fake database
        var createdAuction = new Auction(42, "Saab 9-5 Aero", endTime, 7);
        fakeRepo.Create("Saab 9-5 Aero", endTime, 7).Returns(Task.FromResult(createdAuction));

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
    }
}