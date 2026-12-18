using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public class BidRepository(IConfiguration configuration) : IBidRepository
{
    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Bid>> GetByAuction(int auctionId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand("""
            SELECT id, amount, time, buyer_id, auction_id FROM bids
            WHERE auction_id = @auction ORDER BY amount DESC, id;
            """, connection);

        command.Parameters.AddWithValue("@auction", auctionId);
        await using var reader = await command.ExecuteReaderAsync();

        List<Bid> bids = [];
        while (await reader.ReadAsync())
        {
            bids.Add(new Bid(
                reader.GetInt32("id"),
                reader.GetDecimal("amount"),
                new DateTimeOffset(DateTime.SpecifyKind(
                    reader.GetDateTime("time"),
                    DateTimeKind.Utc)),
                reader.GetInt32("buyer_id"),
                reader.GetInt32("auction_id")));
        }

        return bids;
    }

    public async Task<(Bid? Bid, string? Error, bool Found)> Create(
        int auctionId,
        decimal amount,
        int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        decimal startPrice;
        DateTimeOffset startTime;
        DateTimeOffset endTime;
        int sellerId;
        bool isCancelled;

        await using (var auctionCommand = new MySqlCommand(
            """
            SELECT start_price, start_time, end_time, seller_id, is_cancelled
            FROM auctions
            WHERE id = @id;
            """,
            connection))
        {
            auctionCommand.Parameters.AddWithValue("@id", auctionId);
            await using var reader = await auctionCommand.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return (null, "Auction not found.", false);

            startPrice = reader.GetDecimal("start_price");
            startTime = new DateTimeOffset(DateTime.SpecifyKind(
                reader.GetDateTime("start_time"),
                DateTimeKind.Utc));
            endTime = new DateTimeOffset(DateTime.SpecifyKind(
                reader.GetDateTime("end_time"),
                DateTimeKind.Utc));
            sellerId = reader.GetInt32("seller_id");
            isCancelled = reader.GetBoolean("is_cancelled");
        }

        if (isCancelled)
            return (null, "Cannot bid on a cancelled auction.", true);

        decimal? currentHighestBid = null;

        await using (var highestBidCommand = new MySqlCommand(
            "SELECT MAX(amount) FROM bids WHERE auction_id = @auction;",
            connection))
        {
            highestBidCommand.Parameters.AddWithValue("@auction", auctionId);
            object? result = await highestBidCommand.ExecuteScalarAsync();

            if (result is not null && result != DBNull.Value)
                currentHighestBid = Convert.ToDecimal(result);
        }

        var now = DateTimeOffset.UtcNow;
        string? error = BidRules.Validate(
            amount,
            startPrice,
            currentHighestBid,
            buyerId,
            sellerId,
            now,
            startTime,
            endTime);

        if (error is not null)
            return (null, error, true);

        await using var insert = new MySqlCommand("""
            INSERT INTO bids (amount, time, buyer_id, auction_id)
            VALUES (@amount, @time, @buyer, @auction);
            """, connection);

        insert.Parameters.AddWithValue("@amount", amount);
        insert.Parameters.AddWithValue("@time", now.UtcDateTime);
        insert.Parameters.AddWithValue("@buyer", buyerId);
        insert.Parameters.AddWithValue("@auction", auctionId);

        await insert.ExecuteNonQueryAsync();

        var bid = new Bid(
            checked((int)insert.LastInsertedId),
            amount,
            now,
            buyerId,
            auctionId);

        return (bid, null, true);
    }
}