using SingularityWorkshop.GameSystems.Railway;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Railway;

public sealed class RailwaySignalAspectDeriverTests
{
    [Fact]
    public void DeriveForRoute_ProceedRequiresEveryRouteBlockReservedToThisTrain()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology);
        var reservations = Reserve(topology, "train-1", topology.BlockIds);

        var result = RailwaySignalAspectDeriver.DeriveForRoute(
            topology, turnouts, "train-1",
            ["approach", "normal", "normal-exit"],
            reservations, []);

        Assert.True(result.Succeeded);
        Assert.True(result.CanProceed);
        Assert.All(result.Aspects, aspect => Assert.Equal(RailwaySignalAspect.Proceed, aspect.Aspect));
    }

    [Fact]
    public void DeriveForRoute_StopsWhenAnyRouteBlockIsUnreserved()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology);
        var reservations = Reserve(topology, "train-1", ["block-1", "block-2"]);

        var result = RailwaySignalAspectDeriver.DeriveForRoute(
            topology, turnouts, "train-1",
            ["approach", "normal", "normal-exit"],
            reservations, []);

        Assert.True(result.Succeeded);
        Assert.False(result.CanProceed);
        Assert.Contains(result.Aspects, aspect =>
            aspect.Aspect == RailwaySignalAspect.Stop
            && aspect.DiagnosticCode == "railway.signal.reservation.missing");
    }

    [Fact]
    public void DeriveForRoute_StopsWhenBlockIsOccupiedByAnotherTrain()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology);
        var reservations = Reserve(topology, "train-1", topology.BlockIds);

        var result = RailwaySignalAspectDeriver.DeriveForRoute(
            topology, turnouts, "train-1",
            ["approach", "normal", "normal-exit"],
            reservations, [new RailwayBlockOccupancy("block-2", "train-2")]);

        Assert.False(result.CanProceed);
        Assert.Contains(result.Aspects, aspect =>
            aspect.BlockId == "block-2"
            && aspect.Aspect == RailwaySignalAspect.Stop
            && aspect.DiagnosticCode == "railway.signal.block.occupied-by-another-train");
    }

    [Fact]
    public void DeriveForRoute_StopsWhenReservationBelongsToAnotherTrain()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology);
        var reservations = Reserve(topology, "train-2", ["block-1"]);

        var result = RailwaySignalAspectDeriver.DeriveForRoute(
            topology, turnouts, "train-1",
            ["approach", "normal", "normal-exit"],
            reservations, []);

        Assert.False(result.CanProceed);
        Assert.Contains(result.Aspects, aspect =>
            aspect.BlockId == "block-1"
            && aspect.DiagnosticCode == "railway.signal.reservation.owned-by-another-train");
    }

    [Fact]
    public void DeriveForRoute_RejectsDuplicateOccupancyEvidenceForOneBlock()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology);
        var reservations = Reserve(topology, "train-1", topology.BlockIds);

        var result = RailwaySignalAspectDeriver.DeriveForRoute(
            topology, turnouts, "train-1",
            ["approach", "normal", "normal-exit"],
            reservations,
            [
                new RailwayBlockOccupancy("block-1", "train-1"),
                new RailwayBlockOccupancy("block-1", "train-2")
            ]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.signal.occupancy.duplicate-block", result.DiagnosticCode);
    }

    [Fact]
    public void DeriveForRoute_RejectsOccupancyForUnknownBlock()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology);
        var reservations = Reserve(topology, "train-1", topology.BlockIds);

        var result = RailwaySignalAspectDeriver.DeriveForRoute(
            topology, turnouts, "train-1",
            ["approach", "normal", "normal-exit"],
            reservations, [new RailwayBlockOccupancy("unknown", "train-2")]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.signal.occupancy.block-unknown", result.DiagnosticCode);
    }

    [Fact]
    public void DeriveForRoute_RejectsRouteWhoseTurnoutIsNotAligned()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology);
        var reservations = Reserve(topology, "train-1", topology.BlockIds);

        var result = RailwaySignalAspectDeriver.DeriveForRoute(
            topology, turnouts, "train-1",
            ["approach", "diverging", "diverging-exit"],
            reservations, []);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.route.turnout.misaligned", result.DiagnosticCode);
    }

    private static RailwayBlockReservationState Reserve(
        TrackTopology topology,
        string trainId,
        IEnumerable<string> blockIds)
    {
        var state = RailwayBlockReservationState.Empty(topology.BlockIds);
        var result = state.TryReserve("reservation-" + trainId, trainId, topology.RevisionId, blockIds);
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
