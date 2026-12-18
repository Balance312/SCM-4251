
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using OrderService.Models;

namespace OrderService.Services.WebSockets;

public class WebSocketNotificationService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
    private class ClientConnection
    {
        public WebSocket Socket { get; }

        public ConcurrentDictionary<string, byte> Subscriptions { get; } = new();

        public ClientConnection(WebSocket socket)
        {
            Socket = socket;
        }
    }

    private readonly ConcurrentDictionary<Guid, ClientConnection> _clients = new();
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public Guid AddClient(WebSocket socket)
    {
        var clientId = Guid.NewGuid();
        _clients.TryAdd(clientId, new ClientConnection(socket));
        return clientId;
    }

    public bool SubscribeClient(Guid clientId, string resourceId)
    {
        if (!_clients.TryGetValue(clientId, out var client))
            return false;

        client.Subscriptions.TryAdd(resourceId, 0);
        return true;
    }

    public void RemoveClient(Guid clientId)
    {
        _clients.TryRemove(clientId, out _);
    }

    public async Task SendClientMessageAsync(Guid clientId, object message)
    {
        if (!_clients.TryGetValue(clientId, out var client))
            return;

        var json = JsonSerializer.Serialize(message, JsonOptions);
        var bytes = Encoding.UTF8.GetBytes(json);

        await _sendLock.WaitAsync();

        try
        {
            if (client.Socket.State == WebSocketState.Open)
            {
                await client.Socket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public async Task BroadcastAsync(OrderNotification notification)
    {
        var message = JsonSerializer.Serialize(notification, JsonOptions);
        var bytes = Encoding.UTF8.GetBytes(message);

        await _sendLock.WaitAsync();

        try
        {
            foreach (var client in _clients.ToArray())
            {
                var connection = client.Value;

                if (connection.Socket.State != WebSocketState.Open)
                {
                    RemoveClient(client.Key);
                    continue;
                }

                if (!connection.Subscriptions.ContainsKey(notification.ResourceId))
                    continue;

                try
                {
                    await connection.Socket.SendAsync(
                        new ArraySegment<byte>(bytes),
                        WebSocketMessageType.Text,
                        true,
                        CancellationToken.None);
                }
                catch (WebSocketException)
                {
                    RemoveClient(client.Key);
                }
            }
        }
        finally
        {
            _sendLock.Release();
        }
    }
}
