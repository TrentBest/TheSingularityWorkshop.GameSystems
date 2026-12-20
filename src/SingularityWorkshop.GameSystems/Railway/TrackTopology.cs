using System.Collections.ObjectModel;

namespace SingularityWorkshop.GameSystems.Railway;

/// <summary>A directed physical piece in a revisioned track graph.</summary>
public sealed record TrackSegment
{
    public TrackSegment(string id, string startNodeId, string endNodeId, string blockId)
    {
        Id = RequireIdentifier(id, nameof(id));
        StartNodeId = RequireIdentifier(startNodeId, nameof(startNodeId));
        EndNodeId = RequireIdentifier(endNodeId, nameof(endNodeId));
        BlockId = RequireIdentifier(blockId, nameof(blockId));

        if (string.Equals(StartNodeId, EndNodeId, StringComparison.Ordinal))
            throw new ArgumentException("A track segment must connect two distinct nodes.", nameof(endNodeId));
    }

    public string Id { get; }
    public string StartNodeId { get; }
    public string EndNodeId { get; }
    public string BlockId { get; }

    private static string RequireIdentifier(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Identifiers cannot be empty.", parameterName);

        var normalized = value.Trim();
        if (!string.Equals(value, normalized, StringComparison.Ordinal))
            throw new ArgumentException("Identifiers must already be normalized.", parameterName);

        return normalized;
    }
}

/// <summary>
/// Immutable track-topology revision. It validates route continuity only; it does
/// not model turnout actuation, geometry, grade, forces, or physical train motion.
/// </summary>
public sealed class TrackTopology
{
    private readonly ReadOnlyCollection<TrackSegment> _segments;
    private readonly Dictionary<string, TrackSegment> _byId;
    private readonly HashSet<string> _blockIds;
    private readonly ReadOnlyCollection<string> _blockIdList;

    public TrackTopology(string revisionId, IEnumerable<TrackSegment> segments)
    {
        if (string.IsNullOrWhiteSpace(revisionId))
            throw new ArgumentException("A topology revision is required.", nameof(revisionId));

        ArgumentNullException.ThrowIfNull(segments);

        RevisionId = revisionId.Trim();
        if (!string.Equals(RevisionId, revisionId, StringComparison.Ordinal))
            throw new ArgumentException("Revision identity must already be normalized.", nameof(revisionId));

        var snapshot = segments.ToArray();
        if (snapshot.Length == 0)
            throw new ArgumentException("A topology must contain at least one segment.", nameof(segments));

        _byId = new Dictionary<string, TrackSegment>(StringComparer.Ordinal);
        _blockIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var segment in snapshot)
        {
            ArgumentNullException.ThrowIfNull(segment);
            if (!_byId.TryAdd(segment.Id, segment))
                throw new ArgumentException($"Duplicate track segment identity '{segment.Id}'.", nameof(segments));

            _blockIds.Add(segment.BlockId);
        }

        _segments = Array.AsReadOnly(snapshot);
        _blockIdList = Array.AsReadOnly(_blockIds.OrderBy(id => id, StringComparer.Ordinal).ToArray());
    }

    public string RevisionId { get; }
    public IReadOnlyList<TrackSegment> Segments => _segments;
    public IReadOnlyList<string> BlockIds => _blockIdList;

    /// <summary>Validates an ordered sequence of segments as one continuous route.</summary>
    public TrackRouteValidationResult ValidateRoute(IEnumerable<string> segmentIds)
    {
        ArgumentNullException.ThrowIfNull(segmentIds);
        var requested = segmentIds.ToArray();

        if (requested.Length == 0)
            return TrackRouteValidationResult.Rejected("railway.route.empty");

        var route = new List<TrackSegment>(requested.Length);
        foreach (var id in requested)
        {
            if (string.IsNullOrWhiteSpace(id) || !_byId.TryGetValue(id, out var segment))
                return TrackRouteValidationResult.Rejected("railway.route.segment-not-found");

            route.Add(segment);
        }

        if (route.Count > 1
            && !CanTrace(route, 1, route[0].EndNodeId)
            && !CanTrace(route, 1, route[0].StartNodeId))
        {
            return TrackRouteValidationResult.Rejected("railway.route.disconnected");
        }

        return TrackRouteValidationResult.Accepted(RevisionId, route);
    }

    private static bool CanTrace(
        IReadOnlyList<TrackSegment> route,
        int nextIndex,
        string currentExitNode)
    {
        if (nextIndex == route.Count)
            return true;

        var next = route[nextIndex];
        if (string.Equals(currentExitNode, next.StartNodeId, StringComparison.Ordinal))
            return CanTrace(route, nextIndex + 1, next.EndNodeId);

        return string.Equals(currentExitNode, next.EndNodeId, StringComparison.Ordinal)
            && CanTrace(route, nextIndex + 1, next.StartNodeId);
    }
}

public sealed class TrackRouteValidationResult
{
    private TrackRouteValidationResult(
        bool succeeded,
        string? diagnosticCode,
        string? topologyRevisionId,
        IReadOnlyList<TrackSegment> segments)
    {
        Succeeded = succeeded;
        DiagnosticCode = diagnosticCode;
        TopologyRevisionId = topologyRevisionId;
        Segments = segments;
    }

    public bool Succeeded { get; }
    public string? DiagnosticCode { get; }
    public string? TopologyRevisionId { get; }
    public IReadOnlyList<TrackSegment> Segments { get; }

