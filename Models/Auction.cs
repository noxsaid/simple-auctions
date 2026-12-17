namespace SimpleAuctions.Models;

public record Auction(
    int Id,
    string Name,
    string Description,
    decimal StartPrice,
    string Category,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    int SellerId,
    bool IsCancelled = false);
