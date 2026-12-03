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
/// Immutable inventory snapshot. Rejected changes return the original snapshot,
/// so capacity failures cannot partially mutate authoritative state.
/// </summary>
public sealed class InventoryState
{
    private readonly ReadOnlyCollection<InventoryStack> _stacks;

    private InventoryState(InventoryCapacity capacity, IEnumerable<InventoryStack> stacks)
    {
        Capacity = capacity;
        _stacks = Array.AsReadOnly(stacks.ToArray());
        CurrentMass = _stacks.Sum(stack => stack.TotalMass);
        CurrentVolume = _stacks.Sum(stack => stack.TotalVolume);
    }

    public InventoryCapacity Capacity { get; }
    public IReadOnlyList<InventoryStack> Stacks => _stacks;
    public decimal CurrentMass { get; }
    public decimal CurrentVolume { get; }
    public decimal RemainingMass => Capacity.MaximumMass - CurrentMass;
    public decimal RemainingVolume => Capacity.MaximumVolume - CurrentVolume;

    public static InventoryState Empty(InventoryCapacity capacity)
    {
        ArgumentNullException.ThrowIfNull(capacity);
        return new InventoryState(capacity, []);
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

        return InventoryAddResult.Accepted(new InventoryState(Capacity, updated));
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
            new InventoryState(Capacity, sourceStacks),
            destinationAdd.State);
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
