using Meitou.Localisation;
using Meitou.Data.Gameplay.Construction;
using Meitou.Simulation;
using Meitou.Simulation.Production;

namespace WorkBars;

/// <summary>
/// The names of the world's production (<see cref="ProductionSystem"/>), for one tick: each bench owner's research is read once, when its first
/// research bench asks. Without the production system (a world that does not build it) items and crafts show their record names and no research shows.
/// </summary>
public sealed class ProductionNames(World world, ProductionSystem? production, Func<int, ResearchSnapshot?>? viewOf = null) : IWorkNames
{
    /// <summary>
    /// The research view of a bench owner's faction: <see cref="ResearchViews.Of"/> unless the caller gave another (tests).
    /// </summary>
    readonly Func<int, ResearchSnapshot?> _viewOf = viewOf ?? (owner => production is null ? null : ResearchViews.Of(world, production, owner));

    /// <summary>
    /// The research read this tick, by bench owner.
    /// </summary>
    readonly Dictionary<int, (string Name, float Progress)?> _research = [];

    /// <inheritdoc/>
    public string Item(string record) =>
        production?.Items.Info(record) is { } info ? ShownText.Record(record, info.Name) : record;

    /// <inheritdoc/>
    public string Craft(CraftRecipe recipe) => production is null ? recipe.Name : recipe.ShownName(production.Items.Db);

    /// <inheritdoc/>
    public (string Name, float Progress)? Research(string bench)
    {
        int owner = world.Buildings.Find(bench)?.Owner ?? -1;
        if (_research.TryGetValue(owner, out var known)) return known;

        return _research[owner] = FirstResearch(owner);
    }

    /// <summary>
    /// The first queued research of <paramref name="owner"/>'s research window's view (on the simulation's thread, as the host's snapshot reads
    /// it).
    /// </summary>
    (string Name, float Progress)? FirstResearch(int owner)
    {
        if (_viewOf(owner)?.Queue is not { Count: > 0 } queue) return null;

        return (queue[0].Name, queue[0].Progress);
    }
}
