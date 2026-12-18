using System.Net.WebSockets;
using System.Text;

var token = args.Length > 0 ? args[0] : throw new ArgumentException("Pass a JWT token.");
var uri = new Uri($"ws://localhost:5186/ws/orders?access_token={Uri.EscapeDataString(token)}");
using var socket = new ClientWebSocket();
await socket.ConnectAsync(uri, CancellationToken.None);
var subscription = Encoding.UTF8.GetBytes("{\"action\":\"subscribe\",\"resourceId\":\"4251-R1\"}");
await socket.SendAsync(subscription, WebSocketMessageType.Text, true, CancellationToken.None);
Console.WriteLine("Subscribed. Waiting for ACK and order events...");
var buffer = new byte[4096];
while (socket.State == WebSocketState.Open)
{
    var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
    Console.WriteLine(Encoding.UTF8.GetString(buffer, 0, result.Count));
    if (result.MessageType == WebSocketMessageType.Close) break;
}
