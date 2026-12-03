namespace SingularityWorkshop.GameSystems.Inventory;

/// <summary>
/// Describes a kind of item. Runtime quantities and custody belong to inventory state,
/// not to the definition.
/// </summary>
public sealed class ItemDefinition
{
    private readonly IReadOnlyList<string> _tags;

    public ItemDefinition(
        string id,
        string name,
        decimal unitMass,
        decimal unitVolume,
        IEnumerable<string>? tags = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("An item identifier is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("An item name is required.", nameof(name));
        if (unitMass <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitMass), "Unit mass must be greater than zero.");
        if (unitVolume <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitVolume), "Unit volume must be greater than zero.");

        Id = id.Trim();
        Name = name.Trim();
        UnitMass = unitMass;
        UnitVolume = unitVolume;

        var normalizedTags = (tags ?? [])
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        _tags = Array.AsReadOnly(normalizedTags);
    }

    public string Id { get; }
    public string Name { get; }
    public decimal UnitMass { get; }
    public decimal UnitVolume { get; }
    public IReadOnlyList<string> Tags => _tags;

    internal bool HasSameDefinition(ItemDefinition other) =>
        Id == other.Id
        && Name == other.Name
        && UnitMass == other.UnitMass
        && UnitVolume == other.UnitVolume
        && _tags.SequenceEqual(other._tags, StringComparer.Ordinal);
}
