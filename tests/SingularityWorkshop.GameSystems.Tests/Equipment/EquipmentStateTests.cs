using SingularityWorkshop.GameSystems.Equipment;
using SingularityWorkshop.GameSystems.Inventory;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Equipment;

public sealed class EquipmentStateTests
{
    private static EquipmentSlotDefinition MainHand() =>
        new("hand.main", "Main hand", ["weapon", "tool"]);

    [Fact]
    public void TryEquip_AssignsCompatibleItemToNewSnapshot()
    {
        var slot = MainHand();
        var state = EquipmentState.Empty([slot]);
        var sword = new ItemDefinition("weapon.sword", "Sword", 3m, 2m, ["weapon", "melee"]);

        var result = state.TryEquip("hand.main", sword);

        Assert.True(result.Succeeded);
        Assert.Empty(state.Assignments);
        var assignment = Assert.Single(result.State.Assignments);
        Assert.Equal("hand.main", assignment.SlotId);
        Assert.Same(sword, assignment.Item);
    }

    [Fact]
    public void TryEquip_RejectsIncompatibleItemWithoutChangingSnapshot()
    {
        var state = EquipmentState.Empty([MainHand()]);
        var armor = new ItemDefinition("armor.helm", "Helmet", 2m, 1m, ["armor", "head"]);

        var result = state.TryEquip("hand.main", armor);

        Assert.False(result.Succeeded);
        Assert.Equal("equipment.item.incompatible", result.DiagnosticCode);
        Assert.Same(state, result.State);
        Assert.Empty(state.Assignments);
    }

    [Fact]
    public void TryEquip_RejectsUnknownSlotWithoutChangingSnapshot()
    {
        var state = EquipmentState.Empty([MainHand()]);
        var sword = new ItemDefinition("weapon.sword", "Sword", 3m, 2m, ["weapon"]);

        var result = state.TryEquip("hand.off", sword);

        Assert.False(result.Succeeded);
        Assert.Equal("equipment.slot.not-found", result.DiagnosticCode);
        Assert.Same(state, result.State);
    }

    [Fact]
    public void TryEquip_RejectsOccupiedSlotWithoutImplicitReplacement()
    {
        var state = EquipmentState.Empty([MainHand()]);
        var sword = new ItemDefinition("weapon.sword", "Sword", 3m, 2m, ["weapon"]);
        var axe = new ItemDefinition("weapon.axe", "Axe", 4m, 2m, ["weapon"]);
        var equipped = state.TryEquip("hand.main", sword).State;

        var result = equipped.TryEquip("hand.main", axe);

        Assert.False(result.Succeeded);
        Assert.Equal("equipment.slot.occupied", result.DiagnosticCode);
        Assert.Same(equipped, result.State);
        Assert.Same(sword, Assert.Single(result.State.Assignments).Item);
    }

    [Fact]
    public void TryUnequip_RemovesAssignmentFromNewSnapshot()
    {
        var state = EquipmentState.Empty([MainHand()]);
        var sword = new ItemDefinition("weapon.sword", "Sword", 3m, 2m, ["weapon"]);
        var equipped = state.TryEquip("hand.main", sword).State;

        var result = equipped.TryUnequip("hand.main");

        Assert.True(result.Succeeded);
        Assert.Single(equipped.Assignments);
        Assert.Empty(result.State.Assignments);
    }

    [Fact]
    public void TryUnequip_RejectsEmptySlotWithoutChangingSnapshot()
    {
        var state = EquipmentState.Empty([MainHand()]);

        var result = state.TryUnequip("hand.main");

        Assert.False(result.Succeeded);
        Assert.Equal("equipment.slot.empty", result.DiagnosticCode);
        Assert.Same(state, result.State);
    }

    [Fact]
    public void Empty_RejectsDuplicateSlotIdentifiers()
    {
        var first = MainHand();
        var duplicate = new EquipmentSlotDefinition("hand.main", "Alternate main hand", ["weapon"]);

        var exception = Assert.Throws<ArgumentException>(() =>
            EquipmentState.Empty([first, duplicate]));

        Assert.Contains("Duplicate equipment slot identifier", exception.Message);
    }

    [Fact]
    public void SlotDefinition_NormalizesAcceptedTags()
    {
        var slot = new EquipmentSlotDefinition("hand.main", "Main hand",
            ["weapon", " tool ", "weapon", ""]);

        Assert.Equal(new[] { "tool", "weapon" }, slot.AcceptedTags);
    }
}
