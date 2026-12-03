using System.Collections.ObjectModel;

namespace SingularityWorkshop.GameSystems.Equipment;

/// <summary>
/// Describes an attachment point and the semantic item tags it accepts.
/// A slot accepts an item when at least one accepted tag is present on the item.
/// </summary>
public sealed class EquipmentSlotDefinition
{
    private readonly IReadOnlyList<string> _acceptedTags;

    public EquipmentSlotDefinition(string id, string name, IEnumerable<string> acceptedTags)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("A slot identifier is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A slot name is required.", nameof(name));
        ArgumentNullException.ThrowIfNull(acceptedTags);

        var normalizedTags = acceptedTags
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        if (normalizedTags.Length == 0)
            throw new ArgumentException("At least one accepted item tag is required.", nameof(acceptedTags));

        Id = id.Trim();
        Name = name.Trim();
        _acceptedTags = Array.AsReadOnly(normalizedTags);
    }

    public string Id { get; }
    public string Name { get; }
    public IReadOnlyList<string> AcceptedTags => _acceptedTags;

    public bool Accepts(Inventory.ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.Tags.Any(tag => _acceptedTags.Contains(tag, StringComparer.Ordinal));
    }
}

/// <summary>An item assigned to a named equipment attachment point.</summary>
public sealed record EquipmentAssignment(string SlotId, Inventory.ItemDefinition Item);

/// <summary>
/// Immutable equipment snapshot. Failed changes return the exact original snapshot;
/// replacing an occupied slot requires an explicit unequip followed by an equip.
/// </summary>
public sealed class EquipmentState
{
    private readonly ReadOnlyCollection<EquipmentSlotDefinition> _slots;
    private readonly ReadOnlyCollection<EquipmentAssignment> _assignments;

    private EquipmentState(
        IEnumerable<EquipmentSlotDefinition> slots,
        IEnumerable<EquipmentAssignment> assignments)
    {
        _slots = Array.AsReadOnly(slots.ToArray());
        _assignments = Array.AsReadOnly(assignments.ToArray());
    }

    public IReadOnlyList<EquipmentSlotDefinition> Slots => _slots;
    public IReadOnlyList<EquipmentAssignment> Assignments => _assignments;

    public static EquipmentState Empty(IEnumerable<EquipmentSlotDefinition> slots)
    {
        ArgumentNullException.ThrowIfNull(slots);

        var slotSnapshot = slots.ToArray();
        if (slotSnapshot.Any(slot => slot is null))
            throw new ArgumentException("Equipment slots cannot contain null entries.", nameof(slots));

        var duplicate = slotSnapshot
            .GroupBy(slot => slot.Id, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);

        if (duplicate is not null)
            throw new ArgumentException($"Duplicate equipment slot identifier '{duplicate.Key}'.", nameof(slots));

        return new EquipmentState(slotSnapshot, []);
    }

    public EquipmentChangeResult TryEquip(string slotId, Inventory.ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (string.IsNullOrWhiteSpace(slotId))
            return EquipmentChangeResult.Rejected(this, "equipment.slot-id.invalid");

        var slot = _slots.FirstOrDefault(candidate => candidate.Id == slotId.Trim());
        if (slot is null)
            return EquipmentChangeResult.Rejected(this, "equipment.slot.not-found");

        if (_assignments.Any(assignment => assignment.SlotId == slot.Id))
            return EquipmentChangeResult.Rejected(this, "equipment.slot.occupied");

        if (!slot.Accepts(item))
            return EquipmentChangeResult.Rejected(this, "equipment.item.incompatible");

        return EquipmentChangeResult.Accepted(new EquipmentState(
            _slots,
            _assignments.Append(new EquipmentAssignment(slot.Id, item))));
    }

    public EquipmentChangeResult TryUnequip(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId))
            return EquipmentChangeResult.Rejected(this, "equipment.slot-id.invalid");

        var normalizedSlotId = slotId.Trim();
        if (!_slots.Any(slot => slot.Id == normalizedSlotId))
            return EquipmentChangeResult.Rejected(this, "equipment.slot.not-found");

        if (!_assignments.Any(assignment => assignment.SlotId == normalizedSlotId))
            return EquipmentChangeResult.Rejected(this, "equipment.slot.empty");

        return EquipmentChangeResult.Accepted(new EquipmentState(
            _slots,
            _assignments.Where(assignment => assignment.SlotId != normalizedSlotId)));
    }
}

/// <summary>Structured outcome for an equipment change proposal.</summary>
public sealed record EquipmentChangeResult
{
    private EquipmentChangeResult(bool succeeded, EquipmentState state, string? diagnosticCode)
    {
        Succeeded = succeeded;
        State = state;
        DiagnosticCode = diagnosticCode;
    }

    public bool Succeeded { get; }
    public EquipmentState State { get; }
    public string? DiagnosticCode { get; }

    internal static EquipmentChangeResult Accepted(EquipmentState state) =>
        new(true, state, null);

    internal static EquipmentChangeResult Rejected(EquipmentState unchangedState, string diagnosticCode) =>
        new(false, unchangedState, diagnosticCode);
}
