using SingularityWorkshop.GameSystems.Equipment;
using SingularityWorkshop.GameSystems.Inventory;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Equipment;

public sealed class LoadoutPreviewTests
{
    private static ItemDefinition Sword() =>
        new("weapon.sword", "Sword", 3m, 2m, ["weapon"]);

    private static EquipmentState EmptyEquipment() =>
        EquipmentState.Empty([new EquipmentSlotDefinition("hand.main", "Main hand", ["weapon"])]);

    [Fact]
    public void EquipPreview_ExposesBeforeAndAfterWithoutAdoptingProposal()
    {
        var sword = new ItemInstance("sword-001", Sword());
        var inventory = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(sword).State;
        var loadout = LoadoutState.Create(inventory, EmptyEquipment());

        var preview = LoadoutPreview.EquipFromInventory(loadout, "hand.main", "sword-001");

        Assert.True(preview.Succeeded);
        Assert.Same(loadout, preview.Original);
        Assert.NotSame(loadout, preview.Proposed);
        Assert.Equal(3m, preview.InventoryMassBefore);
        Assert.Equal(0m, preview.InventoryMassAfter);
        Assert.Equal(-3m, preview.InventoryMassDelta);
        Assert.Equal(2m, preview.InventoryVolumeBefore);
        Assert.Equal(0m, preview.InventoryVolumeAfter);
        Assert.Equal(new[] { "sword-001" }, preview.EquippedInstanceIdsAfter);
        Assert.Empty(loadout.Equipment.InstanceAssignments);
        Assert.Single(loadout.Inventory.Instances);
    }

    [Fact]
    public void UnequipPreview_ExposesCapacityImpactAndPreservesOriginal()
    {
        var sword = new ItemInstance("sword-001", Sword());
        var equipped = EmptyEquipment().TryEquipInstance("hand.main", sword).State;
        var loadout = LoadoutState.Create(
            InventoryState.Empty(new InventoryCapacity(10m, 10m)), equipped);

        var preview = LoadoutPreview.UnequipToInventory(loadout, "hand.main");

        Assert.True(preview.Succeeded);
        Assert.Equal(0m, preview.InventoryMassBefore);
        Assert.Equal(3m, preview.InventoryMassAfter);
        Assert.Equal(3m, preview.InventoryMassDelta);
        Assert.Equal(new[] { "sword-001" }, preview.EquippedInstanceIdsBefore);
        Assert.Empty(preview.EquippedInstanceIdsAfter);
        Assert.Single(loadout.Equipment.InstanceAssignments);
        Assert.Empty(loadout.Inventory.Instances);
    }

    [Fact]
    public void RejectedPreview_ReportsDiagnosticAndUnchangedProposal()
    {
        var loadout = LoadoutState.Create(
            InventoryState.Empty(new InventoryCapacity(10m, 10m)), EmptyEquipment());

        var preview = LoadoutPreview.EquipFromInventory(loadout, "hand.main", "missing");

        Assert.False(preview.Succeeded);
        Assert.Equal("loadout.inventory.item-instance.not-found", preview.DiagnosticCode);
        Assert.Same(loadout, preview.Proposed);
        Assert.Equal(0m, preview.InventoryMassDelta);
        Assert.Empty(preview.EquippedInstanceIdsAfter);
    }

    [Fact]
    public void PreviewCollectionsAreReadOnlySnapshots()
    {
        var sword = new ItemInstance("sword-001", Sword());
        var loadout = LoadoutState.Create(
            InventoryState.Empty(new InventoryCapacity(10m, 10m)).TryAddInstance(sword).State,
            EmptyEquipment());

        var preview = LoadoutPreview.EquipFromInventory(loadout, "hand.main", sword.Id);

        Assert.IsAssignableFrom<IReadOnlyList<string>>(preview.EquippedInstanceIdsBefore);
        Assert.Empty(preview.EquippedInstanceIdsBefore);
        Assert.Equal(new[] { sword.Id }, preview.EquippedInstanceIdsAfter);
    }

    [Fact]
    public void WearPreview_ExposesConditionReplacementWithoutAdoptingProposal()
    {
        var definition = new ItemDefinition(
            "weapon.sword", "Sword", 3m, 2m, ["weapon"], maximumDurability: 20m);
        var sword = new ItemInstance("sword-001", definition);
        var loadout = LoadoutState.Create(
            InventoryState.Empty(new InventoryCapacity(10m, 10m)).TryAddInstance(sword).State,
            EmptyEquipment());

        var preview = LoadoutPreview.ApplyWear(loadout, sword.Id, 5m);

        Assert.True(preview.Succeeded);
        Assert.Same(loadout, preview.Original);
        Assert.NotSame(loadout, preview.Proposed);
        Assert.Equal(15m, Assert.Single(preview.Proposed.Inventory.Instances).CurrentDurability);
        Assert.Equal(20m, Assert.Single(loadout.Inventory.Instances).CurrentDurability);
        Assert.Equal(0m, preview.InventoryMassDelta);
        Assert.Empty(preview.EquippedInstanceIdsAfter);
    }

    [Fact]
    public void RejectedWearPreview_PreservesOriginalLoadout()
    {
        var sword = new ItemInstance("sword-001", Sword());
        var loadout = LoadoutState.Create(
            InventoryState.Empty(new InventoryCapacity(10m, 10m)).TryAddInstance(sword).State,
            EmptyEquipment());

        var preview = LoadoutPreview.ApplyWear(loadout, sword.Id, 1m);

        Assert.False(preview.Succeeded);
        Assert.Equal("inventory.item-instance.durability.not-tracked", preview.DiagnosticCode);
        Assert.Same(loadout, preview.Proposed);
        Assert.Same(sword, Assert.Single(preview.Proposed.Inventory.Instances));
    }
}
