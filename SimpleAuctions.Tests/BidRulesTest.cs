using SimpleAuctions.Rules;
using Xunit;

namespace SimpleAuctions.Tests;

public class BidRulesTest
{
    // Made a fixed fake timestap and stored it in now.
    private static readonly DateTimeOffset now = new(2026,12,10,12,0,0, TimeSpan.Zero);

    // Adds 1 hour in now timestamp for the test.
    private static readonly DateTimeOffset futureEnd= now.AddHours(1);

    
}