using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using System.Text.Json;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Domain.Entities;
using TradingPlatform.Infrastructure.Persistence;

namespace TradingPlatform.Infrastructure.PriceFeed;

public class PriceIngestionHostedService : BackgroundService
{
    private readonly IPriceFeed _priceFeed;
    private readonly IPriceBroadcaster _broadcaster;
    private readonly IConnectionMultiplexer _redis;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PriceIngestionHostedService> _logger;
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(5);

    private Dictionary<string, Guid> _symbolToInstrumentId = new();

    public PriceIngestionHostedService(
        IPriceFeed priceFeed,
        IPriceBroadcaster broadcaster,
        IConnectionMultiplexer redis,
        IServiceScopeFactory scopeFactory,
        ILogger<PriceIngestionHostedService> logger)
    {
        _priceFeed = priceFeed;
        _broadcaster = broadcaster;
        _redis = redis;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await LoadSymbolMapAsync(stoppingToken);

        using var timer = new PeriodicTimer(_pollInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await IngestOnceAsync(stoppingToken);
        }
    }

    private async Task LoadSymbolMapAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingPlatformDbContext>();

        _symbolToInstrumentId = await db.Instruments
            .ToDictionaryAsync(i => i.Ticker, i => i.Id, ct);
    }

    private async Task IngestOnceAsync(CancellationToken ct)
    {
        var symbols = _symbolToInstrumentId.Keys;
        var ticks = await _priceFeed.GetLatestPricesAsync(symbols, ct);

        var persistTask = PersistTicksAsync(ticks, ct);
        var cacheTask = CacheTicksAsync(ticks);
        var broadcastTask = _broadcaster.BroadcastAsync(ticks, ct);

        await Task.WhenAll(persistTask, cacheTask, broadcastTask);
    }

    private async Task PersistTicksAsync(IReadOnlyDictionary<string, FeedTick> ticks, CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TradingPlatformDbContext>();

            foreach (var (symbol, tick) in ticks)
            {
                if (!_symbolToInstrumentId.TryGetValue(symbol, out var instrumentId))
                    continue;

                db.PriceTicks.Add(new PriceTick(instrumentId, tick.Price, tick.Timestamp.UtcDateTime));
            }

            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist price ticks; will retry next cycle.");
        }
    }

    private async Task CacheTicksAsync(IReadOnlyDictionary<string, FeedTick> ticks)
    {
        try
        {
            var redisDb = _redis.GetDatabase();

            foreach (var (symbol, tick) in ticks)
            {
                var json = JsonSerializer.Serialize(tick);
                await redisDb.StringSetAsync($"price:{symbol}", json);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cache price ticks in Redis; will retry next cycle.");
        }
    }
}