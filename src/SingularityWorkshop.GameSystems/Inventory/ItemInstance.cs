namespace SingularityWorkshop.GameSystems.Inventory;

/// <summary>
/// Identifies one particular item made from an item definition. Durability is local
/// item condition only; ownership, provenance, repair policy, and persistence remain
/// with an authoritative Experience/host contract.
/// </summary>
public sealed class ItemInstance
{
    public ItemInstance(string id, ItemDefinition definition, decimal? currentDurability = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("An item instance identifier is required.", nameof(id));

        ArgumentNullException.ThrowIfNull(definition);

        if (definition.MaximumDurability is null && currentDurability is not null)
            throw new ArgumentException("An item without a durability limit cannot have current durability.", nameof(currentDurability));

        var resolvedDurability = currentDurability ?? definition.MaximumDurability;
        if (resolvedDurability is < 0 || resolvedDurability > definition.MaximumDurability)
            throw new ArgumentOutOfRangeException(nameof(currentDurability), "Current durability must be between zero and the definition maximum.");

        Id = id.Trim();
        Definition = definition;
        CurrentDurability = resolvedDurability;
    }

    /// <summary>Stable identity of this individual item, distinct from its definition ID.</summary>
    public string Id { get; }

    /// <summary>The shared definition describing this item's kind.</summary>
    public ItemDefinition Definition { get; }

    /// <summary>Current durability, or null when the definition is not durability-tracked.</summary>
    public decimal? CurrentDurability { get; }

    /// <summary>Returns a replacement immutable instance with wear applied, without mutating this instance.</summary>
    public ItemInstanceWearResult TryApplyWear(decimal amount)
    {
        if (amount <= 0)
            return ItemInstanceWearResult.Rejected(this, "inventory.item-instance.wear.invalid");

        if (CurrentDurability is null)
            return ItemInstanceWearResult.Rejected(this, "inventory.item-instance.durability.not-tracked");

        var updated = new ItemInstance(Id, Definition, Math.Max(0m, CurrentDurability.Value - amount));
        return ItemInstanceWearResult.Accepted(updated);
    }
}

/// <summary>Outcome of an immutable item-condition proposal.</summary>
public sealed record ItemInstanceWearResult
{
    private ItemInstanceWearResult(bool succeeded, ItemInstance instance, string? diagnosticCode)
    {
        Succeeded = succeeded;
        Instance = instance;
        DiagnosticCode = diagnosticCode;
    }

    public bool Succeeded { get; }
    public ItemInstance Instance { get; }
    public string? DiagnosticCode { get; }

    internal static ItemInstanceWearResult Accepted(ItemInstance instance) =>
        new(true, instance, null);

    internal static ItemInstanceWearResult Rejected(ItemInstance unchangedInstance, string diagnosticCode) =>
        new(false, unchangedInstance, diagnosticCode);
}
