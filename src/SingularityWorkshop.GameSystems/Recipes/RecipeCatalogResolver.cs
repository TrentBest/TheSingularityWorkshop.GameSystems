using System.Collections.ObjectModel;
using System.Text.Json;

namespace SingularityWorkshop.GameSystems.Recipes;

/// <summary>
/// Resolves recipe capability requirements across a catalog. This is a deterministic
/// manifest-level check; it does not authorize host adoption or prove command behavior.
/// </summary>
public static class RecipeCatalogResolver
{
    /// <summary>Validates manifests and resolves every required capability to one provider.</summary>
    public static RecipeCatalogResolutionResult Resolve(IEnumerable<string?> manifestJson)
    {
        ArgumentNullException.ThrowIfNull(manifestJson);

        var diagnostics = new List<RecipeManifestDiagnostic>();
        var recipes = new List<RecipeDescriptor>();

        foreach (var json in manifestJson)
        {
            if (json is null)
            {
                diagnostics.Add(new RecipeManifestDiagnostic(
                    "recipe-catalog.manifest.null",
                    "Catalog manifests cannot contain null entries."));
                continue;
            }

            var validation = RecipeManifestValidator.Validate(json);
            if (!validation.IsValid)
            {
                diagnostics.AddRange(validation.Diagnostics);
                continue;
            }

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            recipes.Add(new RecipeDescriptor(
                root.GetProperty("id").GetString()!,
                ReadStrings(root.GetProperty("provides")),
                ReadStrings(root.GetProperty("requires"))));
        }

        var recipeIds = new HashSet<string>(StringComparer.Ordinal);
        var providers = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (var recipe in recipes.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            if (!recipeIds.Add(recipe.Id))
            {
                diagnostics.Add(new RecipeManifestDiagnostic(
                    "recipe-catalog.recipe-id.duplicate",
                    $"Recipe ID '{recipe.Id}' appears more than once in the catalog."));
            }

            foreach (var capability in recipe.Provides.OrderBy(item => item, StringComparer.Ordinal))
            {
                if (!providers.TryGetValue(capability, out var owners))
                {
                    owners = [];
                    providers.Add(capability, owners);
                }

                owners.Add(recipe.Id);
            }
        }

        var resolved = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var recipe in recipes.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            foreach (var capability in recipe.Requires.OrderBy(item => item, StringComparer.Ordinal))
            {
                if (!providers.TryGetValue(capability, out var owners))
                {
                    diagnostics.Add(new RecipeManifestDiagnostic(
                        "recipe-catalog.capability.missing",
                        $"Recipe '{recipe.Id}' requires capability '{capability}', but the catalog has no provider."));
                    continue;
                }

                if (owners.Count != 1)
                {
                    diagnostics.Add(new RecipeManifestDiagnostic(
                        "recipe-catalog.capability.ambiguous",
                        $"Recipe '{recipe.Id}' requires capability '{capability}', but the catalog has {owners.Count} providers."));
                    continue;
                }

                resolved[capability] = owners[0];
            }
        }

        return new RecipeCatalogResolutionResult(diagnostics, resolved);
    }

    private static string[] ReadStrings(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetString()!).ToArray();

    private sealed record RecipeDescriptor(string Id, string[] Provides, string[] Requires);
}

/// <summary>Immutable outcome of resolving a set of recipe manifests.</summary>
public sealed class RecipeCatalogResolutionResult
{
    internal RecipeCatalogResolutionResult(
        IEnumerable<RecipeManifestDiagnostic> diagnostics,
        IDictionary<string, string> resolvedCapabilities)
    {
        Diagnostics = Array.AsReadOnly(diagnostics.ToArray());
        ResolvedCapabilities = new ReadOnlyDictionary<string, string>(
            new SortedDictionary<string, string>(resolvedCapabilities, StringComparer.Ordinal));
    }

    public IReadOnlyList<RecipeManifestDiagnostic> Diagnostics { get; }

    /// <summary>Capabilities with exactly one provider, mapped to that recipe ID.</summary>
    public IReadOnlyDictionary<string, string> ResolvedCapabilities { get; }

    public bool IsValid => Diagnostics.Count == 0;
}
