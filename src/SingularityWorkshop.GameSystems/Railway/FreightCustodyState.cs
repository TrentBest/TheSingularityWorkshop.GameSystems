using System.Collections.ObjectModel;

namespace SingularityWorkshop.GameSystems.Railway;

public enum FreightCustodianKind
{
    Facility,
    FreightCar,
    Delivered
}

/// <summary>Stable identity and quantity for one simulated cargo lot.</summary>
public sealed record FreightCargoLot
{
    public FreightCargoLot(string id, string commodityId, int quantity, string originFacilityId, string destinationFacilityId)
    {
        Id = RequireIdentifier(id, nameof(id));
        CommodityId = RequireIdentifier(commodityId, nameof(commodityId));
        OriginFacilityId = RequireIdentifier(originFacilityId, nameof(originFacilityId));
        DestinationFacilityId = RequireIdentifier(destinationFacilityId, nameof(destinationFacilityId));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Cargo quantity must be positive.");

        Quantity = quantity;
    }

    public string Id { get; }
    public string CommodityId { get; }
    public int Quantity { get; }
    public string OriginFacilityId { get; }
    public string DestinationFacilityId { get; }

    private static string RequireIdentifier(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value) || !string.Equals(value, value.Trim(), StringComparison.Ordinal))
            throw new ArgumentException("Identifiers must be non-empty and normalized.", parameterName);
        return value;
    }
}

/// <summary>One explicit current custodian for a cargo lot.</summary>
public sealed record FreightCustodian
{
    public FreightCustodian(FreightCustodianKind kind, string id)
    {
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind));

        if (string.IsNullOrWhiteSpace(id) || !string.Equals(id, id.Trim(), StringComparison.Ordinal))
            throw new ArgumentException("Custodian identity must be non-empty and normalized.", nameof(id));

        if (kind == FreightCustodianKind.Delivered && !string.Equals(id, "delivered", StringComparison.Ordinal))
            throw new ArgumentException("Delivered cargo uses the canonical 'delivered' custodian identity.", nameof(id));

        Kind = kind;
        Id = id;
    }

    public FreightCustodianKind Kind { get; }
    public string Id { get; }
}

public sealed record FreightCustodyEntry(string CargoLotId, FreightCustodian Custodian);

public sealed record FreightCustodyTransferEvidence(
    string EvidenceId,
    string CargoLotId,
    FreightCustodian From,
    FreightCustodian To);

/// <summary>
/// Immutable cargo-custody ledger for one Experience snapshot. It records where
/// simulated cargo is held; it does not own physical loading mechanics, facility
/// capacity, train motion, payment, or Economy settlement.
/// </summary>
public sealed class FreightCustodyState
{
    private readonly ReadOnlyCollection<FreightCargoLot> _cargoLots;
    private readonly ReadOnlyCollection<FreightCustodyEntry> _entries;
    private readonly ReadOnlyCollection<FreightCustodyTransferEvidence> _evidence;

    private FreightCustodyState(
        IEnumerable<FreightCargoLot> cargoLots,
        IEnumerable<FreightCustodyEntry> entries,
        IEnumerable<FreightCustodyTransferEvidence> evidence)
    {
        _cargoLots = Array.AsReadOnly(cargoLots.ToArray());
        _entries = Array.AsReadOnly(entries.ToArray());
        _evidence = Array.AsReadOnly(evidence.ToArray());
    }

    public IReadOnlyList<FreightCargoLot> CargoLots => _cargoLots;
    public IReadOnlyList<FreightCustodyEntry> Entries => _entries;
    public IReadOnlyList<FreightCustodyTransferEvidence> Evidence => _evidence;

