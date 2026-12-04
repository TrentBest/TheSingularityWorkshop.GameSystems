using SingularityWorkshop.GameSystems.Inventory;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Inventory;

public sealed class InventoryInstanceTests
{
    private static ItemDefinition Sword() =>
        new("weapon.sword", "Sword", 3m, 2m, ["weapon"]);

    [Fact]
    public void TryAddInstance_AddsIndividualIdentityAndCountsCapacity()
    {
        var inventory = InventoryState.Empty(new InventoryCapacity(10m, 10m));
        var item = new ItemInstance("sword-001", Sword());

        var result = inventory.TryAddInstance(item);

        Assert.True(result.Succeeded);
        Assert.Empty(inventory.Instances);
        Assert.Same(item, Assert.Single(result.State.Instances));
        Assert.Equal(3m, result.State.CurrentMass);
        Assert.Equal(2m, result.State.CurrentVolume);
        Assert.Equal(7m, result.State.RemainingMass);
    }

    [Fact]
    public void TryAddInstance_RejectsDuplicateIdEvenWhenObjectDiffers()
    {
        var definition = Sword();
        var first = new ItemInstance("sword-001", definition);
        var second = new ItemInstance("sword-001", Sword());
        var inventory = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(first).State;

        var result = inventory.TryAddInstance(second);

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.item-instance.duplicate", result.DiagnosticCode);
        Assert.Same(inventory, result.State);
        Assert.Same(first, Assert.Single(result.State.Instances));
    }

    [Fact]
    public void TryAddInstance_RejectsCapacityOverflowWithoutChangingSnapshot()
    {
        var inventory = InventoryState.Empty(new InventoryCapacity(2m, 10m));
        var item = new ItemInstance("sword-001", Sword());

        var result = inventory.TryAddInstance(item);

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.capacity.mass-exceeded", result.DiagnosticCode);
        Assert.Same(inventory, result.State);
    }

    [Fact]
    public void TryAddInstance_CombinesInstanceAndStackCapacity()
    {
        var ore = new ItemDefinition("ore.iron", "Iron Ore", 2m, 1m);
        var inventory = InventoryState.Empty(new InventoryCapacity(4m, 10m))
            .TryAdd(ore).State;

        var result = inventory.TryAddInstance(new ItemInstance("sword-001", Sword()));

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.capacity.mass-exceeded", result.DiagnosticCode);
        Assert.Same(inventory, result.State);
    }

    [Fact]
    public void TryRemoveInstance_RemovesExactInstanceFromNewSnapshot()
    {
        var item = new ItemInstance("sword-001", Sword());
        var inventory = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(item).State;

        var result = inventory.TryRemoveInstance(" sword-001 ");

        Assert.True(result.Succeeded);
        Assert.Same(item, result.Instance);
        Assert.Single(inventory.Instances);
        Assert.Empty(result.State.Instances);
        Assert.Equal(0m, result.State.CurrentMass);
    }

    [Fact]
    public void TryRemoveInstance_RejectsUnknownIdWithoutChangingSnapshot()
    {
        var inventory = InventoryState.Empty(new InventoryCapacity(10m, 10m));

        var result = inventory.TryRemoveInstance("missing");

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.item-instance.not-found", result.DiagnosticCode);
        Assert.Same(inventory, result.State);
    }

    [Fact]
    public void TryTransferInstanceTo_MovesExactInstanceAcrossSnapshots()
    {
        var item = new ItemInstance("sword-001", Sword());
        var source = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(item).State;
        var destination = InventoryState.Empty(new InventoryCapacity(10m, 10m));

        var result = source.TryTransferInstanceTo(destination, "sword-001");

        Assert.True(result.Succeeded);
        Assert.Empty(result.Source.Instances);
        Assert.Same(item, Assert.Single(result.Destination.Instances));
        Assert.Same(item, Assert.Single(source.Instances));
        Assert.Empty(destination.Instances);
    }

    [Fact]
    public void TryTransferInstanceTo_RejectsDuplicateDestinationIdentityAtomically()
    {
        var item = new ItemInstance("sword-001", Sword());
        var source = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(item).State;
        var destination = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(new ItemInstance("sword-001", Sword())).State;

        var result = source.TryTransferInstanceTo(destination, "sword-001");

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.transfer.destination.item-instance.duplicate", result.DiagnosticCode);
        Assert.Same(source, result.Source);
        Assert.Same(destination, result.Destination);
    }

    [Fact]
    public void TryTransferInstanceTo_RejectsDestinationCapacityAtomically()
    {
        var item = new ItemInstance("sword-001", Sword());
        var source = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAddInstance(item).State;
        var destination = InventoryState.Empty(new InventoryCapacity(2m, 10m));

        var result = source.TryTransferInstanceTo(destination, "sword-001");

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.transfer.destination.capacity.mass-exceeded", result.DiagnosticCode);
        Assert.Same(source, result.Source);
        Assert.Same(destination, result.Destination);
    }
}
