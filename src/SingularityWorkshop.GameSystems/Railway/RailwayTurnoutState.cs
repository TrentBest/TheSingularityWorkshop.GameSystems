using System.Collections.ObjectModel;

namespace SingularityWorkshop.GameSystems.Railway;

public enum RailwayTurnoutPosition
{
    Normal,
    Diverging
}

/// <summary>
/// Describes one three-leg turnout in a track-topology revision. Segment identities
/// refer to the common approach and the two selectable routes at NodeId.
/// </summary>
public sealed record RailwayTurnoutDefinition
{
    public RailwayTurnoutDefinition(
        string id,
        string nodeId,
        string commonSegmentId,
        string normalSegmentId,
        string divergingSegmentId)
    {
        Id = RequireIdentifier(id, nameof(id));
        NodeId = RequireIdentifier(nodeId, nameof(nodeId));
        CommonSegmentId = RequireIdentifier(commonSegmentId, nameof(commonSegmentId));
        NormalSegmentId = RequireIdentifier(normalSegmentId, nameof(normalSegmentId));
        DivergingSegmentId = RequireIdentifier(divergingSegmentId, nameof(divergingSegmentId));

        if (new[] { CommonSegmentId, NormalSegmentId, DivergingSegmentId }
            .Distinct(StringComparer.Ordinal).Count() != 3)
        {
            throw new ArgumentException("A turnout must reference three distinct track segments.");
        }
    }

    public string Id { get; }
    public string NodeId { get; }
    public string CommonSegmentId { get; }
    public string NormalSegmentId { get; }
    public string DivergingSegmentId { get; }

    private static string RequireIdentifier(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || !string.Equals(value, value.Trim(), StringComparison.Ordinal))
            throw new ArgumentException("Identifiers must be non-empty and normalized.", parameterName);
        return value;
    }
}

/// <summary>
/// Immutable turnout-position snapshot bound to one exact topology revision.
/// It records commanded/declared alignment only; it does not claim that a motor,
/// linkage, point blade, or physical switch has moved or reached that position.
/// </summary>
public sealed class RailwayTurnoutState
{
    private readonly ReadOnlyCollection<RailwayTurnoutDefinition> _definitions;
    private readonly ReadOnlyDictionary<string, RailwayTurnoutPosition> _positions;
    private readonly Dictionary<string, RailwayTurnoutDefinition> _byId;
    private readonly Dictionary<string, RailwayTurnoutDefinition> _byNode;

    private RailwayTurnoutState(
        string topologyRevisionId,
        IEnumerable<RailwayTurnoutDefinition> definitions,
        IReadOnlyDictionary<string, RailwayTurnoutPosition> positions)
    {
        TopologyRevisionId = topologyRevisionId;
        var snapshot = definitions.ToArray();
        _definitions = Array.AsReadOnly(snapshot);
        _positions = new ReadOnlyDictionary<string, RailwayTurnoutPosition>(
            positions.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal));
        _byId = snapshot.ToDictionary(item => item.Id, StringComparer.Ordinal);
        _byNode = snapshot.ToDictionary(item => item.NodeId, StringComparer.Ordinal);
    }

    public string TopologyRevisionId { get; }
    public IReadOnlyList<RailwayTurnoutDefinition> Definitions => _definitions;
    public IReadOnlyDictionary<string, RailwayTurnoutPosition> Positions => _positions;

    public static RailwayTurnoutState Create(
        TrackTopology topology,
        IEnumerable<RailwayTurnoutDefinition> definitions,
        RailwayTurnoutPosition initialPosition = RailwayTurnoutPosition.Normal)
    {
        ArgumentNullException.ThrowIfNull(topology);
        ArgumentNullException.ThrowIfNull(definitions);
        if (!Enum.IsDefined(initialPosition))
            throw new ArgumentOutOfRangeException(nameof(initialPosition));

        var snapshot = definitions.ToArray();
        if (snapshot.Any(item => item is null))
            throw new ArgumentException("Turnout definitions cannot contain null entries.", nameof(definitions));
        if (snapshot.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != snapshot.Length)
            throw new ArgumentException("Turnout identities must be unique.", nameof(definitions));
        if (snapshot.Select(item => item.NodeId).Distinct(StringComparer.Ordinal).Count() != snapshot.Length)
            throw new ArgumentException("Only one turnout may control a topology node.", nameof(definitions));

        var segments = topology.Segments.ToDictionary(item => item.Id, StringComparer.Ordinal);
        foreach (var turnout in snapshot)
        {
            foreach (var segmentId in new[]
                     {
                         turnout.CommonSegmentId,
                         turnout.NormalSegmentId,
                         turnout.DivergingSegmentId
                     })
            {
                if (!segments.TryGetValue(segmentId, out var segment))
                    throw new ArgumentException($"Turnout '{turnout.Id}' references unknown segment '{segmentId}'.", nameof(definitions));
                if (!string.Equals(segment.StartNodeId, turnout.NodeId, StringComparison.Ordinal)
                    && !string.Equals(segment.EndNodeId, turnout.NodeId, StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        $"Turnout segment '{segmentId}' does not meet node '{turnout.NodeId}'.",
                        nameof(definitions));
                }
            }
        }

        return new RailwayTurnoutState(
            topology.RevisionId,
            snapshot,
            snapshot.ToDictionary(item => item.Id, _ => initialPosition, StringComparer.Ordinal));
    }

    public bool TryGetPosition(string turnoutId, out RailwayTurnoutPosition position) =>
        _positions.TryGetValue(turnoutId, out position);

    internal bool TryGetAtNode(string nodeId, out RailwayTurnoutDefinition definition) =>
        _byNode.TryGetValue(nodeId, out definition!);

    public RailwayTurnoutChangeResult TrySetPosition(
        string turnoutId,
        RailwayTurnoutPosition position)
    {
        if (!Enum.IsDefined(position))
            return RailwayTurnoutChangeResult.Rejected(this, "railway.turnout.position.invalid");
        if (string.IsNullOrWhiteSpace(turnoutId)
            || !string.Equals(turnoutId, turnoutId.Trim(), StringComparison.Ordinal)
            || !_byId.ContainsKey(turnoutId))
            return RailwayTurnoutChangeResult.Rejected(this, "railway.turnout.not-found");

        var updated = new Dictionary<string, RailwayTurnoutPosition>(_positions, StringComparer.Ordinal)
        {
            [turnoutId] = position
        };
        return RailwayTurnoutChangeResult.Accepted(new RailwayTurnoutState(
            TopologyRevisionId, _definitions, updated));
    }
}

