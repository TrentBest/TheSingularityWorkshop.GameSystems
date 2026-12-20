namespace SingularityWorkshop.GameSystems.Railway;

/// <summary>
/// Immutable dispatch authorization proposal for one train, route, topology
/// revision, and explicit block reservation. This is domain authorization
/// evidence only; it is not a physical signal indication or proof of clearance.
/// </summary>
public sealed class RailwayDispatchClearance
{
    private RailwayDispatchClearance(
        string clearanceId,
        string trainId,
        string topologyRevisionId,
        string reservationId,
        IEnumerable<string> segmentIds,
        IEnumerable<string> blockIds)
    {
        ClearanceId = clearanceId;
        TrainId = trainId;
        TopologyRevisionId = topologyRevisionId;
        ReservationId = reservationId;
        SegmentIds = Array.AsReadOnly(segmentIds.ToArray());
        BlockIds = Array.AsReadOnly(blockIds.ToArray());
    }

    public string ClearanceId { get; }
    public string TrainId { get; }
    public string TopologyRevisionId { get; }
    public string ReservationId { get; }
    public IReadOnlyList<string> SegmentIds { get; }
    public IReadOnlyList<string> BlockIds { get; }

    public static RailwayDispatchClearanceResult TryIssue(
        string clearanceId,
        TrackTopology topology,
        RailwayTurnoutState turnoutState,
        string trainId,
        IEnumerable<string> routeSegmentIds,
        string reservationId,
        RailwayBlockReservationState reservations,
        IEnumerable<RailwayBlockOccupancy> occupancy)
    {
        ArgumentNullException.ThrowIfNull(topology);
        ArgumentNullException.ThrowIfNull(turnoutState);
        ArgumentNullException.ThrowIfNull(routeSegmentIds);
        ArgumentNullException.ThrowIfNull(reservations);
        ArgumentNullException.ThrowIfNull(occupancy);

        if (!IsNormalized(clearanceId) || !IsNormalized(trainId) || !IsNormalized(reservationId))
            return RailwayDispatchClearanceResult.Rejected("railway.dispatch.identity.invalid");

        var routeIds = routeSegmentIds.ToArray();
        var interlocked = RailwayRouteInterlocking.ValidateRoute(topology, turnoutState, routeIds);
        if (!interlocked.Succeeded)
            return RailwayDispatchClearanceResult.Rejected(interlocked.DiagnosticCode!);

        var routeBlocks = interlocked.Route!.Segments
            .Select(segment => segment.BlockId)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var reservation = reservations.Reservations.FirstOrDefault(item =>
            string.Equals(item.Id, reservationId, StringComparison.Ordinal));
        if (reservation is null)
            return RailwayDispatchClearanceResult.Rejected("railway.dispatch.reservation.not-found");
        if (!string.Equals(reservation.TrainId, trainId, StringComparison.Ordinal))
            return RailwayDispatchClearanceResult.Rejected("railway.dispatch.reservation.owned-by-another-train");
        if (!string.Equals(reservation.TopologyRevisionId, topology.RevisionId, StringComparison.Ordinal))
            return RailwayDispatchClearanceResult.Rejected("railway.dispatch.topology-revision-mismatch");
        if (routeBlocks.Except(reservation.BlockIds, StringComparer.Ordinal).Any())
            return RailwayDispatchClearanceResult.Rejected("railway.dispatch.reservation.route-not-covered");

        var signals = RailwaySignalAspectDeriver.DeriveForRoute(
            topology, turnoutState, trainId, routeIds, reservations, occupancy);
        if (!signals.Succeeded)
            return RailwayDispatchClearanceResult.Rejected(signals.DiagnosticCode!);
        if (!signals.CanProceed)
        {
            var stop = signals.Aspects.First(item => item.Aspect == RailwaySignalAspect.Stop);
            return RailwayDispatchClearanceResult.Rejected(stop.DiagnosticCode!);
        }

        return RailwayDispatchClearanceResult.Issued(new RailwayDispatchClearance(
            clearanceId, trainId, topology.RevisionId, reservationId, routeIds, routeBlocks));
    }

    private static bool IsNormalized(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && string.Equals(value, value.Trim(), StringComparison.Ordinal);
}

public sealed class RailwayDispatchClearanceResult
{
    private RailwayDispatchClearanceResult(
        bool succeeded,
        string? diagnosticCode,
        RailwayDispatchClearance? clearance)
    {
        Succeeded = succeeded;
        DiagnosticCode = diagnosticCode;
        Clearance = clearance;
    }

    public bool Succeeded { get; }
    public string? DiagnosticCode { get; }
    public RailwayDispatchClearance? Clearance { get; }

    internal static RailwayDispatchClearanceResult Rejected(string code) =>
        new(false, code, null);

    internal static RailwayDispatchClearanceResult Issued(RailwayDispatchClearance clearance) =>
        new(true, null, clearance);
}
