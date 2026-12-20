using SingularityWorkshop.GameSystems.Railway;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Railway;

public sealed class RailwayTurnoutStateTests
{
    [Fact]
    public void Create_RejectsTurnoutSegmentThatDoesNotMeetItsSwitchNode()
    {
        var topology = CreateTopology();
        var definition = new RailwayTurnoutDefinition(
            "turnout-1", "switch", "approach", "normal", "missing-node-segment");

        Assert.Throws<ArgumentException>(() =>
            RailwayTurnoutState.Create(topology, [definition]));
    }

    [Fact]
    public void TrySetPosition_ReturnsNewImmutableSnapshot()
    {
        var original = CreateTurnouts();

        var changed = original.TrySetPosition("turnout-1", RailwayTurnoutPosition.Diverging);

        Assert.True(changed.Succeeded);
        Assert.NotSame(original, changed.State);
        Assert.Equal(RailwayTurnoutPosition.Normal, original.Positions["turnout-1"]);
        Assert.Equal(RailwayTurnoutPosition.Diverging, changed.State.Positions["turnout-1"]);
    }

    [Fact]
    public void TrySetPosition_RejectsUnknownTurnoutWithoutChangingSnapshot()
    {
        var original = CreateTurnouts();

        var changed = original.TrySetPosition("missing", RailwayTurnoutPosition.Diverging);

        Assert.False(changed.Succeeded);
        Assert.Equal("railway.turnout.not-found", changed.DiagnosticCode);
        Assert.Same(original, changed.State);
    }

    [Fact]
    public void ValidateRoute_AcceptsNormalBranchWhenNormalPositionIsDeclared()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology);

        var result = RailwayRouteInterlocking.ValidateRoute(
            topology, turnouts, ["approach", "normal", "normal-exit"]);

        Assert.True(result.Succeeded);
        Assert.Null(result.DiagnosticCode);
        Assert.NotNull(result.Route);
    }

    [Fact]
    public void ValidateRoute_RejectsDivergingBranchWhenNormalPositionIsDeclared()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology);

        var result = RailwayRouteInterlocking.ValidateRoute(
            topology, turnouts, ["approach", "diverging", "diverging-exit"]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.route.turnout.misaligned", result.DiagnosticCode);
    }

    [Fact]
    public void ValidateRoute_AcceptsDivergingBranchAfterPositionProposalIsAdopted()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology)
            .TrySetPosition("turnout-1", RailwayTurnoutPosition.Diverging).State;

        var result = RailwayRouteInterlocking.ValidateRoute(
            topology, turnouts, ["approach", "diverging", "diverging-exit"]);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void ValidateRoute_RejectsRouteThatCrossesBetweenTheTwoBranches()
    {
        var topology = CreateTopology();
        var turnouts = CreateTurnouts(topology);

        var result = RailwayRouteInterlocking.ValidateRoute(
            topology, turnouts, ["normal", "diverging"]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.route.turnout.misaligned", result.DiagnosticCode);
    }

    [Fact]
    public void ValidateRoute_RejectsTurnoutStateFromAnotherTopologyRevision()
    {
        var topology = CreateTopology();
        var otherRevision = new TrackTopology("table-r2", topology.Segments);
        var turnouts = CreateTurnouts(topology);

        var result = RailwayRouteInterlocking.ValidateRoute(
            otherRevision, turnouts, ["approach", "normal", "normal-exit"]);

        Assert.False(result.Succeeded);
        Assert.Equal("railway.turnout.topology-revision-mismatch", result.DiagnosticCode);
    }

    private static RailwayTurnoutState CreateTurnouts(TrackTopology? topology = null)
    {
        topology ??= CreateTopology();
        return RailwayTurnoutState.Create(
            topology,
            [new RailwayTurnoutDefinition(
                "turnout-1", "switch", "approach", "normal", "diverging")]);
    }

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
