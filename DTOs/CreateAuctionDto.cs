namespace SimpleAuctions.DTOs;

public record CreateAuctionDto(
    string Name,
    string Description,
    decimal StartPrice,
    string Category,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime);
