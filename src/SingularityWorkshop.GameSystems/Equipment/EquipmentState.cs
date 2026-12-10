using System.Collections.ObjectModel;

namespace SingularityWorkshop.GameSystems.Equipment;

/// <summary>
/// Describes an attachment point and the semantic item tags it accepts.
/// A slot accepts an item when at least one accepted tag is shared by the item.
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

/// <summary>An item definition assigned to a named equipment attachment point.</summary>
public sealed record EquipmentAssignment(string SlotId, Inventory.ItemDefinition Item);

/// <summary>An individually identified item assigned to a named equipment attachment point.</summary>
public sealed record EquipmentInstanceAssignment(string SlotId, Inventory.ItemInstance Item);

/// <summary>
/// Immutable equipment snapshot. Failed changes return the exact original snapshot;
/// replacing an occupied slot requires an explicit unequip followed by an equip.
/// Definition-level assignments are retained for fungible/catalogue use. Instance-level
/// assignments preserve the identity of one particular item. Neither form establishes
/// inventory custody or persistent-world ownership.
/// </summary>
public sealed class EquipmentState
{
    private readonly ReadOnlyCollection<EquipmentSlotDefinition> _slots;
    private readonly ReadOnlyCollection<EquipmentAssignment> _assignments;
    private readonly ReadOnlyCollection<EquipmentInstanceAssignment> _instanceAssignments;

    private EquipmentState(
        IEnumerable<EquipmentSlotDefinition> slots,
        IEnumerable<EquipmentAssignment> assignments,
        IEnumerable<EquipmentInstanceAssignment> instanceAssignments)
    {
        _slots = Array.AsReadOnly(slots.ToArray());
        _assignments = Array.AsReadOnly(assignments.ToArray());
        _instanceAssignments = Array.AsReadOnly(instanceAssignments.ToArray());
    }

    public IReadOnlyList<EquipmentSlotDefinition> Slots => _slots;
    public IReadOnlyList<EquipmentAssignment> Assignments => _assignments;
    public IReadOnlyList<EquipmentInstanceAssignment> InstanceAssignments => _instanceAssignments;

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

        return new EquipmentState(slotSnapshot, [], []);
    }

    public EquipmentChangeResult TryEquip(string slotId, Inventory.ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var slot = FindAvailableSlot(slotId, out var failure);
        if (slot is null)
            return EquipmentChangeResult.Rejected(this, failure!);

        if (!slot.Accepts(item))
            return EquipmentChangeResult.Rejected(this, "equipment.item.incompatible");

        return EquipmentChangeResult.Accepted(new EquipmentState(
            _slots,
            _assignments.Append(new EquipmentAssignment(slot.Id, item)),
            _instanceAssignments));
    }

    /// <summary>
    /// Proposes equipping one identified item. The same instance ID cannot occupy more
    /// than one slot in this equipment snapshot. Inventory custody is validated by the
    /// consuming Experience, not by EquipmentState.
    /// </summary>
    public EquipmentChangeResult TryEquipInstance(string slotId, Inventory.ItemInstance item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var slot = FindAvailableSlot(slotId, out var failure);
        if (slot is null)
            return EquipmentChangeResult.Rejected(this, failure!);

        if (!slot.Accepts(item.Definition))
            return EquipmentChangeResult.Rejected(this, "equipment.item.incompatible");

        if (_instanceAssignments.Any(assignment =>
                string.Equals(assignment.Item.Id, item.Id, StringComparison.Ordinal)))
        {
            return EquipmentChangeResult.Rejected(this, "equipment.item-instance.already-equipped");
        }

        return EquipmentChangeResult.Accepted(new EquipmentState(
            _slots,
            _assignments,
            _instanceAssignments.Append(new EquipmentInstanceAssignment(slot.Id, item))));
    }

    /// <summary>
    /// Replaces an equipped instance with a condition-updated instance of the same
    /// definition and identity, preserving its equipment slot.
    /// </summary>
    public EquipmentChangeResult TryReplaceInstance(Inventory.ItemInstance replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);

        var index = _instanceAssignments.ToList().FindIndex(assignment =>
            string.Equals(assignment.Item.Id, replacement.Id, StringComparison.Ordinal));
        if (index < 0)
            return EquipmentChangeResult.Rejected(this, "equipment.item-instance.not-found");

        var existing = _instanceAssignments[index];
        if (!existing.Item.Definition.HasSameDefinition(replacement.Definition))
            return EquipmentChangeResult.Rejected(this, "inventory.item-definition.conflict");

        var updated = _instanceAssignments.ToArray();
        updated[index] = new EquipmentInstanceAssignment(existing.SlotId, replacement);
        return EquipmentChangeResult.Accepted(new EquipmentState(_slots, _assignments, updated));
    }

    public EquipmentChangeResult TryUnequip(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId))
            return EquipmentChangeResult.Rejected(this, "equipment.slot-id.invalid");

        var normalizedSlotId = slotId.Trim();
        if (!_slots.Any(slot => slot.Id == normalizedSlotId))
            return EquipmentChangeResult.Rejected(this, "equipment.slot.not-found");

        var hasDefinitionAssignment = _assignments.Any(assignment => assignment.SlotId == normalizedSlotId);
        var hasInstanceAssignment = _instanceAssignments.Any(assignment => assignment.SlotId == normalizedSlotId);
        if (!hasDefinitionAssignment && !hasInstanceAssignment)
            return EquipmentChangeResult.Rejected(this, "equipment.slot.empty");

        return EquipmentChangeResult.Accepted(new EquipmentState(
            _slots,
            _assignments.Where(assignment => assignment.SlotId != normalizedSlotId),
            _instanceAssignments.Where(assignment => assignment.SlotId != normalizedSlotId)));
    }

    private EquipmentSlotDefinition? FindAvailableSlot(string slotId, out string? failure)
    {
        if (string.IsNullOrWhiteSpace(slotId))
        {
            failure = "equipment.slot-id.invalid";
            return null;
        }

        var normalizedSlotId = slotId.Trim();
        var slot = _slots.FirstOrDefault(candidate => candidate.Id == normalizedSlotId);
        if (slot is null)
        {
            failure = "equipment.slot.not-found";
            return null;
        }

        if (_assignments.Any(assignment => assignment.SlotId == slot.Id)
            || _instanceAssignments.Any(assignment => assignment.SlotId == slot.Id))
        {
            failure = "equipment.slot.occupied";
            return null;
        }

        failure = null;
        return slot;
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
