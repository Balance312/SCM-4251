using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Services;

namespace OrderService.Controllers;

[ApiController]
[Route("api/inventory-test")]
[Authorize(Roles = "admin")]
public class InventoryTestController : ControllerBase
{
    private readonly InventoryClientService _inventory;

    public InventoryTestController(InventoryClientService inventory) => _inventory = inventory;

    [HttpGet("{resourceId}")]
    public async Task<IActionResult> GetAvailability(string resourceId)
    {
        try { return Ok(await _inventory.GetAvailabilityAsync(resourceId)); }
        catch (Grpc.Core.RpcException ex) { return BadRequest(new { error = ex.Status.Detail }); }
    }

    [HttpPost("reserve")]
    public async Task<IActionResult> Reserve([FromQuery] string transactionId, [FromQuery] string resourceId, [FromQuery] int quantity)
        => Ok(await _inventory.ReserveAsync(transactionId, resourceId, quantity));

    [HttpPut("adjust")]
    public async Task<IActionResult> Adjust([FromQuery] string transactionId, [FromQuery] string resourceId, [FromQuery] int quantity)
        => Ok(await _inventory.AdjustReservationAsync(transactionId, resourceId, quantity));

    [HttpDelete("release/{transactionId}")]
    public async Task<IActionResult> Release(string transactionId) => Ok(await _inventory.ReleaseAsync(transactionId));

    [HttpPost("reset")]
    public async Task<IActionResult> Reset() => Ok(await _inventory.ResetAsync());
}
