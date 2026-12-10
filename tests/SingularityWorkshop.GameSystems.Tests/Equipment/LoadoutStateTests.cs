using SingularityWorkshop.GameSystems.Equipment;
using SingularityWorkshop.GameSystems.Inventory;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Equipment;

public sealed class LoadoutStateTests
{
    private static ItemDefinition SwordDefinition() =>
        new("weapon.sword", "Sword", 3m, 2m, ["weapon"]);

    private static EquipmentState EmptyEquipment() =>
        EquipmentState.Empty([
            new EquipmentSlotDefinition("hand.main", "Main hand", ["weapon"])
        ]);

    [Fact]
    public void Create_RejectsInstancePresentInInventoryAndEquipment()
    {
        var item = new ItemInstance("sword-001", SwordDefinition());
        var inventory = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(item).State;
        var equipment = EmptyEquipment().TryEquipInstance("hand.main", item).State;

        var exception = Assert.Throws<ArgumentException>(() =>
            LoadoutState.Create(inventory, equipment));

        Assert.Contains("cannot be both in inventory and equipped", exception.Message);
    }

    [Fact]
    public void TryEquipFromInventory_AtomicallyMovesInstanceIntoEquipment()
    {
        var item = new ItemInstance("sword-001", SwordDefinition());
        var inventory = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(item).State;
        var equipment = EmptyEquipment();
        var loadout = LoadoutState.Create(inventory, equipment);

        var result = loadout.TryEquipFromInventory("hand.main", "sword-001");

        Assert.True(result.Succeeded);
        Assert.Empty(result.State.Inventory.Instances);
        Assert.Same(item, Assert.Single(result.State.Equipment.InstanceAssignments).Item);
        Assert.Single(loadout.Inventory.Instances);
        Assert.Empty(loadout.Equipment.InstanceAssignments);
    }

    [Fact]
    public void TryEquipFromInventory_RejectsIncompatibleSlotWithoutPartialRemoval()
    {
        var item = new ItemInstance("sword-001", SwordDefinition());
        var inventory = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(item).State;
        var equipment = EquipmentState.Empty([
            new EquipmentSlotDefinition("head", "Head", ["armor.head"])
        ]);
        var loadout = LoadoutState.Create(inventory, equipment);

        var result = loadout.TryEquipFromInventory("head", "sword-001");

        Assert.False(result.Succeeded);
        Assert.Equal("equipment.item.incompatible", result.DiagnosticCode);
        Assert.Same(loadout, result.State);
        Assert.Same(item, Assert.Single(result.State.Inventory.Instances));
        Assert.Empty(result.State.Equipment.InstanceAssignments);
    }

    [Fact]
    public void TryEquipFromInventory_RejectsMissingInstanceWithoutChangingLoadout()
    {
        var loadout = LoadoutState.Create(
            InventoryState.Empty(new InventoryCapacity(10m, 10m)),
            EmptyEquipment());

        var result = loadout.TryEquipFromInventory("hand.main", "missing");

        Assert.False(result.Succeeded);
        Assert.Equal("loadout.inventory.item-instance.not-found", result.DiagnosticCode);
        Assert.Same(loadout, result.State);
    }

    [Fact]
    public void TryUnequipToInventory_AtomicallyReturnsSameInstanceToInventory()
    {
        var item = new ItemInstance("sword-001", SwordDefinition());
        var equipment = EmptyEquipment().TryEquipInstance("hand.main", item).State;
        var loadout = LoadoutState.Create(
            InventoryState.Empty(new InventoryCapacity(10m, 10m)),
            equipment);

        var result = loadout.TryUnequipToInventory("hand.main");

        Assert.True(result.Succeeded);
        Assert.Same(item, Assert.Single(result.State.Inventory.Instances));
        Assert.Empty(result.State.Equipment.InstanceAssignments);
        Assert.Empty(loadout.Inventory.Instances);
        Assert.Single(loadout.Equipment.InstanceAssignments);
    }

