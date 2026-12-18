using Microsoft.AspNetCore.Mvc;
using OrderService.Services;

namespace OrderService.Controllers;

[ApiController]
[Route("api/inventory-test")]
public class InventoryTestController : ControllerBase
{
    private readonly InventoryClientService _inventory;

    public InventoryTestController(InventoryClientService inventory)
    {
        _inventory = inventory;
    }

    [HttpGet("{resourceId}")]
    public async Task<IActionResult> GetAvailability(string resourceId)
    {
        try
        {
            var result = await _inventory.GetAvailabilityAsync(resourceId);
            return Ok(result);
        }
        catch (Grpc.Core.RpcException ex)
        {
            return BadRequest(new { error = ex.Status.Detail });
        }
    }

    [HttpPost("reserve")]
    public async Task<IActionResult> Reserve(
        [FromQuery] string transactionId,
        [FromQuery] string resourceId,
        [FromQuery] int quantity)
    {
        var result = await _inventory.ReserveAsync(
            transactionId, resourceId, quantity);

        return Ok(result);
    }

    [HttpPut("adjust")]
    public async Task<IActionResult> Adjust(
        [FromQuery] string transactionId,
        [FromQuery] string resourceId,
        [FromQuery] int quantity)
    {
        var result = await _inventory.AdjustReservationAsync(
            transactionId, resourceId, quantity);

        return Ok(result);
    }

    [HttpDelete("release/{transactionId}")]
    public async Task<IActionResult> Release(string transactionId)
    {
        var result = await _inventory.ReleaseAsync(transactionId);
        return Ok(result);
    }

    [HttpPost("reset")]
    public async Task<IActionResult> Reset()
    {
        var result = await _inventory.ResetAsync();
        return Ok(result);
    }
}
