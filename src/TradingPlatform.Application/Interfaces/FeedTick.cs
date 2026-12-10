using System;
using System.Collections.Generic;
using System.Text;

namespace TradingPlatform.Application.Interfaces
{
    public record FeedTick(string Symbol, decimal Price, DateTimeOffset Timestamp);
}
