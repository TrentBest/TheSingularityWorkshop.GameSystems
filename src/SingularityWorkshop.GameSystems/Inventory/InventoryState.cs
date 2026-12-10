using System.Collections.ObjectModel;

namespace SingularityWorkshop.GameSystems.Inventory;

/// <summary>Maximum aggregate mass and volume accepted by an inventory.</summary>
public sealed record InventoryCapacity
{
    public InventoryCapacity(decimal maximumMass, decimal maximumVolume)
    {
        if (maximumMass <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumMass), "Maximum mass must be greater than zero.");
        if (maximumVolume <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumVolume), "Maximum volume must be greater than zero.");

        MaximumMass = maximumMass;
        MaximumVolume = maximumVolume;
    }

    public decimal MaximumMass { get; }
    public decimal MaximumVolume { get; }
}

/// <summary>A quantity of one item definition held by an inventory.</summary>
public sealed record InventoryStack
{
    public InventoryStack(ItemDefinition item, int quantity)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Stack quantity must be greater than zero.");

        Item = item;
        Quantity = quantity;
    }

    public ItemDefinition Item { get; }
    public int Quantity { get; }
    public decimal TotalMass => Item.UnitMass * Quantity;
    public decimal TotalVolume => Item.UnitVolume * Quantity;
}

/// <summary>
/// Immutable inventory snapshot. Fungible definition quantities and individually
/// identified instances share the same capacity budget but remain distinct collections.
/// Rejected changes return the original snapshot.
/// </summary>
public sealed class InventoryState
{
    private readonly ReadOnlyCollection<InventoryStack> _stacks;
    private readonly ReadOnlyCollection<ItemInstance> _instances;

    private InventoryState(
        InventoryCapacity capacity,
        IEnumerable<InventoryStack> stacks,
        IEnumerable<ItemInstance> instances)
    {
        Capacity = capacity;
        _stacks = Array.AsReadOnly(stacks.ToArray());
        _instances = Array.AsReadOnly(instances.ToArray());
        CurrentMass = _stacks.Sum(stack => stack.TotalMass)
            + _instances.Sum(instance => instance.Definition.UnitMass);
        CurrentVolume = _stacks.Sum(stack => stack.TotalVolume)
            + _instances.Sum(instance => instance.Definition.UnitVolume);
    }

    public InventoryCapacity Capacity { get; }
    public IReadOnlyList<InventoryStack> Stacks => _stacks;
    public IReadOnlyList<ItemInstance> Instances => _instances;
    public decimal CurrentMass { get; }
    public decimal CurrentVolume { get; }
    public decimal RemainingMass => Capacity.MaximumMass - CurrentMass;
    public decimal RemainingVolume => Capacity.MaximumVolume - CurrentVolume;

    public static InventoryState Empty(InventoryCapacity capacity)
    {
        ArgumentNullException.ThrowIfNull(capacity);
        return new InventoryState(capacity, [], []);
    }

    public InventoryAddResult TryAdd(ItemDefinition item, int quantity = 1)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (quantity <= 0)
            return InventoryAddResult.Rejected(this, "inventory.quantity.invalid");

        var existing = _stacks.FirstOrDefault(stack => stack.Item.Id == item.Id);
        if (existing is not null && !existing.Item.HasSameDefinition(item))
            return InventoryAddResult.Rejected(this, "inventory.item-definition.conflict");

        if (existing is not null && existing.Quantity > int.MaxValue - quantity)
            return InventoryAddResult.Rejected(this, "inventory.quantity.overflow");

        var addedMass = item.UnitMass * quantity;
        var addedVolume = item.UnitVolume * quantity;

        if (CurrentMass + addedMass > Capacity.MaximumMass)
            return InventoryAddResult.Rejected(this, "inventory.capacity.mass-exceeded");

        if (CurrentVolume + addedVolume > Capacity.MaximumVolume)
            return InventoryAddResult.Rejected(this, "inventory.capacity.volume-exceeded");

        var updated = _stacks.ToList();
        if (existing is null)
        {
            updated.Add(new InventoryStack(item, quantity));
        }
        else
        {
            var index = updated.IndexOf(existing);
            updated[index] = new InventoryStack(item, existing.Quantity + quantity);
        }