    internal static TrackRouteValidationResult Rejected(string diagnosticCode) =>
        new(false, diagnosticCode, null, Array.Empty<TrackSegment>());

    internal static TrackRouteValidationResult Accepted(
        string revisionId,
        IEnumerable<TrackSegment> segments) =>
        new(true, null, revisionId, Array.AsReadOnly(segments.ToArray()));
}

/// <summary>
/// Immutable exclusive block-reservation snapshot. Callers must explicitly adopt
/// a returned state; rejected proposals preserve the original instance.
/// </summary>
public sealed class RailwayBlockReservationState
{
    private readonly ReadOnlyCollection<RailwayRouteReservation> _reservations;
    private readonly HashSet<string> _knownBlockIds;

    private RailwayBlockReservationState(
        IEnumerable<string> knownBlockIds,
        IEnumerable<RailwayRouteReservation> reservations)
    {
        _knownBlockIds = new HashSet<string>(knownBlockIds, StringComparer.Ordinal);
        _reservations = Array.AsReadOnly(reservations.ToArray());
    }

    public IReadOnlyList<RailwayRouteReservation> Reservations => _reservations;

    public static RailwayBlockReservationState Empty(IEnumerable<string> knownBlockIds)
    {
        ArgumentNullException.ThrowIfNull(knownBlockIds);
        var blocks = knownBlockIds.ToArray();
        if (blocks.Length == 0 || blocks.Any(id => !IsNormalizedIdentifier(id)))
            throw new ArgumentException("At least one normalized block identity is required.", nameof(knownBlockIds));

        if (blocks.Distinct(StringComparer.Ordinal).Count() != blocks.Length)
            throw new ArgumentException("Block identities must be unique.", nameof(knownBlockIds));

        return new RailwayBlockReservationState(blocks, []);
    }

    public RailwayReservationResult TryReserve(
        string reservationId,
        string trainId,
        string topologyRevisionId,
        IEnumerable<string> blockIds)
    {
        if (!IsNormalizedIdentifier(reservationId)
            || !IsNormalizedIdentifier(trainId)
            || !IsNormalizedIdentifier(topologyRevisionId))
        {
            return RailwayReservationResult.Rejected(this, "railway.reservation.identity.invalid");
        }

        ArgumentNullException.ThrowIfNull(blockIds);
        var requested = blockIds.ToArray();
        if (requested.Length == 0
            || requested.Any(id => !IsNormalizedIdentifier(id))
            || requested.Distinct(StringComparer.Ordinal).Count() != requested.Length)
        {
            return RailwayReservationResult.Rejected(this, "railway.reservation.blocks.invalid");
        }

        if (_reservations.Any(item => string.Equals(item.Id, reservationId, StringComparison.Ordinal)))
            return RailwayReservationResult.Rejected(this, "railway.reservation.identity.duplicate");

        if (requested.Any(id => !_knownBlockIds.Contains(id)))
            return RailwayReservationResult.Rejected(this, "railway.reservation.block.unknown");

        var conflicts = _reservations.SelectMany(item => item.BlockIds)
            .Intersect(requested, StringComparer.Ordinal)
            .Any();
        if (conflicts)
            return RailwayReservationResult.Rejected(this, "railway.route.block-conflict");

        var reservation = new RailwayRouteReservation(
            reservationId,
            trainId,
            topologyRevisionId,
            Array.AsReadOnly(requested));

        var next = new RailwayBlockReservationState(
            _knownBlockIds,
            _reservations.Append(reservation));

        return RailwayReservationResult.Accepted(next, reservation);
    }

    public RailwayReservationResult TryRelease(string reservationId)
    {
        if (!IsNormalizedIdentifier(reservationId))
            return RailwayReservationResult.Rejected(this, "railway.reservation.identity.invalid");

        var existing = _reservations.FirstOrDefault(item =>
            string.Equals(item.Id, reservationId, StringComparison.Ordinal));
        if (existing is null)
            return RailwayReservationResult.Rejected(this, "railway.reservation.not-found");

        var next = new RailwayBlockReservationState(
            _knownBlockIds,
            _reservations.Where(item => !string.Equals(item.Id, reservationId, StringComparison.Ordinal)));

        return RailwayReservationResult.Released(next, existing);
    }

    private static bool IsNormalizedIdentifier(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && string.Equals(value, value.Trim(), StringComparison.Ordinal);
}

public sealed record RailwayRouteReservation(
    string Id,
    string TrainId,
    string TopologyRevisionId,
    IReadOnlyList<string> BlockIds);

public sealed class RailwayReservationResult
{
    private RailwayReservationResult(
        bool succeeded,
        string? diagnosticCode,
        RailwayBlockReservationState state,
        RailwayRouteReservation? reservation)
    {
        Succeeded = succeeded;
        DiagnosticCode = diagnosticCode;
        State = state;
        Reservation = reservation;
    }

    public bool Succeeded { get; }
    public string? DiagnosticCode { get; }
    public RailwayBlockReservationState State { get; }
    public RailwayRouteReservation? Reservation { get; }

    internal static RailwayReservationResult Rejected(
        RailwayBlockReservationState state,
        string diagnosticCode) => new(false, diagnosticCode, state, null);

    internal static RailwayReservationResult Accepted(
        RailwayBlockReservationState state,
        RailwayRouteReservation reservation) => new(true, null, state, reservation);

    internal static RailwayReservationResult Released(
        RailwayBlockReservationState state,
        RailwayRouteReservation reservation) => new(true, null, state, reservation);
}
