using System.Reflection;
using Meitou.Simulation;
using Meitou.Simulation.Production;

namespace WorkBars;

/// <summary>
/// Whose research a research bench works on (docs/work-bars.md "What a bar shows"): its building's owner's, as the engine's production does (a
/// clan's bench works on the clan's research, never the host's). Meitou 0.27.1 gives each human faction its research view
/// (<c>ProductionSystem.ResearchView(World, PlayerFaction)</c>, <c>World.Players</c>); they are found by reflection so the mod still loads on an
/// older game, where only the single player's research is shown.
/// </summary>
public static class ResearchViews
{
    /// <summary>
    /// <c>World.Players</c>.
    /// </summary>
    static readonly PropertyInfo? Players = typeof(World).GetProperty("Players", BindingFlags.Public | BindingFlags.Instance);

    /// <summary>
    /// <c>PlayerRoster.Of(int)</c>: the human faction at a faction index, or null.
    /// </summary>
    static readonly MethodInfo? OfFaction = Players?.PropertyType.GetMethod("Of", BindingFlags.Public | BindingFlags.Instance, [typeof(int)]);

    /// <summary>
    /// <c>PlayerRoster.Factions</c>: the human factions, the host's first.
    /// </summary>
    static readonly PropertyInfo? Factions = Players?.PropertyType.GetProperty("Factions", BindingFlags.Public | BindingFlags.Instance);

    /// <summary>
    /// <c>PlayerFaction.Index</c>.
    /// </summary>
    static readonly PropertyInfo? Index = OfFaction?.ReturnType.GetProperty("Index", BindingFlags.Public | BindingFlags.Instance);

    /// <summary>
    /// <c>ProductionSystem.ResearchView(World, PlayerFaction)</c>.
    /// </summary>
    static readonly MethodInfo? View = OfFaction is null
        ? null
        : typeof(ProductionSystem).GetMethod("ResearchView", BindingFlags.Public | BindingFlags.Instance, [typeof(World), OfFaction.ReturnType]);

    /// <summary>
    /// Whether this game names each human faction's research.
    /// </summary>
    public static bool PerFaction => Factions is not null && Index is not null && View is not null && View.ReturnType == typeof(ResearchSnapshot);

    /// <summary>
    /// The research view of the faction at <paramref name="owner"/> (a bench's owner): null when that faction is not played, so it has no
    /// research. On a game without per-faction research, the single player's view.
    /// </summary>
    public static ResearchSnapshot? Of(World world, ProductionSystem production, int owner)
    {
        if (!PerFaction) return production.ResearchView(world);

        return Played(world, owner) is { } faction ? (ResearchSnapshot?)View!.Invoke(production, [world, faction]) : null;
    }

    /// <summary>
    /// The human faction at <paramref name="owner"/>: the one at that index, else the host's when its index is that (as the engine's
    /// <c>PlayerRoster.Played</c>); null for none.
    /// </summary>
    public static object? Played(World world, int owner)
    {
        if (!PerFaction || owner < 0) return null;

        object roster = Players!.GetValue(world)!;
        if (OfFaction!.Invoke(roster, [owner]) is { } played) return played;
        if (Factions!.GetValue(roster) is not System.Collections.IList { Count: > 0 } all) return null;

        return all[0] is { } host && (int)Index!.GetValue(host)! == owner ? host : null;
    }
}
