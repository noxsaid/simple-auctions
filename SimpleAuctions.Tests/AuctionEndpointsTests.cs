using Microsoft.AspNetCore.Http;
using NSubstitute;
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
}