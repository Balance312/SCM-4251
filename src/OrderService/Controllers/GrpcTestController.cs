using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCM4251.Contracts;

namespace OrderService.Controllers;

[ApiController]
[Route("api/grpc-test")]
[Authorize(Roles = "admin")]
public class GrpcTestController : ControllerBase
{
    private readonly InventoryGrpc.InventoryGrpcClient _inventoryClient;

    public GrpcTestController(
        InventoryGrpc.InventoryGrpcClient inventoryClient)
    {
        _inventoryClient = inventoryClient;
    }

    [HttpGet("availability/{resourceId}")]
    public async Task<IActionResult> GetAvailability(string resourceId)
    {
        try
        {
            var response = await _inventoryClient.GetAvailabilityAsync(
                new AvailabilityRequest
                {
                    ResourceId = resourceId
                });

            return Ok(new
            {
                response.ResourceId,
                response.TotalCapacity,
                response.RemainingCapacity
            });
        }
        catch (RpcException ex)
        {
            return BadRequest(new
            {
                Error = ex.Status.Detail,
                Code = ex.StatusCode.ToString()
            });
        }
    }
}
