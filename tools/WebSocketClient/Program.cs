using System.Net.WebSockets;
using System.Text;

var token = args.Length > 0 ? args[0] : "NONE";
var baseUrl = args.Length > 1 ? args[1].TrimEnd('/') : "ws://localhost:5186";
var resourceId = args.Length > 2 ? args[2] : "4251-R1";
var uri = token == "NONE"
    ? new Uri($"{baseUrl}/ws/orders")
    : new Uri($"{baseUrl}/ws/orders?access_token={Uri.EscapeDataString(token)}");
using var socket = new ClientWebSocket();
await socket.ConnectAsync(uri, CancellationToken.None);
var subscription = Encoding.UTF8.GetBytes($"{{\"action\":\"subscribe\",\"resourceId\":\"{resourceId}\"}}");
await socket.SendAsync(subscription, WebSocketMessageType.Text, true, CancellationToken.None);
Console.WriteLine("Subscribed. Waiting for ACK and order events...");
var buffer = new byte[4096];
while (socket.State == WebSocketState.Open)
{
    var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
    Console.WriteLine(Encoding.UTF8.GetString(buffer, 0, result.Count));
    if (result.MessageType == WebSocketMessageType.Close) break;
}
