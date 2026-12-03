using SingularityWorkshop.GameSystems.Inventory;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Inventory;

public sealed class InventoryStateTests
{
    [Fact]
    public void TryAdd_CreatesNewSnapshotAndAggregatesMatchingItems()
    {
        var item = new ItemDefinition("ore.iron", "Iron Ore", 2.5m, 1.25m);
        var original = InventoryState.Empty(new InventoryCapacity(20m, 10m));

        var first = original.TryAdd(item, 2);
        var second = first.State.TryAdd(item, 3);

        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);
        Assert.Empty(original.Stacks);
        Assert.Single(second.State.Stacks);
        Assert.Equal(5, second.State.Stacks[0].Quantity);
        Assert.Equal(12.5m, second.State.CurrentMass);
        Assert.Equal(6.25m, second.State.CurrentVolume);
    }

    [Fact]
    public void TryAdd_RejectsMassOverflowWithoutChangingOriginalSnapshot()
    {
        var item = new ItemDefinition("ore.iron", "Iron Ore", 3m, 1m);
        var original = InventoryState.Empty(new InventoryCapacity(5m, 10m));

        var result = original.TryAdd(item, 2);

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.capacity.mass-exceeded", result.DiagnosticCode);
        Assert.Same(original, result.State);
        Assert.Empty(original.Stacks);
    }

    [Fact]
    public void TryAdd_RejectsVolumeOverflowWithoutChangingOriginalSnapshot()
    {
        var item = new ItemDefinition("ore.iron", "Iron Ore", 1m, 4m);
        var original = InventoryState.Empty(new InventoryCapacity(10m, 5m));

        var result = original.TryAdd(item, 2);

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.capacity.volume-exceeded", result.DiagnosticCode);
        Assert.Same(original, result.State);
    }

    [Fact]
    public void TryAdd_RejectsConflictingDefinitionForExistingIdentifier()
    {
        var originalItem = new ItemDefinition("tool.hammer", "Hammer", 2m, 1m);
        var conflictingItem = new ItemDefinition("tool.hammer", "Light Hammer", 1m, 0.5m);
        var original = InventoryState.Empty(new InventoryCapacity(10m, 10m))
            .TryAdd(originalItem).State;

        var result = original.TryAdd(conflictingItem);

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.item-definition.conflict", result.DiagnosticCode);
        Assert.Same(original, result.State);
        Assert.Equal("Hammer", result.State.Stacks[0].Item.Name);
    }

    [Fact]
    public void TryAdd_RejectsNonPositiveQuantity()
    {
        var item = new ItemDefinition("tool.hammer", "Hammer", 2m, 1m);
        var original = InventoryState.Empty(new InventoryCapacity(10m, 10m));

        var result = original.TryAdd(item, 0);

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.quantity.invalid", result.DiagnosticCode);
        Assert.Same(original, result.State);
    }

    [Fact]
    public void TryAdd_RejectsStackQuantityOverflow()
    {
        var item = new ItemDefinition("ore.iron", "Iron Ore", 1m, 1m);
        var original = InventoryState.Empty(new InventoryCapacity(int.MaxValue + 1m, int.MaxValue + 1m))
            .TryAdd(item, int.MaxValue).State;

        var result = original.TryAdd(item);

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.quantity.overflow", result.DiagnosticCode);
        Assert.Same(original, result.State);
        Assert.Equal(int.MaxValue, result.State.Stacks[0].Quantity);
    }

    [Fact]
    public void TryTransferTo_MovesQuantityAcrossNewSnapshots()
    {
        var item = new ItemDefinition("ore.iron", "Iron Ore", 2m, 1m);
        var source = InventoryState.Empty(new InventoryCapacity(20m, 20m)).TryAdd(item, 5).State;
        var destination = InventoryState.Empty(new InventoryCapacity(20m, 20m));

        var result = source.TryTransferTo(destination, "ore.iron", 2);

        Assert.True(result.Succeeded);
        Assert.Null(result.DiagnosticCode);
        Assert.Equal(3, Assert.Single(result.Source.Stacks).Quantity);
        Assert.Equal(2, Assert.Single(result.Destination.Stacks).Quantity);
        Assert.Equal(5, Assert.Single(source.Stacks).Quantity);
        Assert.Empty(destination.Stacks);
    }

    [Fact]
    public void TryTransferTo_RemovesSourceStackWhenEntireQuantityMoves()
    {
        var item = new ItemDefinition("ore.iron", "Iron Ore", 2m, 1m);
        var source = InventoryState.Empty(new InventoryCapacity(20m, 20m)).TryAdd(item, 2).State;
        var destination = InventoryState.Empty(new InventoryCapacity(20m, 20m));

        var result = source.TryTransferTo(destination, "ore.iron", 2);

        Assert.True(result.Succeeded);
        Assert.Empty(result.Source.Stacks);
        Assert.Equal(2, Assert.Single(result.Destination.Stacks).Quantity);
    }

    [Fact]
    public void TryTransferTo_RejectsDestinationCapacityWithoutChangingEitherSnapshot()
    {
        var item = new ItemDefinition("ore.iron", "Iron Ore", 2m, 1m);
        var source = InventoryState.Empty(new InventoryCapacity(20m, 20m)).TryAdd(item, 3).State;
        var destination = InventoryState.Empty(new InventoryCapacity(3m, 20m));

        var result = source.TryTransferTo(destination, "ore.iron", 2);

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.transfer.destination.capacity.mass-exceeded", result.DiagnosticCode);
        Assert.Same(source, result.Source);
        Assert.Same(destination, result.Destination);
        Assert.Equal(3, Assert.Single(source.Stacks).Quantity);
        Assert.Empty(destination.Stacks);
    }

    [Fact]
    public void TryTransferTo_RejectsInsufficientSourceQuantityWithoutChangingEitherSnapshot()
    {
        var item = new ItemDefinition("ore.iron", "Iron Ore", 2m, 1m);
        var source = InventoryState.Empty(new InventoryCapacity(20m, 20m)).TryAdd(item, 1).State;
        var destination = InventoryState.Empty(new InventoryCapacity(20m, 20m));

        var result = source.TryTransferTo(destination, "ore.iron", 2);

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.transfer.quantity.insufficient", result.DiagnosticCode);
        Assert.Same(source, result.Source);
        Assert.Same(destination, result.Destination);
    }

    [Fact]
    public void TryTransferTo_RejectsSameInventory()
    {
        var item = new ItemDefinition("ore.iron", "Iron Ore", 2m, 1m);
        var source = InventoryState.Empty(new InventoryCapacity(20m, 20m)).TryAdd(item).State;

        var result = source.TryTransferTo(source, "ore.iron");

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.transfer.same-inventory", result.DiagnosticCode);
        Assert.Same(source, result.Source);
        Assert.Same(source, result.Destination);
    }

    [Fact]
    public void ItemDefinition_NormalizesTagsDeterministically()
    {
        var item = new ItemDefinition("weapon.sword", "Sword", 3m, 2m,
            ["melee", " weapon ", "melee", ""]);

        Assert.Equal(new[] { "melee", "weapon" }, item.Tags);
    }
}