        return InventoryAddResult.Accepted(new InventoryState(Capacity, updated, _instances));
    }

    /// <summary>
    /// Replaces an existing instance with a condition-updated instance of the same
    /// definition and identity. This is used to adopt immutable wear proposals.
    /// </summary>
    public InventoryAddResult TryReplaceInstance(ItemInstance replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);

        var index = _instances.ToList().FindIndex(existing =>
            string.Equals(existing.Id, replacement.Id, StringComparison.Ordinal));
        if (index < 0)
            return InventoryAddResult.Rejected(this, "inventory.item-instance.not-found");

        var existing = _instances[index];
        if (!existing.Definition.HasSameDefinition(replacement.Definition))
            return InventoryAddResult.Rejected(this, "inventory.item-definition.conflict");

        var updated = _instances.ToArray();
        updated[index] = replacement;
        return InventoryAddResult.Accepted(new InventoryState(Capacity, _stacks, updated));
    }

    /// <summary>
    /// Adds one individually identified item. Instance IDs must be unique within
    /// this inventory snapshot; mass and volume count against the same capacity as stacks.
    /// </summary>
    public InventoryAddResult TryAddInstance(ItemInstance item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_instances.Any(existing =>
                string.Equals(existing.Id, item.Id, StringComparison.Ordinal)))
        {
            return InventoryAddResult.Rejected(this, "inventory.item-instance.duplicate");
        }

        if (CurrentMass + item.Definition.UnitMass > Capacity.MaximumMass)
            return InventoryAddResult.Rejected(this, "inventory.capacity.mass-exceeded");

        if (CurrentVolume + item.Definition.UnitVolume > Capacity.MaximumVolume)
            return InventoryAddResult.Rejected(this, "inventory.capacity.volume-exceeded");

        return InventoryAddResult.Accepted(new InventoryState(
            Capacity,
            _stacks,
            _instances.Append(item)));
    }

    /// <summary>Removes one identified item from this inventory snapshot.</summary>
    public InventoryRemoveInstanceResult TryRemoveInstance(string instanceId)
    {
        if (string.IsNullOrWhiteSpace(instanceId))
            return InventoryRemoveInstanceResult.Rejected(this, "inventory.item-instance-id.invalid");

        var normalizedId = instanceId.Trim();
        var instance = _instances.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, normalizedId, StringComparison.Ordinal));

        if (instance is null)
            return InventoryRemoveInstanceResult.Rejected(this, "inventory.item-instance.not-found");

        return InventoryRemoveInstanceResult.Accepted(
            new InventoryState(
                Capacity,
                _stacks,
                _instances.Where(candidate => !string.Equals(candidate.Id, normalizedId, StringComparison.Ordinal))),
            instance);
    }

    /// <summary>
    /// Proposes moving a quantity from this inventory to another. Both returned
    /// snapshots change together on success; on rejection both original snapshots
    /// are returned unchanged.
    /// </summary>
    public InventoryTransferResult TryTransferTo(
        InventoryState destination,
        string itemId,
        int quantity = 1)
    {
        ArgumentNullException.ThrowIfNull(destination);

        if (ReferenceEquals(this, destination))
            return InventoryTransferResult.Rejected(this, destination, "inventory.transfer.same-inventory");

        if (string.IsNullOrWhiteSpace(itemId))
            return InventoryTransferResult.Rejected(this, destination, "inventory.item-id.invalid");

        if (quantity <= 0)
            return InventoryTransferResult.Rejected(this, destination, "inventory.quantity.invalid");

        var normalizedItemId = itemId.Trim();
        var sourceStack = _stacks.FirstOrDefault(stack => stack.Item.Id == normalizedItemId);
        if (sourceStack is null || sourceStack.Quantity < quantity)
            return InventoryTransferResult.Rejected(this, destination, "inventory.transfer.quantity.insufficient");

        var sourceStacks = _stacks.ToList();
        var sourceIndex = sourceStacks.IndexOf(sourceStack);
        if (sourceStack.Quantity == quantity)
            sourceStacks.RemoveAt(sourceIndex);
        else
            sourceStacks[sourceIndex] = new InventoryStack(sourceStack.Item, sourceStack.Quantity - quantity);

        var destinationAdd = destination.TryAdd(sourceStack.Item, quantity);
        if (!destinationAdd.Succeeded)
        {
            var destinationDiagnostic = destinationAdd.DiagnosticCode ?? "unknown";
            return InventoryTransferResult.Rejected(
                this,
                destination,
                $"inventory.transfer.destination.{destinationDiagnostic["inventory.".Length..]}");
        }

        return InventoryTransferResult.Accepted(
            new InventoryState(Capacity, sourceStacks, _instances),
            destinationAdd.State);
    }

    /// <summary>
    /// Proposes moving one identified item to another inventory. The exact same
    /// instance is removed from the source and added to the destination atomically.
    /// </summary>
    public InventoryTransferResult TryTransferInstanceTo(
        InventoryState destination,
        string instanceId)
    {
        ArgumentNullException.ThrowIfNull(destination);

        if (ReferenceEquals(this, destination))
            return InventoryTransferResult.Rejected(this, destination, "inventory.transfer.same-inventory");

        if (string.IsNullOrWhiteSpace(instanceId))
            return InventoryTransferResult.Rejected(this, destination, "inventory.item-instance-id.invalid");

        var normalizedId = instanceId.Trim();
        var sourceInstance = _instances.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, normalizedId, StringComparison.Ordinal));

        if (sourceInstance is null)
            return InventoryTransferResult.Rejected(this, destination, "inventory.transfer.item-instance.not-found");

        var destinationAdd = destination.TryAddInstance(sourceInstance);
        if (!destinationAdd.Succeeded)
        {
            var diagnostic = destinationAdd.DiagnosticCode switch
            {
                "inventory.item-instance.duplicate" => "inventory.transfer.destination.item-instance.duplicate",
                "inventory.capacity.mass-exceeded" => "inventory.transfer.destination.capacity.mass-exceeded",
                "inventory.capacity.volume-exceeded" => "inventory.transfer.destination.capacity.volume-exceeded",
                _ => "inventory.transfer.destination.rejected"
            };

            return InventoryTransferResult.Rejected(this, destination, diagnostic);
        }

        var sourceRemove = TryRemoveInstance(normalizedId);
        if (!sourceRemove.Succeeded)
            return InventoryTransferResult.Rejected(this, destination, "inventory.transfer.source.item-instance.not-found");

        return InventoryTransferResult.Accepted(sourceRemove.State, destinationAdd.State);
    }
}

