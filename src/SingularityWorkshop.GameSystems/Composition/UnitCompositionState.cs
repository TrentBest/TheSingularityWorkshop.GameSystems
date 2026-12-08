using System.Collections.ObjectModel;
using SingularityWorkshop.GameSystems.Equipment;

namespace SingularityWorkshop.GameSystems.Composition;

/// <summary>
/// Immutable, reusable description of a unit's composition-facing state.
/// World-specific authority, combat rules, balance, and live-session adoption remain
/// with the consuming Experience.
/// </summary>
public sealed class UnitCompositionState
{
    private readonly ReadOnlyCollection<string> _traits;
    private readonly ReadOnlyCollection<string> _skills;
    private readonly ReadOnlyCollection<string> _training;

    public UnitCompositionState(
        string unitId,
        string role,
        IEnumerable<string> traits,
        IEnumerable<string> skills,
        IEnumerable<string> training,
        decimal condition,
        decimal morale,
        LoadoutState loadout,
        string? formationId = null)
    {
        if (string.IsNullOrWhiteSpace(unitId))
            throw new ArgumentException("A unit identifier is required.", nameof(unitId));
        if (string.IsNullOrWhiteSpace(role))
            throw new ArgumentException("A unit role is required.", nameof(role));
        if (condition is < 0m or > 1m)
            throw new ArgumentOutOfRangeException(nameof(condition), "Condition must be between zero and one.");
        if (morale is < 0m or > 1m)
            throw new ArgumentOutOfRangeException(nameof(morale), "Morale must be between zero and one.");

        ArgumentNullException.ThrowIfNull(traits);
        ArgumentNullException.ThrowIfNull(skills);
        ArgumentNullException.ThrowIfNull(training);
        ArgumentNullException.ThrowIfNull(loadout);

        UnitId = unitId.Trim();
        Role = role.Trim();
        Condition = condition;
        Morale = morale;
        FormationId = string.IsNullOrWhiteSpace(formationId) ? null : formationId.Trim();
        Loadout = loadout;
        _traits = Array.AsReadOnly(NormalizeIdentifiers(traits, nameof(traits)));
        _skills = Array.AsReadOnly(NormalizeIdentifiers(skills, nameof(skills)));
        _training = Array.AsReadOnly(NormalizeIdentifiers(training, nameof(training)));
    }

    public string UnitId { get; }
    public string Role { get; }
    public IReadOnlyList<string> Traits => _traits;
    public IReadOnlyList<string> Skills => _skills;
    public IReadOnlyList<string> Training => _training;
    /// <summary>Normalized unit condition in the inclusive range [0, 1].</summary>
    public decimal Condition { get; }
    /// <summary>Normalized unit morale in the inclusive range [0, 1].</summary>
    public decimal Morale { get; }
    public string? FormationId { get; }
    public LoadoutState Loadout { get; }

    private static string[] NormalizeIdentifiers(IEnumerable<string> values, string parameterName)
    {
        var snapshot = values.ToArray();
        if (snapshot.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Identifiers cannot be blank.", parameterName);

        return snapshot
            .Select(value => value.Trim())
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }
}