public sealed class RailwayTurnoutChangeResult
{
    private RailwayTurnoutChangeResult(bool succeeded, string? diagnosticCode, RailwayTurnoutState state)
    {
        Succeeded = succeeded;
        DiagnosticCode = diagnosticCode;
        State = state;
    }

    public bool Succeeded { get; }
    public string? DiagnosticCode { get; }
    public RailwayTurnoutState State { get; }

    internal static RailwayTurnoutChangeResult Rejected(RailwayTurnoutState state, string code) =>
        new(false, code, state);

    internal static RailwayTurnoutChangeResult Accepted(RailwayTurnoutState state) =>
        new(true, null, state);
}

/// <summary>
/// Checks graph-continuous routes against declared turnout positions. A passing
/// result proves only consistency between route and declared alignment, not
/// physical point-blade position, clearance, occupancy, or signal authority.
/// </summary>
public static class RailwayRouteInterlocking
{
    public static RailwayRouteInterlockingResult ValidateRoute(
        TrackTopology topology,
        RailwayTurnoutState turnoutState,
        IEnumerable<string> segmentIds)
    {
        ArgumentNullException.ThrowIfNull(topology);
        ArgumentNullException.ThrowIfNull(turnoutState);
        if (!string.Equals(topology.RevisionId, turnoutState.TopologyRevisionId, StringComparison.Ordinal))
            return RailwayRouteInterlockingResult.Rejected("railway.turnout.topology-revision-mismatch");

        var route = topology.ValidateRoute(segmentIds);
        if (!route.Succeeded)
            return RailwayRouteInterlockingResult.Rejected(route.DiagnosticCode!);

        for (var index = 0; index < route.Segments.Count - 1; index++)
        {
            var first = route.Segments[index];
            var second = route.Segments[index + 1];
            var sharedNode = SharedNode(first, second);
            if (sharedNode is null || !turnoutState.TryGetAtNode(sharedNode, out var turnout))
                continue;

            var position = turnoutState.Positions[turnout.Id];
            var selectedSegment = position == RailwayTurnoutPosition.Normal
                ? turnout.NormalSegmentId
                : turnout.DivergingSegmentId;
            var pairUsesCommonAndSelected = (first.Id == turnout.CommonSegmentId && second.Id == selectedSegment)
                || (second.Id == turnout.CommonSegmentId && first.Id == selectedSegment);

            if (!pairUsesCommonAndSelected)
                return RailwayRouteInterlockingResult.Rejected("railway.route.turnout.misaligned");
        }

        return RailwayRouteInterlockingResult.Accepted(route);
    }

    private static string? SharedNode(TrackSegment first, TrackSegment second)
    {
        if (first.StartNodeId == second.StartNodeId || first.StartNodeId == second.EndNodeId)
            return first.StartNodeId;
        if (first.EndNodeId == second.StartNodeId || first.EndNodeId == second.EndNodeId)
            return first.EndNodeId;
        return null;
    }
}

public sealed class RailwayRouteInterlockingResult
{
    private RailwayRouteInterlockingResult(
        bool succeeded,
        string? diagnosticCode,
        TrackRouteValidationResult? route)
    {
        Succeeded = succeeded;
        DiagnosticCode = diagnosticCode;
        Route = route;
    }

    public bool Succeeded { get; }
    public string? DiagnosticCode { get; }
    public TrackRouteValidationResult? Route { get; }

    internal static RailwayRouteInterlockingResult Rejected(string code) =>
        new(false, code, null);

    internal static RailwayRouteInterlockingResult Accepted(TrackRouteValidationResult route) =>
        new(true, null, route);
}
