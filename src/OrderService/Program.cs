
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Builder;
using OrderService.Contracts;
using OrderService.Services;
using OrderService.Services.Soap;
using OrderService.Services.WebSockets;
using SCM4251.Contracts;
using SoapCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var jwtKey = Environment.GetEnvironmentVariable("SCM4251_JWT_KEY")
    ?? throw new InvalidOperationException("SCM4251_JWT_KEY is missing from runtime configuration.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("SCM4251_JWT_KEY must be at least 32 UTF-8 bytes.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "scm-4251";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "scm-4251-client";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"].FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(token) && context.HttpContext.WebSockets.IsWebSocketRequest)
                    context.Token = token;
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddSoapCore();
builder.Services.AddScoped<IAvailabilitySoapService, AvailabilitySoapService>();

builder.Services.AddSingleton<WebSocketNotificationService>();

var inventoryAddress = builder.Configuration["Services:InventoryGrpc"]
    ?? throw new InvalidOperationException(
        "Inventory gRPC address is missing from configuration.");

builder.Services.AddGrpcClient<InventoryGrpc.InventoryGrpcClient>(options =>
{
    options.Address = new Uri(inventoryAddress);
});

builder.Services.AddScoped<InventoryClientService>();

var app = builder.Build();

app.UseWebSockets();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    service = "OrderService",
    assignment = 4251,
    status = "running",
    endpoints = new[] { "/api/orders", "/AvailabilityService.svc", "/ws/orders" }
}));
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

((IApplicationBuilder)app).UseSoapEndpoint<IAvailabilitySoapService>(
    "/AvailabilityService.svc",
    new SoapEncoderOptions(),
    SoapSerializer.DataContractSerializer);

app.MapGet("/ws/orders", async (
    HttpContext context,
    WebSocketNotificationService notifications) =>
{
    if (!(context.User.Identity?.IsAuthenticated ?? false))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    var clientId = notifications.AddClient(socket);

    var buffer = new byte[4096];

    try
    {
        while (socket.State == WebSocketState.Open)
        {
            using var messageStream = new MemoryStream();
            WebSocketReceiveResult result;

            do
            {
                result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    context.RequestAborted);

                if (result.MessageType == WebSocketMessageType.Close)
                    break;

                if (result.MessageType != WebSocketMessageType.Text)
                {
                    await notifications.SendClientMessageAsync(clientId, new
                    {
                        type = "Error",
                        message = "Only text messages are supported."
                    });

                    break;
                }

                messageStream.Write(buffer, 0, result.Count);

                if (messageStream.Length > 4096)
                    throw new InvalidOperationException("Message is too large.");

            } while (!result.EndOfMessage);

            if (result.MessageType == WebSocketMessageType.Close)
                break;

            var message = Encoding.UTF8.GetString(messageStream.ToArray());

            try
            {
                using var document = JsonDocument.Parse(message);
                var root = document.RootElement;

                var action = root.TryGetProperty("action", out var actionElement)
                    ? actionElement.GetString()
                    : null;

                var resourceId = root.TryGetProperty("resourceId", out var resourceElement)
                    ? resourceElement.GetString()
                    : null;

                if (action != "subscribe" ||
                    string.IsNullOrWhiteSpace(resourceId))
                {
                    await notifications.SendClientMessageAsync(clientId, new
                    {
                        type = "Error",
                        message = "Invalid subscription request."
                    });

                    continue;
                }

                var validResourceIds = new[]
                {
                    "4251-R1",
                    "4251-R2",
                    "4251-R3"
                };

                if (!validResourceIds.Contains(resourceId))
                {
                    await notifications.SendClientMessageAsync(clientId, new
                    {
                        type = "Error",
                        message = "Unknown resource ID."
                    });

                    continue;
                }

                notifications.SubscribeClient(clientId, resourceId);

                await notifications.SendClientMessageAsync(clientId, new
                {
                    type = "ACK",
                    action = "subscribe",
                    resourceId,
                    message = "Subscription successful."
                });
            }
            catch (JsonException)
            {
                await notifications.SendClientMessageAsync(clientId, new
                {
                    type = "Error",
                    message = "Invalid JSON message."
                });
            }
        }
    }
    catch (WebSocketException)
    {
    }
    catch (OperationCanceledException)
    {
    }
    finally
    {
        notifications.RemoveClient(clientId);

        if (socket.State == WebSocketState.Open ||
            socket.State == WebSocketState.CloseReceived)
        {
            await socket.CloseAsync(
                WebSocketCloseStatus.NormalClosure,
                "Connection closed",
                CancellationToken.None);
        }
    }
});

app.Run();
