using SingularityWorkshop.GameSystems.Equipment;
using SingularityWorkshop.GameSystems.Inventory;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Equipment;

public sealed class EquipmentInstanceTests
{
    private static EquipmentSlotDefinition MainHand() =>
        new("hand.main", "Main hand", ["weapon", "tool"]);

    private static EquipmentSlotDefinition OffHand() =>
        new("hand.off", "Off hand", ["weapon", "tool"]);

    private static ItemDefinition SwordDefinition() =>
        new("weapon.sword", "Sword", 3m, 2m, ["weapon", "melee"]);

    [Fact]
    public void ItemInstance_RequiresStableIdentityAndDefinition()
    {
        var definition = SwordDefinition();

        Assert.Throws<ArgumentException>(() => new ItemInstance(" ", definition));
        Assert.Throws<ArgumentNullException>(() => new ItemInstance("sword-001", null!));

        var item = new ItemInstance(" sword-001 ", definition);

        Assert.Equal("sword-001", item.Id);
        Assert.Same(definition, item.Definition);
    }

    [Fact]
    public void TryEquipInstance_PreservesIndividualIdentityInNewSnapshot()
    {
        var state = EquipmentState.Empty([MainHand()]);
        var definition = SwordDefinition();
        var item = new ItemInstance("sword-001", definition);

        var result = state.TryEquipInstance("hand.main", item);

        Assert.True(result.Succeeded);
        Assert.Empty(state.InstanceAssignments);
        var assignment = Assert.Single(result.State.InstanceAssignments);
        Assert.Equal("hand.main", assignment.SlotId);
        Assert.Same(item, assignment.Item);
        Assert.Same(definition, assignment.Item.Definition);
    }

    [Fact]
    public void TryEquipInstance_RejectsSameInstanceInAnotherSlot()
    {
        var state = EquipmentState.Empty([MainHand(), OffHand()]);
        var item = new ItemInstance("sword-001", SwordDefinition());
        var sameIdentity = new ItemInstance("sword-001", SwordDefinition());
        var equipped = state.TryEquipInstance("hand.main", item).State;

        var result = equipped.TryEquipInstance("hand.off", sameIdentity);

        Assert.False(result.Succeeded);
        Assert.Equal("equipment.item-instance.already-equipped", result.DiagnosticCode);
        Assert.Same(equipped, result.State);
        Assert.Single(result.State.InstanceAssignments);
        Assert.Equal("hand.main", Assert.Single(result.State.InstanceAssignments).SlotId);
    }

    [Fact]
    public void TryEquipInstance_RejectsOccupiedSlotWithoutChangingSnapshot()
    {
        var state = EquipmentState.Empty([MainHand()]);
        var first = new ItemInstance("sword-001", SwordDefinition());
        var second = new ItemInstance("sword-002", SwordDefinition());
        var equipped = state.TryEquipInstance("hand.main", first).State;

        var result = equipped.TryEquipInstance("hand.main", second);

        Assert.False(result.Succeeded);
        Assert.Equal("equipment.slot.occupied", result.DiagnosticCode);
        Assert.Same(equipped, result.State);
        Assert.Same(first, Assert.Single(result.State.InstanceAssignments).Item);
    }

    [Fact]
    public void TryUnequip_RemovesIdentityAwareAssignmentFromNewSnapshot()
    {
        var state = EquipmentState.Empty([MainHand()]);
        var item = new ItemInstance("sword-001", SwordDefinition());
        var equipped = state.TryEquipInstance("hand.main", item).State;

        var result = equipped.TryUnequip("hand.main");

        Assert.True(result.Succeeded);
        Assert.Single(equipped.InstanceAssignments);
        Assert.Empty(result.State.InstanceAssignments);
    }

    [Fact]
    public void DefinitionAssignment_CannotReplaceAnInstanceAssignment()
    {
        var state = EquipmentState.Empty([MainHand()]);
        var item = new ItemInstance("sword-001", SwordDefinition());
        var equipped = state.TryEquipInstance("hand.main", item).State;

        var result = equipped.TryEquip("hand.main", SwordDefinition());

        Assert.False(result.Succeeded);
        Assert.Equal("equipment.slot.occupied", result.DiagnosticCode);
        Assert.Same(equipped, result.State);
    }
}
