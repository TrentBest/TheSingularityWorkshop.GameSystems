using System.Collections.ObjectModel;

namespace SingularityWorkshop.GameSystems.Railway;

public enum RailwayVehicleKind
{
    Locomotive,
    FreightCar,
    PassengerCar,
    Caboose,
    MaintenanceVehicle
}

/// <summary>
/// Coupler interfaces for one vehicle in a consist. Front/rear refer to the
/// vehicle's declared orientation in the consist, not the player's camera.
/// </summary>
public sealed record RailwayVehicle
{
    public RailwayVehicle(
        string id,
        RailwayVehicleKind kind,
        string frontCouplerType,
        string rearCouplerType)
    {
        Id = RequireIdentifier(id, nameof(id));
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));

        Kind = kind;
        FrontCouplerType = RequireIdentifier(frontCouplerType, nameof(frontCouplerType));
        RearCouplerType = RequireIdentifier(rearCouplerType, nameof(rearCouplerType));
    }

    public string Id { get; }
    public RailwayVehicleKind Kind { get; }
    public string FrontCouplerType { get; }
    public string RearCouplerType { get; }

    private static string RequireIdentifier(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || !string.Equals(value, value.Trim(), StringComparison.Ordinal))
            throw new ArgumentException("Identifiers must be non-empty and normalized.", parameterName);
        return value;
    }
}

/// <summary>
/// Immutable ordered train composition. It validates vehicle identity, locomotive
/// presence, and adjacent coupler compatibility; it does not calculate mass,
/// braking performance, traction, train handling, or physical coupling forces.
/// </summary>
public sealed class TrainConsist
{
    private readonly ReadOnlyCollection<RailwayVehicle> _vehicles;

    private TrainConsist(string revisionId, IEnumerable<RailwayVehicle> vehicles)
    {
        RevisionId = revisionId;
        _vehicles = Array.AsReadOnly(vehicles.ToArray());
    }

    public string RevisionId { get; }
    public IReadOnlyList<RailwayVehicle> Vehicles => _vehicles;

    public static TrainConsistResult TryCreate(string revisionId, IEnumerable<RailwayVehicle> vehicles)
    {
        if (string.IsNullOrWhiteSpace(revisionId)
            || !string.Equals(revisionId, revisionId.Trim(), StringComparison.Ordinal))
        {
            return TrainConsistResult.Rejected("railway.consist.revision.invalid");
        }

        ArgumentNullException.ThrowIfNull(vehicles);
        var snapshot = vehicles.ToArray();
        if (snapshot.Length == 0 || snapshot.Any(vehicle => vehicle is null))
            return TrainConsistResult.Rejected("railway.consist.empty");

        if (snapshot.Select(vehicle => vehicle.Id).Distinct(StringComparer.Ordinal).Count() != snapshot.Length)
            return TrainConsistResult.Rejected("railway.consist.vehicle.duplicate");

        if (!snapshot.Any(vehicle => vehicle.Kind == RailwayVehicleKind.Locomotive))
            return TrainConsistResult.Rejected("railway.consist.locomotive.required");

        for (var index = 0; index < snapshot.Length - 1; index++)
        {
            if (!string.Equals(
                    snapshot[index].RearCouplerType,
                    snapshot[index + 1].FrontCouplerType,
                    StringComparison.Ordinal))
            {
                return TrainConsistResult.Rejected("railway.consist.coupler-incompatible");
            }
        }

        return TrainConsistResult.Accepted(new TrainConsist(revisionId, snapshot));
    }
}

public sealed class TrainConsistResult
{
    private TrainConsistResult(bool succeeded, string? diagnosticCode, TrainConsist? consist)
    {
        Succeeded = succeeded;
        DiagnosticCode = diagnosticCode;
        Consist = consist;
    }

    public bool Succeeded { get; }
    public string? DiagnosticCode { get; }
    public TrainConsist? Consist { get; }

    internal static TrainConsistResult Rejected(string diagnosticCode) =>
        new(false, diagnosticCode, null);

    internal static TrainConsistResult Accepted(TrainConsist consist) =>
        new(true, null, consist);
}
