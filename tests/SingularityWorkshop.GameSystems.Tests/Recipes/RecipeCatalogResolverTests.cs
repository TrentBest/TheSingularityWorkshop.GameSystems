using SingularityWorkshop.GameSystems.Recipes;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Recipes;

public sealed class RecipeCatalogResolverTests
{
    private static string ReadManifest(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "recipes", fileName));

    [Fact]
    public void Checked_in_catalog_resolves_every_declared_capability_requirement()
    {
        var manifests = Directory.GetFiles(
                Path.Combine(AppContext.BaseDirectory, "recipes"),
                "*.recipe.json")
            .Select(File.ReadAllText);

        var result = RecipeCatalogResolver.Resolve(manifests);

        Assert.True(result.IsValid, string.Join("; ", result.Diagnostics.Select(item => item.Code + ": " + item.Message)));
        Assert.Equal("singularity.inventory", result.ResolvedCapabilities["inventory.item-definition"]);
        Assert.Equal("singularity.equipment", result.ResolvedCapabilities["equipment.compatibility"]);
    }

    [Fact]
    public void Missing_required_capability_is_reported()
    {
        var equipment = ReadManifest("equipment.recipe.json").Replace(
            "inventory.item-definition",
            "inventory.missing",
            StringComparison.Ordinal);

        var result = RecipeCatalogResolver.Resolve(
        [
            ReadManifest("inventory.recipe.json"),
            equipment,
            ReadManifest("loadout.recipe.json")
        ]);

        Assert.Contains(result.Diagnostics, item => item.Code == "recipe-catalog.capability.missing");
        Assert.False(result.ResolvedCapabilities.ContainsKey("inventory.missing"));
    }

    [Fact]
    public void Multiple_providers_are_reported_as_ambiguous()
    {
        var inventory = ReadManifest("inventory.recipe.json");
        var secondInventory = inventory.Replace(
            "singularity.inventory",
            "singularity.inventory.copy",
            StringComparison.Ordinal);

        var result = RecipeCatalogResolver.Resolve(
        [
            inventory,
            secondInventory,
            ReadManifest("equipment.recipe.json"),
            ReadManifest("loadout.recipe.json")
        ]);

        Assert.Contains(result.Diagnostics, item => item.Code == "recipe-catalog.capability.ambiguous");
        Assert.False(result.ResolvedCapabilities.ContainsKey("inventory.item-definition"));
    }

    [Fact]
    public void Duplicate_recipe_identity_is_reported()
    {
        var inventory = ReadManifest("inventory.recipe.json");

        var result = RecipeCatalogResolver.Resolve(
        [
            inventory,
            inventory,
            ReadManifest("equipment.recipe.json"),
            ReadManifest("loadout.recipe.json")
        ]);

        Assert.Contains(result.Diagnostics, item => item.Code == "recipe-catalog.recipe-id.duplicate");
    }

    [Fact]
    public void Structurally_invalid_manifests_contribute_their_diagnostics()
    {
        var invalid = ReadManifest("inventory.recipe.json").Replace(
            "singularity.gamesystem-recipe/1.0.0",
            "unsupported.schema",
            StringComparison.Ordinal);

        var result = RecipeCatalogResolver.Resolve([invalid]);

        Assert.Contains(result.Diagnostics, item => item.Code == "recipe-manifest.schema.unsupported");
    }
}
