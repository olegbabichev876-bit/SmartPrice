using Microsoft.AspNetCore.SignalR;

namespace SmartPrice.Api.Hubs;

public sealed class PriceHub : Hub
{
    public async Task SubscribeToItem(int itemId) =>
        await Groups.AddToGroupAsync(Context.ConnectionId, $"item-{itemId}");

    public async Task UnsubscribeFromItem(int itemId) =>
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"item-{itemId}");

    public override async Task OnConnectedAsync() => await base.OnConnectedAsync();

    public override async Task OnDisconnectedAsync(Exception? exception) =>
        await base.OnDisconnectedAsync(exception);
}
