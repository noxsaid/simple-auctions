using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class AuctionFilterRulesTests
{
    //Fixed reference time so active/ended checks are predictable.
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    // Sampleauctions across two categories (SUV, Sedan) and both statuses (ongoig, ended).
    private static List<Auction> SampleAuctions() =>
    [
        new(1, "Volvo XC60", Now.AddDays(2), 10, "SUV"),
        new(2, "BMW M3", Now.AddDays(3), 10, "Sedan"),
        new(3, "Audi Q7", Now.AddDays(-1), 11, "SUV"),
        new(4, "Saab 9-5", Now.AddHours(-2), 12, "Sedan")
    ];
}