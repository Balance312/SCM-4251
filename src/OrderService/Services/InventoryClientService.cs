using SCM4251.Contracts;

namespace OrderService.Services;

public class InventoryClientService
{
    private readonly InventoryGrpc.InventoryGrpcClient _client;

    public InventoryClientService(
        InventoryGrpc.InventoryGrpcClient client)
    {
        _client = client;
    }

    public async Task<AvailabilityResponse> GetAvailabilityAsync(
        string resourceId)
    {
        return await _client.GetAvailabilityAsync(
            new AvailabilityRequest
            {
                ResourceId = resourceId
            });
    }

    public async Task<ReservationResponse> ReserveAsync(
        string transactionId,
        string resourceId,
        int quantity)
    {
        return await _client.ReserveAsync(
            new ReservationRequest
            {
                TransactionId = transactionId,
                ResourceId = resourceId,
                Quantity = quantity
            });
    }

    public async Task<ReservationResponse> AdjustReservationAsync(
        string transactionId,
        string resourceId,
        int quantity)
    {
        return await _client.AdjustReservationAsync(
            new ReservationRequest
            {
                TransactionId = transactionId,
                ResourceId = resourceId,
                Quantity = quantity
            });
    }

    public async Task<ReservationResponse> ReleaseAsync(
        string transactionId)
    {
        return await _client.ReleaseAsync(
            new ReservationRequest
            {
                TransactionId = transactionId
            });
    }

    public async Task<ResetResponse> ResetAsync()
    {
        return await _client.ResetAsync(new ResetRequest());
    }
}
