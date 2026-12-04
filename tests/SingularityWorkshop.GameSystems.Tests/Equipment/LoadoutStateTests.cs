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
        var inventory = InventoryState.Empty(new InventoryCapacity(5m, 10m))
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
}
