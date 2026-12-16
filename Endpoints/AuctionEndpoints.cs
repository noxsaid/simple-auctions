using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

using SimpleAuctions.Models;
namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        group.MapGet("", async (string? category, string? status, AuctionRepository repository) =>
        {
            var allAuctions = await repository.GetAll();
            var result = AuctionFilterRules.Filter(allAuctions, category, status, DateTimeOffset.UtcNow);
            if (result.Error is not null)
                return Results.BadRequest(new { message = result.Error });

            return Results.Ok(result.Auctions);
        });

        //Lists active auctions with optional sorting
        group.MapGet("/active", async (string? sort, AuctionRepository auctions, BidRepository bids) =>
        {
            var now = DateTimeOffset.UtcNow;
            var allAuctions = await auctions.GetAll();
            var allBids = new List<Bid>();

            foreach (var auction in allAuctions)
            {
                if (auction.EndTime > now)
                {
                    var auctionBids = await bids.GetByAuction(auction.Id);
                    allBids.AddRange(auctionBids);
                }
            }

            var result = AuctionQueryRules.GetActiveAuctions(allAuctions, allBids, sort, now);
            if (result.Error is not null)
                return Results.BadRequest(new { message = result.Error });

            return Results.Ok(result.Auctions);
        });


        group.MapGet("/{id:int}", async (int id, AuctionRepository auctions, BidRepository bids) =>
        group.MapGet("", GetAllAuctions);
        // Session read stays in the lambda so GetMyAuctions can be called without mocking HttpContext.
        group.MapGet("/myauction", async (HttpContext context, IAuctionRepository auctions, BidRepository bids) =>
        await GetMyAuctions(context.Session.GetInt32("UserId"), auctions, bids));
        group.MapGet("/{id:int}", async (int id, IAuctionRepository auctions, BidRepository bids) =>
        {
            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();

            var history = await bids.GetByAuction(id); // fetches all bids for this auction
            var evaluation = AuctionResultRules.Evaluate(auction, history, DateTimeOffset.UtcNow); // Evaluates status, price and winner.
            return Results.Ok(new
            {
                auction.Id,
                auction.Name,
                auction.EndTime,
                auction.SellerId,
                evaluation.Ended, // True when EndTime has been reached
                evaluation.Status, // Ongoing/Ended
                evaluation.CurrentPrice, // highest bid/null
                evaluation.WinnerId, // Winning buyer ID once ended. 
                evaluation.Bids
            });
        });
        group.MapPost("", async (CreateAuctionDto data, HttpContext context, AuctionRepository repository) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null) return Results.Unauthorized();
            if (string.IsNullOrWhiteSpace(data.Name) || data.Name.Trim().Length > 200
                || data.EndTime <= DateTimeOffset.UtcNow || data.EndTime.Year < 1000
                || (data.Category is not null && data.Category.Trim().Length > 100))
                return Results.BadRequest(new { message = "Name (1–200 characters) and a future endTime are required." });
            var auction = await repository.Create(data.Name.Trim(), data.EndTime, sellerId.Value, data.Category ?? "General");
            return Results.Created($"/api/auctions/{auction.Id}", auction);
        });
                auction.Description,
                auction.StartPrice,
                auction.Category,
                auction.StartTime,
                auction.EndTime,
                auction.SellerId,
                ended,
                currentPrice = highest?.Amount,
                winnerId = ended ? highest?.BuyerId : null,
                bids = history
            });
        });

        //extracted userId here,reads userId from the session here so CreateAuction can be unit tested without mocking httpContext
        group.MapPost("", async (CreateAuctionDto data, HttpContext context, IAuctionRepository repository) =>
        await CreateAuction(data, context.Session.GetInt32("UserId"), repository));
    }

    // method for unit test 
    public static async Task<IResult> GetAllAuctions(IAuctionRepository repository, string? category = null)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return Results.Ok(await repository.GetAll());
        }

        string? normalized = CategoryNormalized(category);
        if (normalized is null)
        {
            return Results.BadRequest(new { message = "Category needs to be Automatic or Manual" });
        }
        return Results.Ok(await repository.GetByCategory(normalized));
    }

    // method for POST auctions unit test
    public static async Task<IResult> CreateAuction(CreateAuctionDto data, int? sellerId, IAuctionRepository repository)
    {
        if (sellerId is null) return Results.Unauthorized();
        string? category = CategoryNormalized(data.Category);
        DateTimeOffset now = DateTimeOffset.UtcNow;

        if (string.IsNullOrWhiteSpace(data.Name) || data.Name.Trim().Length > 200)
            return Results.BadRequest(new { message = "Name (1-200 characters ) is required" });
        if (string.IsNullOrWhiteSpace(data.Description))
            return Results.BadRequest(new { message = "Description is required" });
        if (data.StartPrice <= 0)
            return Results.BadRequest(new { message = "StartPrice must be bigger than 0" });
        if (category is null)
            return Results.BadRequest(new { message = "Category must be Automatic or Manual" });
        if (data.StartTime.Year < 1000 || data.EndTime.Year < 1000 || data.EndTime <= now || data.EndTime <= data.StartTime)
            return Results.BadRequest(new { message = "Name (1-200 characters) and a future endTime is required" });

        var auction = await repository.Create(
            data.Name.Trim(),
            data.Description.Trim(),
            data.StartPrice,
            category,
            data.StartTime,
            data.EndTime,
            sellerId.Value);

        // 201 created + location header pointing at GET /api/auctions/id
        return Results.Created($"/api/auctions/{auction.Id}", auction);
    }

    // returns the logged in sellers own auctions with their states
    public static async Task<IResult> GetMyAuctions(int? sellerId, IAuctionRepository auctions, BidRepository bids)
    {
        if (sellerId is null) return Results.Unauthorized();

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
                state
            });
        }

        return Results.Ok(results);
    }

    // checks which of the 4 states an auction is currently in
    public static string GetAuctionState(Auction auction, bool hasBids, DateTimeOffset now)
    {
        if (now < auction.StartTime)
        {
            return "not_started";
        }
        else if (now < auction.EndTime)
        {
            return "ongoing";
        }
        else if (hasBids)
        {
            return "ended_with_bids";
        }
        else
        {
            return "ended_without_bids";
        }
    }

    // standardized casing so manual and Manual match the same rows in Mysql
    private static string? CategoryNormalized(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        string trimmed = raw.Trim();
        if (trimmed.Equals("Automatic", StringComparison.OrdinalIgnoreCase))
        {
            return "Automatic";
        }
        else if (trimmed.Equals("Manual", StringComparison.OrdinalIgnoreCase))
        {
            return "Manual";
        }
        else
        {
            return null;
        }
    }
}