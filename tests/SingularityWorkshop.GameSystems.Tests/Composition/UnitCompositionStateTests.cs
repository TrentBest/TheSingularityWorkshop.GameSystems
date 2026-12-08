using SingularityWorkshop.GameSystems.Composition;
using SingularityWorkshop.GameSystems.Equipment;
using SingularityWorkshop.GameSystems.Inventory;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Composition;

public sealed class UnitCompositionStateTests
{
    private static LoadoutState EmptyLoadout() => LoadoutState.Create(
        InventoryState.Empty(new InventoryCapacity(100m, 100m)),
        EquipmentState.Empty([
            new EquipmentSlotDefinition("hand.main", "Main hand", ["weapon"]),
            new EquipmentSlotDefinition("body", "Body", ["armor"])
        ]));

    [Fact]
    public void Constructor_NormalizesAndSnapshotsCompositionIdentifiers()
    {
        var traits = new[] { " veteran ", "scout", "scout" };
        var skills = new[] { "marksmanship", "fieldcraft" };
        var unit = new UnitCompositionState(
            " unit-01 ", " infantry ", traits, skills, ["basic", "advanced"],
            0.85m, 0.6m, EmptyLoadout(), " formation-alpha ");

        traits[0] = "mutated";

        Assert.Equal("unit-01", unit.UnitId);
        Assert.Equal("infantry", unit.Role);
        Assert.Equal(new[] { "scout", "veteran" }, unit.Traits);
        Assert.Equal(new[] { "fieldcraft", "marksmanship" }, unit.Skills);
        Assert.Equal(new[] { "advanced", "basic" }, unit.Training);
        Assert.Equal("formation-alpha", unit.FormationId);
        Assert.Equal(0.85m, unit.Condition);
        Assert.Equal(0.6m, unit.Morale);
    }

    [Fact]
    public void Constructor_AllowsUnassignedFormation()
    {
        var unit = new UnitCompositionState(
            "unit-01", "infantry", [], [], [], 1m, 1m, EmptyLoadout());

        Assert.Null(unit.FormationId);
    }

    [Theory]
    [InlineData(-0.01d)]
    [InlineData(1.01d)]
    public void Constructor_RejectsConditionOutsideNormalizedRange(double condition)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UnitCompositionState(
            "unit-01", "infantry", [], [], [], (decimal)condition, 0.5m, EmptyLoadout()));
    }

    [Theory]
    [InlineData(-0.01d)]
    [InlineData(1.01d)]
    public void Constructor_RejectsMoraleOutsideNormalizedRange(double morale)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UnitCompositionState(
            "unit-01", "infantry", [], [], [], 0.5m, (decimal)morale, EmptyLoadout()));
    }

    [Fact]
    public void Constructor_RejectsBlankTraitIdentifiers()
    {
        Assert.Throws<ArgumentException>(() => new UnitCompositionState(
            "unit-01", "infantry", ["scout", " "], [], [], 1m, 1m, EmptyLoadout()));
    }

    [Fact]
    public void Constructor_RejectsMissingIdentityAndLoadout()
    {
        Assert.Throws<ArgumentException>(() => new UnitCompositionState(
            " ", "infantry", [], [], [], 1m, 1m, EmptyLoadout()));
        Assert.Throws<ArgumentNullException>(() => new UnitCompositionState(
            "unit-01", "infantry", [], [], [], 1m, 1m, null!));
    }
}
