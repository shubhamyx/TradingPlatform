using Microsoft.AspNetCore.SignalR;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Web.Hubs;

namespace TradingPlatform.Web.RealTime;

public class SignalRPriceBroadcaster : IPriceBroadcaster
{
    private readonly IHubContext<PriceHub> _hubContext;

    public SignalRPriceBroadcaster(IHubContext<PriceHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task BroadcastAsync(
        IReadOnlyDictionary<string, FeedTick> ticks,
        CancellationToken cancellationToken)
    {
        await _hubContext.Clients.All.SendAsync("ReceivePriceUpdate", ticks, cancellationToken);
    }
}