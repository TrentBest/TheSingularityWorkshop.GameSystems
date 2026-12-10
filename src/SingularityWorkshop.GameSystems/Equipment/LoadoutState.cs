namespace SingularityWorkshop.GameSystems.Equipment;

/// <summary>
/// Immutable composition of an inventory snapshot and its equipment snapshot.
/// An instance is either in inventory custody or equipped, never both.
/// This is a local mechanics boundary; it does not establish persistent-world ownership.
/// </summary>
public sealed class LoadoutState
{
    private LoadoutState(Inventory.InventoryState inventory, EquipmentState equipment)
    {
        Inventory = inventory;
        Equipment = equipment;
    }

    public Inventory.InventoryState Inventory { get; }
    public EquipmentState Equipment { get; }

    /// <summary>
    /// Creates a loadout only when no individual item identity is simultaneously
    /// present in inventory and equipment.
    /// </summary>
    public static LoadoutState Create(
        Inventory.InventoryState inventory,
        EquipmentState equipment)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(equipment);

        var inventoryIds = inventory.Instances
            .Select(instance => instance.Id)
            .ToHashSet(StringComparer.Ordinal);
        var duplicatedId = equipment.InstanceAssignments
            .Select(assignment => assignment.Item.Id)
            .FirstOrDefault(inventoryIds.Contains);

        if (duplicatedId is not null)
        {
            throw new ArgumentException(
                $"Item instance '{duplicatedId}' cannot be both in inventory and equipped.",
                nameof(equipment));
        }

        return new LoadoutState(inventory, equipment);
    }

    /// <summary>
    /// Atomically removes an identified item from inventory and assigns it to an
    /// equipment slot. If either operation is rejected, this original loadout is returned.
    /// </summary>
    public LoadoutChangeResult TryEquipFromInventory(string slotId, string instanceId)
    {
        if (string.IsNullOrWhiteSpace(instanceId))
            return LoadoutChangeResult.Rejected(this, "loadout.inventory.item-instance-id.invalid");

        var normalizedId = instanceId.Trim();
        var instance = Inventory.Instances.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, normalizedId, StringComparison.Ordinal));

        if (instance is null)
            return LoadoutChangeResult.Rejected(this, "loadout.inventory.item-instance.not-found");

        var inventoryRemoval = Inventory.TryRemoveInstance(normalizedId);
        if (!inventoryRemoval.Succeeded)
            return LoadoutChangeResult.Rejected(this, inventoryRemoval.DiagnosticCode!);

        var equipmentChange = Equipment.TryEquipInstance(slotId, instance);
        if (!equipmentChange.Succeeded)
            return LoadoutChangeResult.Rejected(this, equipmentChange.DiagnosticCode!);

        return LoadoutChangeResult.Accepted(
            new LoadoutState(inventoryRemoval.State, equipmentChange.State));
    }

    /// <summary>
    /// Proposes wear against an identified item wherever it currently resides in this
    /// loadout. The replacement is adopted into a new inventory or equipment snapshot;
    /// rejection preserves the exact original loadout.
    /// </summary>
    public LoadoutChangeResult TryApplyWear(string instanceId, decimal amount)
    {
        if (string.IsNullOrWhiteSpace(instanceId))
            return LoadoutChangeResult.Rejected(this, "loadout.item-instance-id.invalid");

        var normalizedId = instanceId.Trim();
        var inventoryItem = Inventory.Instances.FirstOrDefault(item =>
            string.Equals(item.Id, normalizedId, StringComparison.Ordinal));
        if (inventoryItem is not null)
        {
            var wear = inventoryItem.TryApplyWear(amount);
            if (!wear.Succeeded)
                return LoadoutChangeResult.Rejected(this, wear.DiagnosticCode!);

            var replacement = Inventory.TryReplaceInstance(wear.Instance);
            if (!replacement.Succeeded)
                return LoadoutChangeResult.Rejected(this, replacement.DiagnosticCode!);

            return LoadoutChangeResult.Accepted(new LoadoutState(replacement.State, Equipment));
        }

        var equipmentItem = Equipment.InstanceAssignments.FirstOrDefault(assignment =>
            string.Equals(assignment.Item.Id, normalizedId, StringComparison.Ordinal));
        if (equipmentItem is not null)
        {
            var wear = equipmentItem.Item.TryApplyWear(amount);
            if (!wear.Succeeded)
                return LoadoutChangeResult.Rejected(this, wear.DiagnosticCode!);

            var replacement = Equipment.TryReplaceInstance(wear.Instance);
            if (!replacement.Succeeded)
                return LoadoutChangeResult.Rejected(this, replacement.DiagnosticCode!);

            return LoadoutChangeResult.Accepted(new LoadoutState(Inventory, replacement.State));
        }

        return LoadoutChangeResult.Rejected(this, "loadout.item-instance.not-found");
    }

    /// <summary>
    /// Atomically removes an identity-aware equipment assignment and returns that
    /// exact item instance to inventory. Capacity failure leaves the item equipped.
    /// </summary>
    public LoadoutChangeResult TryUnequipToInventory(string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId))
            return LoadoutChangeResult.Rejected(this, "equipment.slot-id.invalid");

        var normalizedSlotId = slotId.Trim();
        var assignment = Equipment.InstanceAssignments.FirstOrDefault(candidate =>
            string.Equals(candidate.SlotId, normalizedSlotId, StringComparison.Ordinal));

        if (assignment is null)
        {
            var equipmentCheck = Equipment.TryUnequip(normalizedSlotId);
            if (!equipmentCheck.Succeeded)
                return LoadoutChangeResult.Rejected(this, equipmentCheck.DiagnosticCode!);

            return LoadoutChangeResult.Rejected(this, "loadout.equipment.item-instance.not-found");
        }

        var equipmentChange = Equipment.TryUnequip(normalizedSlotId);
        if (!equipmentChange.Succeeded)
            return LoadoutChangeResult.Rejected(this, equipmentChange.DiagnosticCode!);

        var inventoryAdd = Inventory.TryAddInstance(assignment.Item);
        if (!inventoryAdd.Succeeded)
        {
            return LoadoutChangeResult.Rejected(
                this,
                $"loadout.{inventoryAdd.DiagnosticCode}");
        }

        return LoadoutChangeResult.Accepted(
            new LoadoutState(inventoryAdd.State, equipmentChange.State));
    }
}

/// <summary>Structured outcome for an atomic inventory/equipment loadout proposal.</summary>
public sealed record LoadoutChangeResult
{
    private LoadoutChangeResult(bool succeeded, LoadoutState state, string? diagnosticCode)
    {
        Succeeded = succeeded;
        State = state;
        DiagnosticCode = diagnosticCode;
    }

    public bool Succeeded { get; }
    public LoadoutState State { get; }
    public string? DiagnosticCode { get; }

    internal static LoadoutChangeResult Accepted(LoadoutState state) =>
        new(true, state, null);

    internal static LoadoutChangeResult Rejected(LoadoutState unchangedState, string diagnosticCode) =>
        new(false, unchangedState, diagnosticCode);
}
