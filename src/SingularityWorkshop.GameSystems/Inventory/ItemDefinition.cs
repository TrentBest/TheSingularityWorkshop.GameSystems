using System.Collections.ObjectModel;

namespace SingularityWorkshop.GameSystems.Inventory;

/// <summary>
/// Describes a kind of item. Runtime quantities and custody belong to inventory state,
/// not to the definition. Functional properties are deterministic numeric inputs for
/// Experience-owned calculations; this type does not decide how they affect a game.
/// </summary>
public sealed class ItemDefinition
{
    private readonly IReadOnlyList<string> _tags;
    private readonly IReadOnlyDictionary<string, decimal> _functionalProperties;

    public ItemDefinition(
        string id,
        string name,
        decimal unitMass,
        decimal unitVolume,
        IEnumerable<string>? tags = null,
        string? materialId = null,
        decimal? maximumDurability = null,
        IEnumerable<KeyValuePair<string, decimal>>? functionalProperties = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("An item identifier is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("An item name is required.", nameof(name));
        if (unitMass <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitMass), "Unit mass must be greater than zero.");
        if (unitVolume <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitVolume), "Unit volume must be greater than zero.");
        if (maximumDurability is <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumDurability), "Maximum durability must be greater than zero when specified.");

        Id = id.Trim();
        Name = name.Trim();
        UnitMass = unitMass;
        UnitVolume = unitVolume;
        MaterialId = string.IsNullOrWhiteSpace(materialId) ? null : materialId.Trim();
        MaximumDurability = maximumDurability;

        var normalizedTags = (tags ?? [])
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
        _tags = Array.AsReadOnly(normalizedTags);

        var properties = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var property in functionalProperties ?? [])
        {
            if (string.IsNullOrWhiteSpace(property.Key))
                throw new ArgumentException("Functional property identifiers cannot be blank.", nameof(functionalProperties));
            var key = property.Key.Trim();
            if (!properties.TryAdd(key, property.Value))
                throw new ArgumentException($"Duplicate functional property '{key}'.", nameof(functionalProperties));
        }

        _functionalProperties = new ReadOnlyDictionary<string, decimal>(properties);
    }

    public string Id { get; }
    public string Name { get; }
    public decimal UnitMass { get; }
    public decimal UnitVolume { get; }
    public IReadOnlyList<string> Tags => _tags;

    /// <summary>Optional stable material identifier; material behavior remains Experience-owned.</summary>
    public string? MaterialId { get; }

    /// <summary>Optional maximum durability. Null means this definition is not durability-tracked.</summary>
    public decimal? MaximumDurability { get; }

    /// <summary>Immutable numeric properties consumed by explicit Experience-owned rules.</summary>
    public IReadOnlyDictionary<string, decimal> FunctionalProperties => _functionalProperties;

    internal bool HasSameDefinition(ItemDefinition other) =>
        Id == other.Id
        && Name == other.Name
        && UnitMass == other.UnitMass
        && UnitVolume == other.UnitVolume
        && MaterialId == other.MaterialId
        && MaximumDurability == other.MaximumDurability
        && _tags.SequenceEqual(other._tags, StringComparer.Ordinal)
        && _functionalProperties.Count == other._functionalProperties.Count
        && _functionalProperties.All(property =>
            other._functionalProperties.TryGetValue(property.Key, out var value) && value == property.Value);
}
