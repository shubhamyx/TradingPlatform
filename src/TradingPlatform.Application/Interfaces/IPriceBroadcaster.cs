using System;
using System.Collections.Generic;
using System.Text;

namespace TradingPlatform.Application.Interfaces
{
    public interface IPriceBroadcaster
    {
        Task BroadcastAsync(IReadOnlyDictionary<string, FeedTick> ticks, CancellationToken cancellationToken);
    }
}
