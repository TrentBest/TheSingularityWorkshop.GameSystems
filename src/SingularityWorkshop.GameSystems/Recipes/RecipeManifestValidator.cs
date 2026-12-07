using System.Text.Json;
using System.Text.RegularExpressions;

namespace SingularityWorkshop.GameSystems.Recipes;

/// <summary>
/// Validates the stable 1.0.0 recipe-manifest envelope. This validates manifest
/// structure and identity; it does not execute recipe behavior or replace host policy.
/// </summary>
public static class RecipeManifestValidator
{
    public const string SchemaId = "singularity.gamesystem-recipe/1.0.0";

    private static readonly Regex IdentifierPattern = new(
        "^[a-z0-9]+(?:[.-][a-z0-9]+)*$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex VersionPattern = new(
        "^[1-9][0-9]*\\.(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly HashSet<string> RootProperties = new(StringComparer.Ordinal)
    {
        "schema", "id", "version", "name", "maturity", "purpose", "tags",
        "provides", "requires", "owns", "commands", "queries", "events",
        "composition", "policies", "invariants", "fixtures", "adoption", "presentation"
    };

    private static readonly string[] StringListProperties =
    [
        "tags", "provides", "requires", "owns"
    ];

    private static readonly string[] EntryListProperties =
    [
        "commands", "queries", "events", "composition", "policies",
        "invariants", "fixtures", "presentation"
    ];

    private static readonly HashSet<string> MaturityValues = new(StringComparer.Ordinal)
    {
        "experimental", "preview", "stable", "deprecated"
    };

    /// <summary>Returns all structural diagnostics; malformed JSON produces one parse diagnostic.</summary>
    public static RecipeManifestValidationResult Validate(string json)
    {
        if (json is null)
            return Invalid("recipe-manifest.json.null", "Manifest JSON cannot be null.");

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException exception)
        {
            return Invalid("recipe-manifest.json.invalid", exception.Message);
        }

        using (document)
        {
            var diagnostics = new List<RecipeManifestDiagnostic>();
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                Add(diagnostics, "recipe-manifest.root.invalid", "The manifest root must be a JSON object.");
                return new RecipeManifestValidationResult(diagnostics);
            }

            foreach (var property in root.EnumerateObject())
            {
                if (!RootProperties.Contains(property.Name))
                    Add(diagnostics, "recipe-manifest.property.unknown", $"Unknown root property '{property.Name}'.");
            }

            RequireString(root, "schema", diagnostics, SchemaId);
            RequireIdentifier(root, "id", diagnostics);
            RequireString(root, "version", diagnostics, pattern: VersionPattern);
            RequireString(root, "name", diagnostics);
            RequireString(root, "purpose", diagnostics);

            if (!TryGet(root, "maturity", out var maturity)
                || maturity.ValueKind != JsonValueKind.String
                || !MaturityValues.Contains(maturity.GetString() ?? string.Empty))
            {
                Add(diagnostics, "recipe-manifest.maturity.invalid", "Maturity must be experimental, preview, stable, or deprecated.");
            }

            foreach (var property in StringListProperties)
                ValidateStringList(root, property, diagnostics);

            foreach (var property in EntryListProperties)
                ValidateEntryList(root, property, diagnostics);

            ValidateAdoption(root, diagnostics);

            return new RecipeManifestValidationResult(diagnostics);
        }
    }

    private static RecipeManifestValidationResult Invalid(string code, string message) =>
        new([new RecipeManifestDiagnostic(code, message)]);

    private static void RequireString(
        JsonElement root,
        string property,
        List<RecipeManifestDiagnostic> diagnostics,
        string? exact = null,
        Regex? pattern = null)
    {
        if (!TryGet(root, property, out var value) || value.ValueKind != JsonValueKind.String)
        {
            Add(diagnostics, $"recipe-manifest.{property}.required", $"'{property}' must be a string.");
            return;
        }

        var text = value.GetString();
        if (string.IsNullOrWhiteSpace(text))
            Add(diagnostics, $"recipe-manifest.{property}.empty", $"'{property}' cannot be empty.");
        else if (exact is not null && !string.Equals(text, exact, StringComparison.Ordinal))
            Add(diagnostics, $"recipe-manifest.{property}.unsupported", $"'{property}' must equal '{exact}'.");
        else if (pattern is not null && !pattern.IsMatch(text))
            Add(diagnostics, $"recipe-manifest.{property}.format", $"'{property}' has an unsupported format.");
    }

    private static void RequireIdentifier(
        JsonElement root,
        string property,
        List<RecipeManifestDiagnostic> diagnostics)
    {
        RequireString(root, property, diagnostics, pattern: IdentifierPattern);
    }

    private static void ValidateStringList(
        JsonElement root,
        string property,
        List<RecipeManifestDiagnostic> diagnostics)
    {
        if (!TryGet(root, property, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            Add(diagnostics, $"recipe-manifest.{property}.required", $"'{property}' must be an array.");
            return;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(item.GetString()))
            {
                Add(diagnostics, $"recipe-manifest.{property}.item.invalid", $"Every '{property}' entry must be a non-empty string.");
                continue;
            }

            if (!seen.Add(item.GetString()!))
                Add(diagnostics, $"recipe-manifest.{property}.duplicate", $"'{property}' cannot contain duplicate values.");
        }
    }

    private static void ValidateEntryList(
        JsonElement root,
        string property,
        List<RecipeManifestDiagnostic> diagnostics)
    {
        if (!TryGet(root, property, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            Add(diagnostics, $"recipe-manifest.{property}.required", $"'{property}' must be an array.");
            return;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in value.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Object)
            {
                Add(diagnostics, $"recipe-manifest.{property}.entry.invalid", $"Every '{property}' entry must be an object.");
                continue;
            }

            var allowed = new HashSet<string>(["id", "description", "diagnostic", "deterministic"], StringComparer.Ordinal);
            foreach (var member in entry.EnumerateObject())
            {
                if (!allowed.Contains(member.Name))
                    Add(diagnostics, $"recipe-manifest.{property}.property.unknown", $"Unknown property '{member.Name}' in '{property}'.");
            }

            if (!TryGet(entry, "id", out var id) || id.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(id.GetString()) || !IdentifierPattern.IsMatch(id.GetString()!))
            {
                Add(diagnostics, $"recipe-manifest.{property}.id.invalid", $"Every '{property}' entry requires a valid id.");
            }
            else if (!seen.Add(id.GetString()!))
            {
                Add(diagnostics, $"recipe-manifest.{property}.id.duplicate", $"'{property}' entry IDs must be unique.");
            }

            if (!TryGet(entry, "description", out var description)
                || description.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(description.GetString()))
            {
                Add(diagnostics, $"recipe-manifest.{property}.description.required", $"Every '{property}' entry requires a non-empty description.");
            }

            if (TryGet(entry, "diagnostic", out var diagnostic)
                && diagnostic.ValueKind != JsonValueKind.String)
            {
                Add(diagnostics, $"recipe-manifest.{property}.diagnostic.invalid", $"'{property}' diagnostic values must be strings.");
            }

            if (TryGet(entry, "deterministic", out var deterministic)
                && deterministic.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                Add(diagnostics, $"recipe-manifest.{property}.deterministic.invalid", $"'{property}' deterministic values must be booleans.");
            }
        }
    }

    private static void ValidateAdoption(
        JsonElement root,
        List<RecipeManifestDiagnostic> diagnostics)
    {
        if (!TryGet(root, "adoption", out var adoption) || adoption.ValueKind != JsonValueKind.Object)
        {
            Add(diagnostics, "recipe-manifest.adoption.required", "'adoption' must be an object.");
            return;
        }

        foreach (var property in adoption.EnumerateObject())
        {
            if (property.Name is not ("hostApprovalRequired" or "verification"))
                Add(diagnostics, "recipe-manifest.adoption.property.unknown", $"Unknown adoption property '{property.Name}'.");
        }

        if (!TryGet(adoption, "hostApprovalRequired", out var approval)
            || approval.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            Add(diagnostics, "recipe-manifest.adoption.approval.required", "'adoption.hostApprovalRequired' must be a boolean.");
        }

        ValidateStringList(adoption, "verification", diagnostics);
    }

    private static bool TryGet(JsonElement element, string property, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out value))
            return true;

        value = default;
        return false;
    }

    private static void Add(List<RecipeManifestDiagnostic> diagnostics, string code, string message) =>
        diagnostics.Add(new RecipeManifestDiagnostic(code, message));
}

/// <summary>A stable machine-readable validation diagnostic.</summary>
public sealed record RecipeManifestDiagnostic(string Code, string Message);

/// <summary>Immutable outcome of recipe manifest validation.</summary>
public sealed class RecipeManifestValidationResult
{
    internal RecipeManifestValidationResult(IEnumerable<RecipeManifestDiagnostic> diagnostics)
    {
        Diagnostics = Array.AsReadOnly(diagnostics.ToArray());
    }

    public IReadOnlyList<RecipeManifestDiagnostic> Diagnostics { get; }
    public bool IsValid => Diagnostics.Count == 0;
}
