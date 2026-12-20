using System.Collections.ObjectModel;

namespace SingularityWorkshop.GameSystems.Railway;

public enum RailwaySignalAspect
{
    Stop,
    Proceed
}

/// <summary>Observed occupancy evidence for one railway block.</summary>
public sealed record RailwayBlockOccupancy
{
    public RailwayBlockOccupancy(string blockId, string trainId)
    {
        BlockId = RequireIdentifier(blockId, nameof(blockId));
        TrainId = RequireIdentifier(trainId, nameof(trainId));
    }

    public string BlockId { get; }
    public string TrainId { get; }

    private static string RequireIdentifier(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || !string.Equals(value, value.Trim(), StringComparison.Ordinal))
            throw new ArgumentException("Identifiers must be non-empty and normalized.", parameterName);
        return value;
    }
}

/// <summary>
/// A deterministic signal decision for one block in a proposed train route.
/// DiagnosticCode is null for Proceed and explains every Stop aspect.
/// </summary>
public sealed record RailwayBlockSignalAspect(
    string BlockId,
    RailwaySignalAspect Aspect,
    string? DiagnosticCode);

public sealed class RailwaySignalDerivationResult
{
    private RailwaySignalDerivationResult(
        bool succeeded,
        string? diagnosticCode,
        IEnumerable<RailwayBlockSignalAspect> aspects)
    {
        Succeeded = succeeded;
        DiagnosticCode = diagnosticCode;
        Aspects = Array.AsReadOnly(aspects.ToArray());
    }

    public bool Succeeded { get; }
    public string? DiagnosticCode { get; }
    public IReadOnlyList<RailwayBlockSignalAspect> Aspects { get; }
    public bool CanProceed => Succeeded && Aspects.Count > 0
        && Aspects.All(item => item.Aspect == RailwaySignalAspect.Proceed);

    internal static RailwaySignalDerivationResult Rejected(string code) =>
        new(false, code, []);

    internal static RailwaySignalDerivationResult Accepted(IEnumerable<RailwayBlockSignalAspect> aspects) =>
        new(true, null, aspects);
}

/// <summary>
/// Derives conservative block aspects from an interlocked route, exclusive
/// reservations, and supplied occupancy evidence. This is a rules contract, not
/// a complete railway signaling system: it does not model signal hardware,
/// braking curves, approach locking, overlaps, flank protection, or timeouts.
/// </summary>
public static class RailwaySignalAspectDeriver
{
    public static RailwaySignalDerivationResult DeriveForRoute(
        TrackTopology topology,
        RailwayTurnoutState turnoutState,
        string trainId,
        IEnumerable<string> routeSegmentIds,
        RailwayBlockReservationState reservations,
        IEnumerable<RailwayBlockOccupancy> occupancy)
    {
        ArgumentNullException.ThrowIfNull(topology);
        ArgumentNullException.ThrowIfNull(turnoutState);
        ArgumentNullException.ThrowIfNull(reservations);
        ArgumentNullException.ThrowIfNull(routeSegmentIds);
        ArgumentNullException.ThrowIfNull(occupancy);

        if (string.IsNullOrWhiteSpace(trainId)
            || !string.Equals(trainId, trainId.Trim(), StringComparison.Ordinal))
            return RailwaySignalDerivationResult.Rejected("railway.signal.train.invalid");

        var interlocked = RailwayRouteInterlocking.ValidateRoute(topology, turnoutState, routeSegmentIds);
        if (!interlocked.Succeeded)
            return RailwaySignalDerivationResult.Rejected(interlocked.DiagnosticCode!);

        var occupancySnapshot = occupancy.ToArray();
        if (occupancySnapshot.Any(item => item is null))
            return RailwaySignalDerivationResult.Rejected("railway.signal.occupancy.invalid");

        var knownBlocks = new HashSet<string>(topology.BlockIds, StringComparer.Ordinal);
        if (occupancySnapshot.Any(item => !knownBlocks.Contains(item.BlockId)))
            return RailwaySignalDerivationResult.Rejected("railway.signal.occupancy.block-unknown");

        if (occupancySnapshot.Select(item => item.BlockId).Distinct(StringComparer.Ordinal).Count()
            != occupancySnapshot.Length)
            return RailwaySignalDerivationResult.Rejected("railway.signal.occupancy.duplicate-block");

        var aspects = new List<RailwayBlockSignalAspect>();
        var routeBlocks = interlocked.Route!.Segments
            .Select(segment => segment.BlockId)
            .Distinct(StringComparer.Ordinal);

        foreach (var blockId in routeBlocks)
        {
            var reservation = reservations.Reservations
                .FirstOrDefault(item => item.BlockIds.Contains(blockId, StringComparer.Ordinal));

            if (reservation is null)
            {
                aspects.Add(new RailwayBlockSignalAspect(
                    blockId, RailwaySignalAspect.Stop, "railway.signal.reservation.missing"));
                continue;
            }

            if (!string.Equals(reservation.TrainId, trainId, StringComparison.Ordinal))
            {
                aspects.Add(new RailwayBlockSignalAspect(
                    blockId, RailwaySignalAspect.Stop, "railway.signal.reservation.owned-by-another-train"));
                continue;
            }

            if (!string.Equals(reservation.TopologyRevisionId, topology.RevisionId, StringComparison.Ordinal))
            {
                aspects.Add(new RailwayBlockSignalAspect(
                    blockId, RailwaySignalAspect.Stop, "railway.signal.reservation.topology-revision-mismatch"));
                continue;
            }

            var blockOccupancy = occupancySnapshot.FirstOrDefault(item => item.BlockId == blockId);
            if (blockOccupancy is not null && !string.Equals(blockOccupancy.TrainId, trainId, StringComparison.Ordinal))
            {
                aspects.Add(new RailwayBlockSignalAspect(
                    blockId, RailwaySignalAspect.Stop, "railway.signal.block.occupied-by-another-train"));
                continue;
            }

            aspects.Add(new RailwayBlockSignalAspect(blockId, RailwaySignalAspect.Proceed, null));
        }

        return RailwaySignalDerivationResult.Accepted(aspects);
    }
}
