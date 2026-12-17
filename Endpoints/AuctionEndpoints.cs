using Microsoft.AspNetCore.Http;
using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");

        group.MapGet("", GetAllAuctions);

        // Session read stays in the lambda so GetMyAuctions can be unit tested.
        group.MapGet("/myauction", async (
            HttpContext context,
            IAuctionRepository auctions,
            BidRepository bids) =>
            await GetMyAuctions(
                context.Session.GetInt32("UserId"),
                auctions,
                bids));

        group.MapGet("/{id:int}", async (
            int id,
            IAuctionRepository auctions,
            BidRepository bids) =>
        {
            var auction = await auctions.GetById(id);
            if (auction is null)
                return Results.NotFound();

            var history = await bids.GetByAuction(id);
            bool ended = DateTimeOffset.UtcNow >= auction.EndTime;
            var highest = history.FirstOrDefault();

            return Results.Ok(new
            {
                auction.Id,
                auction.Name,
                auction.Description,
                auction.StartPrice,
                auction.Category,
                auction.StartTime,
                auction.EndTime,
                auction.SellerId,
                auction.IsCancelled,
                ended,
                currentPrice = highest?.Amount,
                winnerId = auction.IsCancelled || !ended
                    ? null
                    : highest?.BuyerId,
                bids = history
            });
        });

        group.MapPost("", async (
            CreateAuctionDto data,
            HttpContext context,
            IAuctionRepository repository) =>
            await CreateAuction(
                data,
                context.Session.GetInt32("UserId"),
                repository));

        group.MapPost("/{id:int}/cancel", async (
            int id,
            HttpContext context,
            IUserRepository users,
            IAuctionRepository auctions) =>
            await CancelAuction(
                id,
                context.Session.GetInt32("UserId"),
                users,
                auctions));
    }

    public static async Task<IResult> CancelAuction(
        int auctionId,
        int? userId,
        IUserRepository users,
        IAuctionRepository auctions)
    {
        if (userId is null)
            return Results.Unauthorized();

        var user = await users.GetById(userId.Value);
        if (user is null || !user.IsAdmin)
            return Results.StatusCode(StatusCodes.Status403Forbidden);

        var auction = await auctions.GetById(auctionId);
        if (auction is null)
            return Results.NotFound();

        if (auction.IsCancelled || auction.EndTime <= DateTimeOffset.UtcNow)
            return Results.Conflict();

        bool cancelled = await auctions.Cancel(auctionId);
        return cancelled
            ? Results.Ok()
            : Results.Conflict();
    }

    public static async Task<IResult> GetAllAuctions(
        IAuctionRepository repository,
        string? category = null)
    {
        if (string.IsNullOrWhiteSpace(category))
            return Results.Ok(await repository.GetAll());

        string? normalized = CategoryNormalized(category);
        if (normalized is null)
        {
            return Results.BadRequest(new
            {
                message = "Category needs to be Automatic or Manual"
            });
        }

        return Results.Ok(await repository.GetByCategory(normalized));
    }

    public static async Task<IResult> CreateAuction(
        CreateAuctionDto data,
        int? sellerId,
        IAuctionRepository repository)
    {
        if (sellerId is null)
            return Results.Unauthorized();

        string? category = CategoryNormalized(data.Category);
        DateTimeOffset now = DateTimeOffset.UtcNow;

        if (string.IsNullOrWhiteSpace(data.Name) || data.Name.Trim().Length > 200)
        {
            return Results.BadRequest(new
            {
                message = "Name (1-200 characters) is required"
            });
        }

        if (string.IsNullOrWhiteSpace(data.Description))
        {
            return Results.BadRequest(new
            {
                message = "Description is required"
            });
        }

        if (data.StartPrice <= 0)
        {
            return Results.BadRequest(new
            {
                message = "StartPrice must be bigger than 0"
            });
        }

        if (category is null)
        {
            return Results.BadRequest(new
            {
                message = "Category must be Automatic or Manual"
            });
        }

        if (data.StartTime.Year < 1000
            || data.EndTime.Year < 1000
            || data.EndTime <= now
            || data.EndTime <= data.StartTime)
        {
            return Results.BadRequest(new
            {
                message = "A future endTime after startTime is required"
            });
        }

        var auction = await repository.Create(
            data.Name.Trim(),
            data.Description.Trim(),
            data.StartPrice,
            category,
            data.StartTime,
            data.EndTime,
            sellerId.Value);

        return Results.Created($"/api/auctions/{auction.Id}", auction);
    }

    public static async Task<IResult> GetMyAuctions(
        int? sellerId,
        IAuctionRepository auctions,
        BidRepository bids)
    {
        if (sellerId is null)
            return Results.Unauthorized();

        var ownAuctions = await auctions.GetBySellerId(sellerId.Value);
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var results = new List<object>();

        foreach (Auction auction in ownAuctions)
        {
            var history = await bids.GetByAuction(auction.Id);
            string state = GetAuctionState(auction, history.Count > 0, now);

            results.Add(new
            {
                auction.Id,
                auction.Name,
                auction.Description,
                auction.StartPrice,
                auction.Category,
                auction.StartTime,
                auction.EndTime,
                auction.SellerId,
                auction.IsCancelled,
                state
            });
        }

        return Results.Ok(results);
    }

    public static string GetAuctionState(
        Auction auction,
        bool hasBids,
        DateTimeOffset now)
    {
        if (now < auction.StartTime)
            return "not_started";

        if (now < auction.EndTime)
            return "ongoing";

        if (hasBids)
            return "ended_with_bids";

        return "ended_without_bids";
    }

    private static string? CategoryNormalized(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        string trimmed = raw.Trim();

        if (trimmed.Equals("Automatic", StringComparison.OrdinalIgnoreCase))
            return "Automatic";

        if (trimmed.Equals("Manual", StringComparison.OrdinalIgnoreCase))
            return "Manual";

        return null;
    }
}