/// <summary>Structured outcome for an inventory add proposal.</summary>
public sealed record InventoryAddResult
{
    private InventoryAddResult(bool succeeded, InventoryState state, string? diagnosticCode)
    {
        Succeeded = succeeded;
        State = state;
        DiagnosticCode = diagnosticCode;
    }

    public bool Succeeded { get; }
    public InventoryState State { get; }
    public string? DiagnosticCode { get; }

    internal static InventoryAddResult Accepted(InventoryState state) =>
        new(true, state, null);

    internal static InventoryAddResult Rejected(InventoryState unchangedState, string diagnosticCode) =>
        new(false, unchangedState, diagnosticCode);
}

/// <summary>Structured outcome for removing one identified inventory item.</summary>
public sealed record InventoryRemoveInstanceResult
{
    private InventoryRemoveInstanceResult(
        bool succeeded,
        InventoryState state,
        ItemInstance? instance,
        string? diagnosticCode)
    {
        Succeeded = succeeded;
        State = state;
        Instance = instance;
        DiagnosticCode = diagnosticCode;
    }

    public bool Succeeded { get; }
    public InventoryState State { get; }
    public ItemInstance? Instance { get; }
    public string? DiagnosticCode { get; }

    internal static InventoryRemoveInstanceResult Accepted(InventoryState state, ItemInstance instance) =>
        new(true, state, instance, null);

    internal static InventoryRemoveInstanceResult Rejected(InventoryState unchangedState, string diagnosticCode) =>
        new(false, unchangedState, null, diagnosticCode);
}

/// <summary>Atomic outcome for a transfer between two inventory snapshots.</summary>
public sealed record InventoryTransferResult
{
    private InventoryTransferResult(
        bool succeeded,
        InventoryState source,
        InventoryState destination,
        string? diagnosticCode)
    {
        Succeeded = succeeded;
        Source = source;
        Destination = destination;
        DiagnosticCode = diagnosticCode;
    }

    public bool Succeeded { get; }
    public InventoryState Source { get; }
    public InventoryState Destination { get; }
    public string? DiagnosticCode { get; }

    internal static InventoryTransferResult Accepted(
        InventoryState source,
        InventoryState destination) =>
        new(true, source, destination, null);

    internal static InventoryTransferResult Rejected(
        InventoryState unchangedSource,
        InventoryState unchangedDestination,
        string diagnosticCode) =>
        new(false, unchangedSource, unchangedDestination, diagnosticCode);
}
