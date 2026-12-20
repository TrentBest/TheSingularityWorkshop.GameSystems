using SingularityWorkshop.GameSystems.Railway;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Railway;

public sealed class TrackTopologyTests
{
    [Fact]
    public void ValidateRoute_AcceptsContinuousLoopRouteAcrossTrackSegments()
    {
        var topology = CreateLoopTopology();

        var result = topology.ValidateRoute(["main-1", "main-2", "main-3", "main-4"]);

        Assert.True(result.Succeeded);
        Assert.Null(result.DiagnosticCode);
        Assert.Equal("table-r1", result.TopologyRevisionId);
        Assert.Equal(4, result.Segments.Count);
    }

    [Fact]
    public void ValidateRoute_AcceptsAContinuousRouteWhenOneSegmentIsTraversedInReverse()
    {
        var topology = new TrackTopology("table-r1",
        [
            new TrackSegment("approach", "a", "b", "block-1"),
            new TrackSegment("reverse-siding", "c", "b", "block-2")
        ]);

        var result = topology.ValidateRoute(["approach", "reverse-siding"]);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void ValidateRoute_RejectsDisconnectedSegments()
    {
        var topology = new TrackTopology("table-r1",
        [
            new TrackSegment("first", "a", "b", "block-1"),
            new TrackSegment("second", "x", "y", "block-2")
        ]);

        var result = topology.ValidateRoute(["first", "second"]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.route.disconnected", result.DiagnosticCode);
    }

    [Fact]
    public void ValidateRoute_RejectsUnknownSegment()
    {
        var result = CreateLoopTopology().ValidateRoute(["main-1", "missing"]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.route.segment-not-found", result.DiagnosticCode);
    }

    [Fact]
    public void Constructor_RejectsDuplicateSegmentIdentity()
    {
        var segments = new[]
        {
            new TrackSegment("same", "a", "b", "block-1"),
            new TrackSegment("same", "b", "c", "block-2")
        };

        Assert.Throws<ArgumentException>(() => new TrackTopology("table-r1", segments));
    }

    private static TrackTopology CreateLoopTopology() =>
        new("table-r1",
        [
            new TrackSegment("main-1", "a", "b", "block-1"),
            new TrackSegment("main-2", "b", "c", "block-2"),
            new TrackSegment("main-3", "c", "d", "block-1"),
            new TrackSegment("main-4", "d", "a", "block-2")
        ]);
}

public sealed class RailwayBlockReservationStateTests
{
    [Fact]
    public void TryReserve_AcceptsAReservationAndReturnsANewSnapshot()
    {
        var original = RailwayBlockReservationState.Empty(["block-1", "block-2"]);

        var result = original.TryReserve("reservation-1", "train-1", "table-r1", ["block-1", "block-2"]);

        Assert.True(result.Succeeded);
        Assert.Null(result.DiagnosticCode);
        Assert.Empty(original.Reservations);
        Assert.Single(result.State.Reservations);
        Assert.Equal("train-1", result.Reservation!.TrainId);
    }

    [Fact]
    public void TryReserve_RejectsConflictingBlocksWithoutChangingOriginalSnapshot()
    {
        var original = RailwayBlockReservationState.Empty(["block-1", "block-2"])
            .TryReserve("reservation-1", "train-1", "table-r1", ["block-1"]).State;

        var result = original.TryReserve("reservation-2", "train-2", "table-r1", ["block-1", "block-2"]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.route.block-conflict", result.DiagnosticCode);
        Assert.Same(original, result.State);
        Assert.Single(original.Reservations);
    }

    [Fact]
    public void TryReserve_RejectsUnknownBlock()
    {
        var original = RailwayBlockReservationState.Empty(["block-1"]);

        var result = original.TryReserve("reservation-1", "train-1", "table-r1", ["block-missing"]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.reservation.block.unknown", result.DiagnosticCode);
        Assert.Same(original, result.State);
    }

    [Fact]
    public void TryReserve_RejectsDuplicateBlockInOneReservation()
    {
        var original = RailwayBlockReservationState.Empty(["block-1"]);

        var result = original.TryReserve("reservation-1", "train-1", "table-r1", ["block-1", "block-1"]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.reservation.blocks.invalid", result.DiagnosticCode);
    }

    [Fact]
    public void TryRelease_FreesReservedBlocksInANewSnapshot()
    {
        var original = RailwayBlockReservationState.Empty(["block-1"])
            .TryReserve("reservation-1", "train-1", "table-r1", ["block-1"]).State;

        var released = original.TryRelease("reservation-1");
        var second = released.State.TryReserve("reservation-2", "train-2", "table-r1", ["block-1"]);

        Assert.True(released.Succeeded);
        Assert.Empty(released.State.Reservations);
        Assert.Single(original.Reservations);
        Assert.True(second.Succeeded);
    }
}
