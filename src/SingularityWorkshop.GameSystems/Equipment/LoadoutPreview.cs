using System.Collections.ObjectModel;

namespace SingularityWorkshop.GameSystems.Equipment;

/// <summary>
/// Read-only before/after inspection of an immutable loadout proposal. A preview
/// never adopts the proposed state; the consuming Experience remains authoritative.
/// </summary>
public sealed class LoadoutPreview
{
    private LoadoutPreview(LoadoutState original, LoadoutChangeResult change)
    {
        Original = original;
        Proposed = change.State;
        Succeeded = change.Succeeded;
        DiagnosticCode = change.DiagnosticCode;

        InventoryMassBefore = original.Inventory.CurrentMass;
        InventoryMassAfter = Proposed.Inventory.CurrentMass;
        InventoryVolumeBefore = original.Inventory.CurrentVolume;
        InventoryVolumeAfter = Proposed.Inventory.CurrentVolume;
        EquippedInstanceIdsBefore = Array.AsReadOnly(original.Equipment.InstanceAssignments
            .Select(assignment => assignment.Item.Id).Order(StringComparer.Ordinal).ToArray());
        EquippedInstanceIdsAfter = Array.AsReadOnly(Proposed.Equipment.InstanceAssignments
            .Select(assignment => assignment.Item.Id).Order(StringComparer.Ordinal).ToArray());
    }

    public LoadoutState Original { get; }
    public LoadoutState Proposed { get; }
    public bool Succeeded { get; }
    public string? DiagnosticCode { get; }
    public decimal InventoryMassBefore { get; }
    public decimal InventoryMassAfter { get; }
    public decimal InventoryMassDelta => InventoryMassAfter - InventoryMassBefore;
    public decimal InventoryVolumeBefore { get; }
    public decimal InventoryVolumeAfter { get; }
    public decimal InventoryVolumeDelta => InventoryVolumeAfter - InventoryVolumeBefore;
    public IReadOnlyList<string> EquippedInstanceIdsBefore { get; }
    public IReadOnlyList<string> EquippedInstanceIdsAfter { get; }

    /// <summary>Previews moving one identified inventory item into an equipment slot.</summary>
    public static LoadoutPreview EquipFromInventory(
        LoadoutState loadout, string slotId, string instanceId)
    {
        ArgumentNullException.ThrowIfNull(loadout);
        return new LoadoutPreview(loadout, loadout.TryEquipFromInventory(slotId, instanceId));
    }

    /// <summary>Previews applying wear to an identified carried or equipped item without adopting the proposal.</summary>
    public static LoadoutPreview ApplyWear(
        LoadoutState loadout, string instanceId, decimal amount)
    {
        ArgumentNullException.ThrowIfNull(loadout);
        return new LoadoutPreview(loadout, loadout.TryApplyWear(instanceId, amount));
    }

    /// <summary>Previews returning an identified equipment assignment to inventory.</summary>
    public static LoadoutPreview UnequipToInventory(LoadoutState loadout, string slotId)
    {
        ArgumentNullException.ThrowIfNull(loadout);
        return new LoadoutPreview(loadout, loadout.TryUnequipToInventory(slotId));
    }
}
