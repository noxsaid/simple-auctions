using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        group.MapGet("", GetAllAuctions);
        group.MapGet("/{id:int}", async (int id, IAuctionRepository auctions, BidRepository bids) =>
        {
            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();
            var history = await bids.GetByAuction(id);
            bool ended = DateTimeOffset.UtcNow >= auction.EndTime;
            var highest = history.FirstOrDefault();
            return Results.Ok(new
            {
                auction.Id, auction.Name, auction.EndTime, auction.SellerId,
                ended, currentPrice = highest?.Amount,
                winnerId = ended ? highest?.BuyerId : null,
                bids = history
            });
        });
        
        //extracted userId here,reads userId from the session here so CreateAuction can be unit tested without mocking httpContext
        group.MapPost("", async (CreateAuctionDto data, HttpContext context, IAuctionRepository repository) =>
        await CreateAuction(data, context.Session.GetInt32("UserId"), repository));
    }

    // method for unit test 
    public static async Task<IResult> GetAllAuctions(IAuctionRepository repository)
    {
        var auctions = await repository.GetAll();
        return Results.Ok(auctions);
    }

    // method for POST auctions unit test
    public static async Task<IResult> CreateAuction(CreateAuctionDto data, int? sellerId, IAuctionRepository repository)
    {
        if (sellerId is null) return Results.Unauthorized();
        if (string.IsNullOrWhiteSpace(data.Name) || data.Name.Trim().Length > 200
        || data.EndTime <= DateTimeOffset.UtcNow || data.EndTime.Year < 1000)
        return Results.BadRequest(new { message = "Name (1-200 characters) and a future endTime are required." });
        var auction = await repository.Create(data.Name.Trim(), data.EndTime, sellerId.Value);
        return Results.Created($"/api/auctions/{auction.Id}", auction);
    }
}
