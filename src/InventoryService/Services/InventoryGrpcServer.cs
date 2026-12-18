using Grpc.Core;
using SCM4251.Contracts;

namespace InventoryService.Services;

public class InventoryGrpcServer : InventoryGrpc.InventoryGrpcBase
{
    private static readonly object LockObject = new();

    private static readonly Dictionary<string, int> Capacities = new()
    {
        ["4251-R1"] = 4271,
        ["4251-R2"] = 4276,
        ["4251-R3"] = 4281
    };

    private static readonly Dictionary<string, ReservationData> Reservations = new();

    private record ReservationData(string ResourceId, int Quantity);

    private static int GetRemaining(string resourceId)
    {
        int reserved = Reservations.Values
            .Where(r => r.ResourceId == resourceId)
            .Sum(r => r.Quantity);

        return Capacities[resourceId] - reserved;
    }

    public override Task<AvailabilityResponse> GetAvailability(
        AvailabilityRequest request,
        ServerCallContext context)
    {
        lock (LockObject)
        {
            if (!Capacities.ContainsKey(request.ResourceId))
            {
                throw new RpcException(
                    new Status(StatusCode.InvalidArgument, "Invalid resource ID."));
            }

            return Task.FromResult(new AvailabilityResponse
            {
                ResourceId = request.ResourceId,
                TotalCapacity = Capacities[request.ResourceId],
                RemainingCapacity = GetRemaining(request.ResourceId)
            });
        }
    }

    public override Task<ReservationResponse> Reserve(
        ReservationRequest request,
        ServerCallContext context)
    {
        lock (LockObject)
        {
            if (string.IsNullOrWhiteSpace(request.TransactionId) ||
                string.IsNullOrWhiteSpace(request.ResourceId) ||
                request.Quantity <= 0)
            {
                return Task.FromResult(Reject(request, "Invalid reservation data."));
            }

            if (!Capacities.ContainsKey(request.ResourceId))
                return Task.FromResult(Reject(request, "Invalid resource ID."));

            if (Reservations.ContainsKey(request.TransactionId))
                return Task.FromResult(Reject(request, "Transaction already reserved."));

            int remaining = GetRemaining(request.ResourceId);

            var remainingAfterReservation = remaining - request.Quantity;
            if (remainingAfterReservation < 0 ||
                (request.ResourceId == "4251-R1" && remainingAfterReservation < 2))
                return Task.FromResult(Reject(request, "Insufficient available capacity."));

            Reservations[request.TransactionId] =
                new ReservationData(request.ResourceId, request.Quantity);

            return Task.FromResult(Success(
                request,
                "Reservation created successfully.",
                GetRemaining(request.ResourceId)));
        }
    }

    public override Task<ReservationResponse> AdjustReservation(
        ReservationRequest request,
        ServerCallContext context)
    {
        lock (LockObject)
        {
            if (string.IsNullOrWhiteSpace(request.TransactionId) ||
                string.IsNullOrWhiteSpace(request.ResourceId) ||
                request.Quantity <= 0)
            {
                return Task.FromResult(Reject(request, "Invalid adjustment data."));
            }

            if (!Capacities.ContainsKey(request.ResourceId))
                return Task.FromResult(Reject(request, "Invalid resource ID."));

            if (!Reservations.TryGetValue(request.TransactionId, out var oldReservation))
                return Task.FromResult(Reject(request, "Reservation not found."));

            int targetRemaining = GetRemaining(request.ResourceId);

            if (oldReservation.ResourceId == request.ResourceId)
                targetRemaining += oldReservation.Quantity;

            var remainingAfterAdjustment = targetRemaining - request.Quantity;
            if (remainingAfterAdjustment < 0 ||
                (request.ResourceId == "4251-R1" && remainingAfterAdjustment < 2))
                return Task.FromResult(Reject(request, "Insufficient available capacity."));

            Reservations[request.TransactionId] =
                new ReservationData(request.ResourceId, request.Quantity);

            return Task.FromResult(Success(
                request,
                "Reservation adjusted successfully.",
                GetRemaining(request.ResourceId)));
        }
    }

    public override Task<ReservationResponse> Release(
        ReservationRequest request,
        ServerCallContext context)
    {
        lock (LockObject)
        {
            if (string.IsNullOrWhiteSpace(request.TransactionId))
                return Task.FromResult(Reject(request, "Invalid transaction ID."));

            if (!Reservations.TryGetValue(request.TransactionId, out var reservation))
                return Task.FromResult(Reject(request, "Reservation not found or already released."));

            Reservations.Remove(request.TransactionId);

            return Task.FromResult(Success(
                request,
                "Reservation released successfully.",
                GetRemaining(reservation.ResourceId)));
        }
    }

    public override Task<ResetResponse> Reset(
        ResetRequest request,
        ServerCallContext context)
    {
        lock (LockObject)
        {
            Reservations.Clear();

            return Task.FromResult(new ResetResponse
            {
                Success = true,
                Message = "Inventory has been reset."
            });
        }
    }

    private static ReservationResponse Success(
        ReservationRequest request,
        string message,
        int remaining)
    {
        return new ReservationResponse
        {
            Success = true,
            Message = message,
            TransactionId = request.TransactionId,
            ResourceId = request.ResourceId,
            RemainingCapacity = remaining
        };
    }

    private static ReservationResponse Reject(
        ReservationRequest request,
        string message)
    {
        int remaining = Capacities.ContainsKey(request.ResourceId)
            ? GetRemaining(request.ResourceId)
            : 0;

        return new ReservationResponse
        {
            Success = false,
            Message = message,
            TransactionId = request.TransactionId,
            ResourceId = request.ResourceId,
            RemainingCapacity = remaining
        };
    }
}