    public static FreightCustodyState Create(
        IEnumerable<FreightCargoLot> cargoLots,
        IEnumerable<FreightCustodyEntry> initialCustody)
    {
        ArgumentNullException.ThrowIfNull(cargoLots);
        ArgumentNullException.ThrowIfNull(initialCustody);

        var lots = cargoLots.ToArray();
        var custody = initialCustody.ToArray();
        if (lots.Length == 0)
            throw new ArgumentException("At least one cargo lot is required.", nameof(cargoLots));

        if (lots.Select(lot => lot.Id).Distinct(StringComparer.Ordinal).Count() != lots.Length)
            throw new ArgumentException("Cargo lot identities must be unique.", nameof(cargoLots));

        if (custody.Length != lots.Length
            || custody.Select(entry => entry.CargoLotId).Distinct(StringComparer.Ordinal).Count() != custody.Length
            || lots.Any(lot => !custody.Any(entry => string.Equals(entry.CargoLotId, lot.Id, StringComparison.Ordinal))))
        {
            throw new ArgumentException("Every cargo lot must have exactly one initial custodian.", nameof(initialCustody));
        }

        if (custody.Any(entry => entry.Custodian is null))
            throw new ArgumentException("Every cargo lot requires a custodian.", nameof(initialCustody));

        return new FreightCustodyState(lots, custody, []);
    }

    public FreightCustodyResult TryTransfer(
        string cargoLotId,
        FreightCustodian expectedCustodian,
        FreightCustodian newCustodian,
        string evidenceId)
    {
        if (string.IsNullOrWhiteSpace(cargoLotId)
            || !string.Equals(cargoLotId, cargoLotId.Trim(), StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(evidenceId)
            || !string.Equals(evidenceId, evidenceId.Trim(), StringComparison.Ordinal))
        {
            return FreightCustodyResult.Rejected(this, "railway.freight.identity.invalid");
        }

        ArgumentNullException.ThrowIfNull(expectedCustodian);
        ArgumentNullException.ThrowIfNull(newCustodian);

        if (string.Equals(expectedCustodian.Kind.ToString(), newCustodian.Kind.ToString(), StringComparison.Ordinal)
            && string.Equals(expectedCustodian.Id, newCustodian.Id, StringComparison.Ordinal))
        {
            return FreightCustodyResult.Rejected(this, "railway.freight.custody.unchanged");
        }

        var lot = _cargoLots.FirstOrDefault(item => string.Equals(item.Id, cargoLotId, StringComparison.Ordinal));
        if (lot is null)
            return FreightCustodyResult.Rejected(this, "railway.freight.cargo-not-found");

        if (_evidence.Any(item => string.Equals(item.EvidenceId, evidenceId, StringComparison.Ordinal)))
            return FreightCustodyResult.Rejected(this, "railway.freight.evidence.duplicate");

        var current = _entries.First(item => string.Equals(item.CargoLotId, cargoLotId, StringComparison.Ordinal));
        if (current.Custodian != expectedCustodian)
            return FreightCustodyResult.Rejected(this, "railway.freight.custody-mismatch");

        if (newCustodian.Kind == FreightCustodianKind.Delivered
            && !string.Equals(newCustodian.Id, "delivered", StringComparison.Ordinal))
        {
            return FreightCustodyResult.Rejected(this, "railway.freight.destination.invalid");
        }

        var nextEntries = _entries
            .Select(item => string.Equals(item.CargoLotId, cargoLotId, StringComparison.Ordinal)
                ? new FreightCustodyEntry(cargoLotId, newCustodian)
                : item)
            .ToArray();

        var evidence = new FreightCustodyTransferEvidence(evidenceId, cargoLotId, current.Custodian, newCustodian);
        var next = new FreightCustodyState(_cargoLots, nextEntries, _evidence.Append(evidence));
        return FreightCustodyResult.Accepted(next, evidence);
    }
}

public sealed class FreightCustodyResult
{
    private FreightCustodyResult(
        bool succeeded,
        string? diagnosticCode,
        FreightCustodyState state,
        FreightCustodyTransferEvidence? evidence)
    {
        Succeeded = succeeded;
        DiagnosticCode = diagnosticCode;
        State = state;
        Evidence = evidence;
    }

    public bool Succeeded { get; }
    public string? DiagnosticCode { get; }
    public FreightCustodyState State { get; }
    public FreightCustodyTransferEvidence? Evidence { get; }

    internal static FreightCustodyResult Rejected(FreightCustodyState state, string diagnosticCode) =>
        new(false, diagnosticCode, state, null);

    internal static FreightCustodyResult Accepted(
        FreightCustodyState state,
        FreightCustodyTransferEvidence evidence) => new(true, null, state, evidence);
}
