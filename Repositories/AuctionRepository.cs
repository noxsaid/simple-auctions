using MySqlConnector;
using SimpleAuctions.Models;

namespace SimpleAuctions.Repositories;

public class AuctionRepository(IConfiguration configuration) : IAuctionRepository
{
    private const string SelectColumns =
        """
        SELECT id, name, description, start_price, category,
               start_time, end_time, seller_id, is_cancelled
        FROM auctions
        """;

    private readonly string connectionString = configuration.GetConnectionString("AuctionDatabase")
        ?? throw new InvalidOperationException("Missing ConnectionStrings:AuctionDatabase.");

    public async Task<List<Auction>> GetAll()
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand($"{SelectColumns} ORDER BY id;", connection);
        await using var reader = await command.ExecuteReaderAsync();

        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));

        return auctions;
    }

    public async Task<List<Auction>> GetByCategory(string category)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            $"{SelectColumns} WHERE category = @category ORDER BY id;", connection);
        command.Parameters.AddWithValue("@category", category);
        await using var reader = await command.ExecuteReaderAsync();

        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));

        return auctions;
    }

    public async Task<List<Auction>> GetBySellerId(int sellerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            $"{SelectColumns} WHERE seller_id = @sellerId ORDER BY id;", connection);
        command.Parameters.AddWithValue("@sellerId", sellerId);
        await using var reader = await command.ExecuteReaderAsync();

        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));

        return auctions;
    }

    public async Task<List<Auction>> GetAuctionsBidOnByUser(int userId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand("""
            SELECT DISTINCT a.id, a.name, a.description, a.start_price, a.category,
                   a.start_time, a.end_time, a.seller_id, a.is_cancelled
            FROM auctions a
            JOIN bids b ON b.auction_id = a.id
            WHERE b.buyer_id = @userId
            ORDER BY a.id;
            """, connection);

        command.Parameters.AddWithValue("@userId", userId);
        await using var reader = await command.ExecuteReaderAsync();

        List<Auction> auctions = [];
        while (await reader.ReadAsync())
            auctions.Add(ReadAuction(reader));

        return auctions;
    }

    public async Task<Auction?> GetById(int id)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            $"{SelectColumns} WHERE id = @id;", connection);
        command.Parameters.AddWithValue("@id", id);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadAuction(reader) : null;
    }

    public async Task<bool> Cancel(int auctionId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand("""
            UPDATE auctions
            SET is_cancelled = TRUE
            WHERE id = @id AND is_cancelled = FALSE;
            """, connection);

        command.Parameters.AddWithValue("@id", auctionId);
        int affectedRows = await command.ExecuteNonQueryAsync();

        return affectedRows == 1;
    }

    public async Task<Auction> Create(
        string name,
        string description,
        decimal startPrice,
        string category,
        DateTimeOffset startTime,
        DateTimeOffset endTime,
        int sellerId)
    {
        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new MySqlCommand("""
            INSERT INTO auctions
                (name, description, start_price, category, start_time, end_time, seller_id)
            VALUES
                (@name, @description, @startPrice, @category, @start, @end, @seller);
            """, connection);

        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@description", description);
        command.Parameters.AddWithValue("@startPrice", startPrice);
        command.Parameters.AddWithValue("@category", category);
        command.Parameters.AddWithValue("@start", startTime.UtcDateTime);
        command.Parameters.AddWithValue("@end", endTime.UtcDateTime);
        command.Parameters.AddWithValue("@seller", sellerId);

        await command.ExecuteNonQueryAsync();

        return new Auction(
            checked((int)command.LastInsertedId),
            name,
            description,
            startPrice,
            category,
            startTime.ToUniversalTime(),
            endTime.ToUniversalTime(),
            sellerId);
    }

    private static Auction ReadAuction(MySqlDataReader reader) => new(
        reader.GetInt32("id"),
        reader.GetString("name"),
        reader.GetString("description"),
        reader.GetDecimal("start_price"),
        reader.GetString("category"),
        new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("start_time"), DateTimeKind.Utc)),
        new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime("end_time"), DateTimeKind.Utc)),
        reader.GetInt32("seller_id"),
        reader.GetBoolean("is_cancelled"));
}
