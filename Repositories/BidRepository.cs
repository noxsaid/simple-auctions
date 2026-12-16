using MySqlConnector;
using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

// Adding 'IBidRepository' tells C# that this real MySQL class fulfills
// the IBidRepository contract (it has real code for GetByAuction and Create).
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
            bids.Add(new Bid(reader.GetInt32("id"), reader.GetDecimal("amount"),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("time"), DateTimeKind.Utc)),
                reader.GetInt32("buyer_id"), reader.GetInt32("auction_id")));
        return bids;
    }

    public async Task<(Bid? Bid, string? Error, bool Found)> Create(int auctionId, decimal amount, int buyerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        // Fetches startprice, starttime, endtime and seller id (instead of just id as before)
        decimal startPrice;          
        DateTimeOffset startTime;
        DateTimeOffset endTime;
        int sellerId;

        // Checks if the auction exists and grabs the start price, start time, end time and seller id from it.
        await using (var auctioncommand = new MySqlCommand(
            "SELECT start_price, start_time, end_time, seller_id FROM auctions WHERE id = @id;", connection))
        {
            auctioncommand.Parameters.AddWithValue("@id", auctionId);
            await using var reader = await auctioncommand.ExecuteReaderAsync();

            // If no rows comes back then the auction doesn't exists (Endpoint will return 404 Not Found).
            if (!await reader.ReadAsync())
                return (null, "Auction not found.", false);

            // Converts the Mysql DateTime to utc DateTimeOffSet.
            startPrice = reader.GetDecimal("start_price"); 
            startTime = new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("start_time"), DateTimeKind.Utc));
            endTime = new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("end_time"), DateTimeKind.Utc));
            sellerId = reader.GetInt32("seller_id");
        }

        // New Query that finds the highest bid on this auction.
        // Max(amount) brings the highest bid and if no bid exists then it return DBNull.
        decimal? currentHighestbid = null;

        await using (var highestbid = new MySqlCommand(
            "SELECT Max(amount) FROM bids WHERE auction_id = @auction;", connection))
        {
            highestbid.Parameters.AddWithValue("@auction", auctionId);
            object? result = await highestbid.ExecuteScalarAsync();

            // If the result or DBNull then no bids exists yet, it sets currentHighestBid to null.
            if (result != null && result != DBNull.Value)
            {
                currentHighestbid = Convert.ToDecimal(result);
            }
        }

        // "now" gets current UTC time.
        // All the 8 arguments/rules in BidRules.validate.
        var now = DateTimeOffset.UtcNow;
        string? error = BidRules.Validate(amount,startPrice, currentHighestbid, buyerId, sellerId, now, startTime, endTime);
        if (error is not null)
            return (null, error, true);

        // All rules passed. The bid can now be saved in Database.
        await using var insert = new MySqlCommand("""
            INSERT INTO bids (amount, time, buyer_id, auction_id)
            VALUES (@amount, @time, @buyer, @auction);
            """, connection);
        insert.Parameters.AddWithValue("@amount", amount);
        insert.Parameters.AddWithValue("@time", now.UtcDateTime);
        insert.Parameters.AddWithValue("@buyer", buyerId);
        insert.Parameters.AddWithValue("@auction", auctionId);
        await insert.ExecuteNonQueryAsync();
        var bid = new Bid(checked((int)insert.LastInsertedId), amount, now, buyerId, auctionId);
        return (bid, null, true);
    }
}