    [Fact]
    public void TryUnequipToInventory_RejectsCapacityOverflowWithoutUnequipping()
    {
        var item = new ItemInstance("sword-001", SwordDefinition());
        var equipment = EmptyEquipment().TryEquipInstance("hand.main", item).State;
        var ore = new ItemDefinition("ore.iron", "Iron Ore", 2m, 1m);
        var inventory = InventoryState.Empty(new InventoryCapacity(4m, 10m))
            .TryAdd(ore).State;
        var loadout = LoadoutState.Create(inventory, equipment);

        var result = loadout.TryUnequipToInventory("hand.main");

        Assert.False(result.Succeeded);
        Assert.Equal("loadout.inventory.capacity.mass-exceeded", result.DiagnosticCode);
        Assert.Same(loadout, result.State);
        Assert.Empty(result.State.Inventory.Instances);
        Assert.Single(result.State.Equipment.InstanceAssignments);
    }

    [Fact]
    public void TryUnequipToInventory_RejectsDefinitionOnlyAssignment()
    {
        var equipment = EmptyEquipment()
            .TryEquip("hand.main", SwordDefinition()).State;
        var loadout = LoadoutState.Create(
            InventoryState.Empty(new InventoryCapacity(10m, 10m)),
            equipment);

        var result = loadout.TryUnequipToInventory("hand.main");

        Assert.False(result.Succeeded);
        Assert.Equal("loadout.equipment.item-instance.not-found", result.DiagnosticCode);
        Assert.Same(loadout, result.State);
        Assert.Single(result.State.Equipment.Assignments);
    }

    [Fact]
    public void TryApplyWear_ReplacesCarriedItemInNewLoadoutSnapshot()
    {
        var definition = new ItemDefinition(
            "weapon.sword", "Sword", 3m, 2m, ["weapon"], maximumDurability: 20m);
        var item = new ItemInstance("sword-001", definition);
        var inventory = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(item).State;
        var loadout = LoadoutState.Create(inventory, EmptyEquipment());

        var result = loadout.TryApplyWear("sword-001", 5m);

        Assert.True(result.Succeeded);
        var replacement = Assert.Single(result.State.Inventory.Instances);
        Assert.NotSame(item, replacement);
        Assert.Equal(item.Id, replacement.Id);
        Assert.Equal(15m, replacement.CurrentDurability);
        Assert.Equal(20m, Assert.Single(loadout.Inventory.Instances).CurrentDurability);
    }

    [Fact]
    public void TryApplyWear_ReplacesEquippedItemAndPreservesItsSlot()
    {
        var definition = new ItemDefinition(
            "weapon.sword", "Sword", 3m, 2m, ["weapon"], maximumDurability: 20m);
        var item = new ItemInstance("sword-001", definition);
        var equipment = EmptyEquipment().TryEquipInstance("hand.main", item).State;
        var loadout = LoadoutState.Create(
            InventoryState.Empty(new InventoryCapacity(10m, 10m)), equipment);

        var result = loadout.TryApplyWear("sword-001", 7m);

        Assert.True(result.Succeeded);
        var assignment = Assert.Single(result.State.Equipment.InstanceAssignments);
        Assert.Equal("hand.main", assignment.SlotId);
        Assert.NotSame(item, assignment.Item);
        Assert.Equal(item.Id, assignment.Item.Id);
        Assert.Equal(13m, assignment.Item.CurrentDurability);
        Assert.Same(item, Assert.Single(loadout.Equipment.InstanceAssignments).Item);
    }

    [Fact]
    public void TryApplyWear_RejectsUnknownOrUntrackedItemsWithoutChangingLoadout()
    {
        var item = new ItemInstance("ore-001",
            new ItemDefinition("ore.iron", "Iron Ore", 2m, 1m));
        var inventory = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(item).State;
        var loadout = LoadoutState.Create(inventory, EmptyEquipment());

        var unknown = loadout.TryApplyWear("missing", 1m);
        var untracked = loadout.TryApplyWear("ore-001", 1m);

        Assert.False(unknown.Succeeded);
        Assert.Equal("loadout.item-instance.not-found", unknown.DiagnosticCode);
        Assert.Same(loadout, unknown.State);
        Assert.False(untracked.Succeeded);
        Assert.Equal("inventory.item-instance.durability.not-tracked", untracked.DiagnosticCode);
        Assert.Same(loadout, untracked.State);
    }
}
