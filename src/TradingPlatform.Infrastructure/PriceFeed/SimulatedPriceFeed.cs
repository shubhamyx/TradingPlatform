using System;
using System.Collections.Generic;
using System.Text;
using TradingPlatform.Application.Interfaces;
using System.Collections.Concurrent;


namespace TradingPlatform.Infrastructure.PriceFeed
{
    public class SimulatedPriceFeed :IPriceFeed 
    {
        private static readonly IReadOnlyDictionary<string, decimal> ReferencePrices =
        new Dictionary<string, decimal>
        {
            ["AAPL"] = 180m,
            ["TSLA"] = 250m,
            ["BTC"] = 60000m
        };

    private readonly ConcurrentDictionary<string, decimal> _currentPrices = new();

    private const decimal ReversionStrength = 0.05m;
    private const decimal Volatility = 0.01m;

    public Task<IReadOnlyDictionary<string, FeedTick>> GetLatestPricesAsync(
        IEnumerable<string> symbols,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var result = new Dictionary<string, FeedTick>();

        foreach (var symbol in symbols)
        {
            var reference = ReferencePrices.TryGetValue(symbol, out var refPrice) ? refPrice : 100m;
            var current = _currentPrices.GetOrAdd(symbol, reference);

            var reversion = (reference - current) * ReversionStrength;
            var shockFactor = (decimal)(Random.Shared.NextDouble() * 2.0 - 1.0);
            var shock = current * Volatility * shockFactor;

            var newPrice = Math.Max(current + reversion + shock, 0.01m);
            newPrice = Math.Round(newPrice, 2);

            _currentPrices[symbol] = newPrice;
            result[symbol] = new FeedTick(symbol, newPrice, now);
        }

        return Task.FromResult<IReadOnlyDictionary<string, FeedTick>>(result);
    }
    }
}
