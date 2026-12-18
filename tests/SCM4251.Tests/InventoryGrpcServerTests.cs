using Grpc.Core;
using InventoryService.Services;
using SCM4251.Contracts;

namespace SCM4251.Tests;

public sealed class InventoryGrpcServerTests
{
    private static readonly ServerCallContext Context = new TestServerCallContext();

    [Fact]
    public async Task ReserveAndAvailabilityUseTheRealGrpcServerState()
    {
        var server = new InventoryGrpcServer();
        await server.Reset(new ResetRequest(), Context);

        var reservation = await server.Reserve(new ReservationRequest
        {
            TransactionId = "REAL-R1",
            ResourceId = "4251-R1",
            Quantity = 5
        }, Context);
        var availability = await server.GetAvailability(new AvailabilityRequest
        {
            ResourceId = "4251-R1"
        }, Context);

        Assert.True(reservation.Success);
        Assert.Equal(4266, availability.RemainingCapacity);
    }

    [Fact]
    public async Task RejectedMinimumBoundaryLeavesRealInventoryUnchanged()
    {
        var server = new InventoryGrpcServer();
        await server.Reset(new ResetRequest(), Context);
        await server.Reserve(new ReservationRequest
        {
            TransactionId = "BOUNDARY-REAL",
            ResourceId = "4251-R1",
            Quantity = 4269
        }, Context);

        var rejected = await server.Reserve(new ReservationRequest
        {
            TransactionId = "BOUNDARY-REJECTED",
            ResourceId = "4251-R1",
            Quantity = 1
        }, Context);
        var availability = await server.GetAvailability(new AvailabilityRequest
        {
            ResourceId = "4251-R1"
        }, Context);

        Assert.False(rejected.Success);
        Assert.Equal(2, availability.RemainingCapacity);
    }

    [Fact]
    public async Task ResourceTwoAndThreeAllowZeroRemainingButNeverOversell()
    {
        var server = new InventoryGrpcServer();
        await server.Reset(new ResetRequest(), Context);

        var resourceTwo = await server.Reserve(new ReservationRequest
        {
            TransactionId = "REAL-R2",
            ResourceId = "4251-R2",
            Quantity = 4276
        }, Context);
        var resourceThree = await server.Reserve(new ReservationRequest
        {
            TransactionId = "REAL-R3",
            ResourceId = "4251-R3",
            Quantity = 4281
        }, Context);
        var oversell = await server.Reserve(new ReservationRequest
        {
            TransactionId = "REAL-R2-OVER",
            ResourceId = "4251-R2",
            Quantity = 1
        }, Context);

        Assert.True(resourceTwo.Success);
        Assert.True(resourceThree.Success);
        Assert.False(oversell.Success);
    }

    [Fact]
    public async Task DuplicateReleaseIsRejectedAndDoesNotChangeState()
    {
        var server = new InventoryGrpcServer();
        await server.Reset(new ResetRequest(), Context);
        await server.Reserve(new ReservationRequest
        {
            TransactionId = "RELEASE-REAL",
            ResourceId = "4251-R1",
            Quantity = 5
        }, Context);

        var first = await server.Release(new ReservationRequest
        {
            TransactionId = "RELEASE-REAL"
        }, Context);
        var second = await server.Release(new ReservationRequest
        {
            TransactionId = "RELEASE-REAL"
        }, Context);
        var availability = await server.GetAvailability(new AvailabilityRequest
        {
            ResourceId = "4251-R1"
        }, Context);

        Assert.True(first.Success);
        Assert.False(second.Success);
        Assert.Equal(4271, availability.RemainingCapacity);
    }

    private sealed class TestServerCallContext : ServerCallContext
    {
        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;
        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options) => null!;
        protected override string MethodCore => "test";
        protected override string HostCore => "localhost";
        protected override string PeerCore => "local";
        protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
        protected override Metadata RequestHeadersCore => new();
        protected override CancellationToken CancellationTokenCore => CancellationToken.None;
        protected override Metadata ResponseTrailersCore => new();
        protected override Status StatusCore { get; set; } = Status.DefaultSuccess;
        protected override WriteOptions? WriteOptionsCore { get; set; } = new WriteOptions();
        protected override AuthContext AuthContextCore => new(null, new Dictionary<string, List<AuthProperty>>());
    }
}
