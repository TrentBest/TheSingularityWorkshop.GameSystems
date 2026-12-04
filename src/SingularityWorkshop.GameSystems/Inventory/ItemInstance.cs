namespace SingularityWorkshop.GameSystems.Inventory;

/// <summary>
/// Identifies one particular item made from an item definition. This type deliberately
/// carries no owner, custody, durability, transfer history, or persistence semantics.
/// Those concerns require an authoritative Experience/host contract.
/// </summary>
public sealed class ItemInstance
{
    public ItemInstance(string id, ItemDefinition definition)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("An item instance identifier is required.", nameof(id));

        ArgumentNullException.ThrowIfNull(definition);

        Id = id.Trim();
        Definition = definition;
    }

    /// <summary>Stable identity of this individual item, distinct from its definition ID.</summary>
    public string Id { get; }

    /// <summary>The shared definition describing this item's kind.</summary>
    public ItemDefinition Definition { get; }
}
