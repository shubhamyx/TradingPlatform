using Microsoft.AspNetCore.SignalR;

namespace TradingPlatform.Web.Hubs
{
    public class PriceHub : Hub
    {
        public override Task OnConnectedAsync()
        {
            // log Context.ConnectionId, etc.
            return base.OnConnectedAsync();
        }

        public override Task OnDisconnectedAsync(Exception? exception)
        {
            return base.OnDisconnectedAsync(exception);
        }
    }
}
