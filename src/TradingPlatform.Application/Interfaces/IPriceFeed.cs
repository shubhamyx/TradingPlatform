using System;
using System.Collections.Generic;
using System.Text;

namespace TradingPlatform.Application.Interfaces
{
    public interface IPriceFeed
    {
        Task<IReadOnlyDictionary<string, FeedTick>> GetLatestPricesAsync(IEnumerable<string> symbols,
            CancellationToken cancellationToken = default);
    }
}
