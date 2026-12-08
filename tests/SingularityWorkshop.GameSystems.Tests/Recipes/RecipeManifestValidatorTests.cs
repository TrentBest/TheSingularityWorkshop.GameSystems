using System.Text.Json;
using SingularityWorkshop.GameSystems.Recipes;
using Xunit;

namespace SingularityWorkshop.GameSystems.Tests.Recipes;

public sealed class RecipeManifestValidatorTests
{
    private static readonly string[] ManifestPaths =
        Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "recipes"), "*.recipe.json");

    [Fact]
    public void Every_checked_in_recipe_manifest_satisfies_the_contract()
    {
        Assert.Equal(4, ManifestPaths.Length);

        foreach (var path in ManifestPaths)
        {
            var result = RecipeManifestValidator.Validate(File.ReadAllText(path));
            Assert.True(result.IsValid, $"{Path.GetFileName(path)}: {string.Join("; ", result.Diagnostics.Select(item => item.Code + ": " + item.Message))}");
        }
    }

    [Fact]
    public void Schema_document_is_valid_json_and_declares_the_same_contract_identifier()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "contracts", "recipe-manifest.schema.json");
        using var schema = JsonDocument.Parse(File.ReadAllText(path));

        Assert.Equal(
            RecipeManifestValidator.SchemaId,
            schema.RootElement.GetProperty("properties").GetProperty("schema").GetProperty("const").GetString());
    }

    [Theory]
    [InlineData("{")]
    [InlineData("[]")]
    public void Invalid_json_or_non_object_roots_are_rejected(string json)
    {
        var result = RecipeManifestValidator.Validate(json);

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Diagnostics);
    }

    [Fact]
    public void Unsupported_schema_identifier_is_rejected_with_a_stable_code()
    {
        var json = File.ReadAllText(ManifestPaths[0]).Replace(
            RecipeManifestValidator.SchemaId,
            "singularity.gamesystem-recipe/2.0.0",
            StringComparison.Ordinal);

        var result = RecipeManifestValidator.Validate(json);

        Assert.Contains(result.Diagnostics, item => item.Code == "recipe-manifest.schema.unsupported");
    }

    [Fact]
    public void Pre_one_versions_are_rejected()
    {
        var json = File.ReadAllText(ManifestPaths[0]).Replace(
            "\"version\": \"1.0.0\"",
            "\"version\": \"0.9.9\"",
            StringComparison.Ordinal);

        var result = RecipeManifestValidator.Validate(json);

        Assert.Contains(result.Diagnostics, item => item.Code == "recipe-manifest.version.format");
    }

    [Fact]
    public void Unknown_root_properties_are_rejected()
    {
        var json = File.ReadAllText(ManifestPaths[0]).Replace(
            "{",
            "{\"surprise\": true,",
            StringComparison.Ordinal);

        var result = RecipeManifestValidator.Validate(json);

        Assert.Contains(result.Diagnostics, item => item.Code == "recipe-manifest.property.unknown");
    }

    [Fact]
    public void Duplicate_capability_entries_are_rejected()
    {
        var inventoryManifest = ManifestPaths.Single(path => Path.GetFileName(path) == "inventory.recipe.json");
        var json = File.ReadAllText(inventoryManifest).Replace(
            "\"inventory.storage\",",
            "\"inventory.storage\", \"inventory.storage\",",
            StringComparison.Ordinal);

        var result = RecipeManifestValidator.Validate(json);

        Assert.Contains(result.Diagnostics, item => item.Code == "recipe-manifest.provides.duplicate");
    }
}
