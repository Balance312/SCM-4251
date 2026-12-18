
using System.Collections.Concurrent;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using OrderService.Models;
using OrderService.Services;
using OrderService.Services.WebSockets;

namespace OrderService.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private static readonly ConcurrentDictionary<string, Order> Orders =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly InventoryClientService _inventory;
    private readonly WebSocketNotificationService _notifications;

    public OrdersController(
        InventoryClientService inventory,
        WebSocketNotificationService notifications)
    {
        _inventory = inventory;
        _notifications = notifications;
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderRequest request)
    {
        if (Orders.ContainsKey(request.TransactionId))
            return Conflict(new { message = "Transaction already exists." });

        try
        {
            var result = await _inventory.ReserveAsync(
                request.TransactionId,
                request.ResourceId,
                request.Quantity);

            if (!result.Success)
                return Conflict(new { message = result.Message });

            var now = DateTime.UtcNow;

            var order = new Order
            {
                TransactionId = request.TransactionId,
                ResourceId = request.ResourceId,
                Quantity = request.Quantity,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            if (!Orders.TryAdd(order.TransactionId, order))
            {
                await _inventory.ReleaseAsync(order.TransactionId);
                return Conflict(new { message = "Transaction already exists." });
            }

            await _notifications.BroadcastAsync(new OrderNotification
            {
                EventType = "OrderCreated",
                TransactionId = order.TransactionId,
                ResourceId = order.ResourceId,
                Quantity = order.Quantity,
                RemainingCapacity = result.RemainingCapacity,
                TimestampUtc = DateTime.UtcNow
            });

            return CreatedAtAction(
                nameof(GetById),
                new { id = order.TransactionId },
                order);
        }
        catch (RpcException)
        {
            return StatusCode(503, new {
                message = "Inventory service is unavailable."
            });
        }
    }

    [HttpGet("{id}")]
    public IActionResult GetById(string id)
    {
        if (!Orders.TryGetValue(id, out var order))
            return NotFound(new { message = "Order not found." });

        return Ok(order);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Update(
        string id, UpdateOrderRequest request)
    {
        if (!Orders.TryGetValue(id, out var order))
            return NotFound(new { message = "Order not found." });

        try
        {
            var result = await _inventory.AdjustReservationAsync(
                id,
                request.ResourceId,
                request.Quantity);

            if (!result.Success)
                return Conflict(new { message = result.Message });

            order.ResourceId = request.ResourceId;
            order.Quantity = request.Quantity;
            order.UpdatedAtUtc = DateTime.UtcNow;

            await _notifications.BroadcastAsync(new OrderNotification
            {
                EventType = "OrderUpdated",
                TransactionId = order.TransactionId,
                ResourceId = order.ResourceId,
                Quantity = order.Quantity,
                RemainingCapacity = result.RemainingCapacity,
                TimestampUtc = DateTime.UtcNow
            });

            return Ok(order);
        }
        catch (RpcException)
        {
            return StatusCode(503, new {
                message = "Inventory service is unavailable."
            });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> Delete(string id)
    {
        if (!Orders.TryGetValue(id, out var order))
            return NotFound(new { message = "Order not found." });

        try
        {
            var result = await _inventory.ReleaseAsync(id);

            if (!result.Success)
                return Conflict(new { message = result.Message });

            Orders.TryRemove(id, out _);

            await _notifications.BroadcastAsync(new OrderNotification
            {
                EventType = "OrderDeleted",
                TransactionId = order.TransactionId,
                ResourceId = order.ResourceId,
                Quantity = order.Quantity,
                RemainingCapacity = result.RemainingCapacity,
                TimestampUtc = DateTime.UtcNow
            });

            return NoContent();
        }
        catch (RpcException)
        {
            return StatusCode(503, new {
                message = "Inventory service is unavailable."
            });
        }
    }
}
