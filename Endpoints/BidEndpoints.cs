
using Microsoft.AspNetCore.Mvc;
using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class BidEndpoints
{
    
    public static void MapBidEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions/{id:int}/bids");
        
        // GET /api/auctions/{id}/bids -> calls GetBidsForAuction.
        group.MapGet("", GetBidsForAuction);
        // Post /api/auctions/{id}/bids -> calls PlaceBid.
        group.MapPost("", PlaceBid);
        
    }

    // Handles GET requests. Fetches all bids placed on a specific auction.
    public static async Task<IResult> GetBidsForAuction(int id, [FromServices] IAuctionRepository auctions, [FromServices] IBidRepository bids)
    {   
        // Checks if auction found, if not returns 404  not Found.
        if (await auctions.GetById(id) is null) return Results.NotFound(); 
        // Auction exists then fetch its bids and return HTTP 200 OK with the JSON list.
        return Results.Ok(await bids.GetByAuction(id));                    
    }

    // Handles POST requests, lets a loggedin buyer place a new bid on an auction.
    public static async Task<IResult> PlaceBid(int id, CreateBidDto data, HttpContext context, [FromServices] IBidRepository repository)
    {
        // Checks the log in cookie/session
        // if buyerId is null then nobody is logged in returns 401 unauthorized.
        int? buyerId = context.Session.GetInt32("UserId");
        if (buyerId is null) return Results.Unauthorized();
        var result = await repository.Create(id, data.Amount, buyerId.Value);

        // Translate the repository's 3-slot result into the right HTTP status code
        if (!result.Found) return Results.NotFound();
        if (result.Error is not null) return Results.BadRequest(new { message = result.Error });

        // Everything succeeded -> return HTTP 201 Created with the URL and the new Bid JSON.
        return Results.Created($"/api/auctions/{id}/bids", result.Bid);
    }
}
