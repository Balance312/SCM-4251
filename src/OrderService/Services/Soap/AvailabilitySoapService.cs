
using System.ServiceModel;
using OrderService.Contracts;
using OrderService.Services;

namespace OrderService.Services.Soap;

public class AvailabilitySoapService : IAvailabilitySoapService
{
    private readonly InventoryClientService _inventoryClient;

    public AvailabilitySoapService(
        InventoryClientService inventoryClient)
    {
        _inventoryClient = inventoryClient;
    }

    public async Task<AvailabilitySoapResponse> GetAvailabilityAsync(
        AvailabilitySoapRequest request)
    {
        var resourceId = request?.ResourceId;

        // Validate the resource ID before calling Inventory.
        if (string.IsNullOrWhiteSpace(resourceId) ||
            !System.Text.RegularExpressions.Regex.IsMatch(
                resourceId,
                @"^4251-R[1-3]$"))
        {
            throw new FaultException("Invalid resource ID");
        }

        try
        {
            // Retrieve availability through the internal gRPC client.
            var result = await _inventoryClient.GetAvailabilityAsync(
                resourceId);

            return new AvailabilitySoapResponse
            {
                ResourceId = result.ResourceId,
                TotalCapacity = result.TotalCapacity,
                RemainingCapacity = result.RemainingCapacity
            };
        }
        catch (Grpc.Core.RpcException)
        {
            throw new FaultException(
                "Inventory service is unavailable");
        }
    }
}
