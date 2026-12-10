using SingularityWorkshop.GameSystems.Inventory;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Inventory;

public sealed class ItemDefinitionTests
{
    [Fact]
    public void Constructor_NormalizesAndExposesMaterialDurabilityAndFunctionalProperties()
    {
        var definition = new ItemDefinition(
            " weapon.sword ",
            " Sword ",
            3m,
            2m,
            [" weapon ", "weapon"],
            " iron ",
            100m,
            [
                new KeyValuePair<string, decimal>("damage", 12m),
                new KeyValuePair<string, decimal>("reach", 2m)
            ]);

        Assert.Equal("weapon.sword", definition.Id);
        Assert.Equal("iron", definition.MaterialId);
        Assert.Equal(100m, definition.MaximumDurability);
        Assert.Equal(new[] { "weapon" }, definition.Tags);
        Assert.Equal(12m, definition.FunctionalProperties["damage"]);
        Assert.Equal(2m, definition.FunctionalProperties["reach"]);
        Assert.Equal(new[] { "damage", "reach" }, definition.FunctionalProperties.Keys);
    }

    [Fact]
    public void Constructor_RejectsInvalidDurabilityAndDuplicateFunctionalProperty()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ItemDefinition("tool.hammer", "Hammer", 2m, 1m, maximumDurability: 0m));

        Assert.Throws<ArgumentException>(() =>
            new ItemDefinition(
                "tool.hammer",
                "Hammer",
                2m,
                1m,
                functionalProperties:
                [
                    new KeyValuePair<string, decimal>("impact", 1m),
                    new KeyValuePair<string, decimal>("impact", 2m)
                ]));
    }

    [Fact]
    public void Inventory_RejectsSameItemIdWhenFunctionalDefinitionDiffers()
    {
        var first = new ItemDefinition(
            "weapon.sword", "Sword", 3m, 2m,
            materialId: "iron",
            functionalProperties: [new KeyValuePair<string, decimal>("damage", 10m)]);
        var changed = new ItemDefinition(
            "weapon.sword", "Sword", 3m, 2m,
            materialId: "steel",
            functionalProperties: [new KeyValuePair<string, decimal>("damage", 12m)]);
        var inventory = InventoryState.Empty(new InventoryCapacity(20m, 20m)).TryAdd(first).State;

        var result = inventory.TryAdd(changed);

        Assert.False(result.Succeeded);
        Assert.Equal("inventory.item-definition.conflict", result.DiagnosticCode);
        Assert.Same(inventory, result.State);
    }

    [Fact]
    public void ItemInstance_WearReturnsNewIdentityPreservingSnapshotAndClampsAtZero()
    {
        var definition = new ItemDefinition(
            "weapon.sword", "Sword", 3m, 2m, maximumDurability: 20m);
        var original = new ItemInstance("sword-001", definition);

        var worn = original.TryApplyWear(7m);
        var broken = worn.Instance.TryApplyWear(99m);

        Assert.True(worn.Succeeded);
        Assert.NotSame(original, worn.Instance);
        Assert.Equal(original.Id, worn.Instance.Id);
        Assert.Equal(13m, worn.Instance.CurrentDurability);
        Assert.Equal(20m, original.CurrentDurability);
        Assert.True(broken.Succeeded);
        Assert.Equal(0m, broken.Instance.CurrentDurability);
    }

    [Fact]
    public void ItemInstance_WearRejectsUntrackedAndInvalidWearWithoutChangingOriginal()
    {
        var untracked = new ItemInstance("ore-001", new ItemDefinition("ore.iron", "Iron Ore", 2m, 1m));
        var invalid = new ItemInstance("sword-001",
            new ItemDefinition("weapon.sword", "Sword", 3m, 2m, maximumDurability: 20m));

        var untrackedResult = untracked.TryApplyWear(1m);
        var invalidResult = invalid.TryApplyWear(0m);

        Assert.False(untrackedResult.Succeeded);
        Assert.Equal("inventory.item-instance.durability.not-tracked", untrackedResult.DiagnosticCode);
        Assert.Same(untracked, untrackedResult.Instance);
        Assert.False(invalidResult.Succeeded);
        Assert.Equal("inventory.item-instance.wear.invalid", invalidResult.DiagnosticCode);
        Assert.Same(invalid, invalidResult.Instance);
    }
}
