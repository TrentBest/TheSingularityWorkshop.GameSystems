using SingularityWorkshop.GameSystems.Railway;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Railway;

public sealed class RailwayDispatchClearanceTests
{
    [Fact]
    public void TryIssue_IssuesImmutableClearanceForReservedInterlockedRoute()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology);
        var reservations = Reserve(topology, "train-1", "dispatch-1", topology.BlockIds);

        var result = RailwayDispatchClearance.TryIssue(
            "clearance-1", topology, turnouts, "train-1",
            ["approach", "normal", "normal-exit"],
            "dispatch-1", reservations, []);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Clearance);
        Assert.Equal("train-1", result.Clearance.TrainId);
        Assert.Equal("table-r1", result.Clearance.TopologyRevisionId);
        Assert.Equal("dispatch-1", result.Clearance.ReservationId);
        Assert.Equal(["approach", "normal", "normal-exit"], result.Clearance.SegmentIds);
        Assert.Equal(["block-1", "block-2", "block-4"], result.Clearance.BlockIds);
    }

    [Fact]
    public void TryIssue_RejectsReservationOwnedByAnotherTrain()
    {
        var topology = CreateTopology();
        var result = RailwayDispatchClearance.TryIssue(
            "clearance-1", topology, CreateTurnouts(topology), "train-1",
            ["approach", "normal", "normal-exit"],
            "dispatch-2", Reserve(topology, "train-2", "dispatch-2", topology.BlockIds), []);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.dispatch.reservation.owned-by-another-train", result.DiagnosticCode);
        Assert.Null(result.Clearance);
    }

    [Fact]
    public void TryIssue_RejectsReservationThatDoesNotCoverEveryRouteBlock()
    {
        var topology = CreateTopology();
        var result = RailwayDispatchClearance.TryIssue(
            "clearance-1", topology, CreateTurnouts(topology), "train-1",
            ["approach", "normal", "normal-exit"],
            "dispatch-1", Reserve(topology, "train-1", "dispatch-1", ["block-1", "block-2"]), []);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.dispatch.reservation.route-not-covered", result.DiagnosticCode);
    }

    [Fact]
    public void TryIssue_RejectsWhenAnotherTrainOccupiesARouteBlock()
    {
        var topology = CreateTopology();
        var result = RailwayDispatchClearance.TryIssue(
            "clearance-1", topology, CreateTurnouts(topology), "train-1",
            ["approach", "normal", "normal-exit"],
            "dispatch-1", Reserve(topology, "train-1", "dispatch-1", topology.BlockIds),
            [new RailwayBlockOccupancy("block-2", "train-2")]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.signal.block.occupied-by-another-train", result.DiagnosticCode);
    }

    [Fact]
    public void TryIssue_RejectsRouteUsingMisalignedTurnout()
    {
        var topology = CreateTopology();
        var result = RailwayDispatchClearance.TryIssue(
            "clearance-1", topology, CreateTurnouts(topology), "train-1",
            ["approach", "diverging", "diverging-exit"],
            "dispatch-1", Reserve(topology, "train-1", "dispatch-1", topology.BlockIds), []);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.route.turnout.misaligned", result.DiagnosticCode);
    }

    private static RailwayBlockReservationState Reserve(
        TrackTopology topology, string trainId, string reservationId, IEnumerable<string> blocks)
    {
        var state = RailwayBlockReservationState.Empty(topology.BlockIds);
        var result = state.TryReserve(reservationId, trainId, topology.RevisionId, blocks);
        Assert.True(result.Succeeded);
        return result.State;
    }

    private static RailwayTurnoutState CreateTurnouts(TrackTopology topology) =>
        RailwayTurnoutState.Create(
            topology,
            [new RailwayTurnoutDefinition("turnout-1", "switch", "approach", "normal", "diverging")]);

    private static TrackTopology CreateTopology() =>
        new("table-r1",
        [
            new TrackSegment("approach", "west", "switch", "block-1"),
            new TrackSegment("normal", "switch", "north", "block-2"),
            new TrackSegment("diverging", "switch", "south", "block-3"),
            new TrackSegment("normal-exit", "north", "yard", "block-4"),
            new TrackSegment("diverging-exit", "south", "yard", "block-5")
        ]);
}
