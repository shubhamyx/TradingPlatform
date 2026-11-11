using TradingPlatform.Infrastructure.PriceFeed;

namespace TradingPlatform.Infrastructure.Tests;

public class SimulatedPriceFeedTests
{
    [Fact]
    public async Task GetLatestPricesAsync_ReturnsPriceForEachRequestedSymbol()
    {
        var feed = new SimulatedPriceFeed();
        var symbols = new[] { "AAPL", "TSLA", "BTC" };

        var result = await feed.GetLatestPricesAsync(symbols, CancellationToken.None);

        Assert.Equal(3, result.Count);
        Assert.All(symbols, symbol => Assert.True(result.ContainsKey(symbol)));
    }

    [Fact]
    public async Task GetLatestPricesAsync_PriceStaysPositive_OverManyTicks()
    {
        var feed = new SimulatedPriceFeed();
        var symbols = new[] { "AAPL" };

        for (int i = 0; i < 1000; i++)
        {
            var result = await feed.GetLatestPricesAsync(symbols, CancellationToken.None);
            Assert.True(result["AAPL"].Price > 0);
        }
    }

    [Fact]
    public async Task GetLatestPricesAsync_StaysNearReferencePrice_OverManyTicks()
    {
        // AAPL's reference price is 180m — over many ticks of mean reversion,
        // price should stay within a reasonable band, not drift away unboundedly.
        var feed = new SimulatedPriceFeed();
        var symbols = new[] { "AAPL" };

        decimal lastPrice = 0;
        for (int i = 0; i < 500; i++)
        {
            var result = await feed.GetLatestPricesAsync(symbols, CancellationToken.None);
            lastPrice = result["AAPL"].Price;
        }

        // Loose band check — this isn't asserting exact values, just that
        // mean reversion is actually doing its job and not letting price wander off.
        Assert.InRange(lastPrice, 150m, 210m);
    }

    [Fact]
    public async Task GetLatestPricesAsync_UnseededSymbol_DefaultsToHundred()
    {
        var feed = new SimulatedPriceFeed();
        var symbols = new[] { "UNKNOWN_SYMBOL" };

        var result = await feed.GetLatestPricesAsync(symbols, CancellationToken.None);

        // First call for an unseeded symbol should start near the 100m default anchor.
        Assert.InRange(result["UNKNOWN_SYMBOL"].Price, 95m, 105m);
    }
}