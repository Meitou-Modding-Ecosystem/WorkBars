using Meitou.Localisation;
using Meitou.Data.Gameplay.Construction;
using Meitou.Simulation;
using Meitou.Simulation.Production;

namespace WorkBars;

/// <summary>
/// The names of the world's production (<see cref="ProductionSystem"/>), for one tick: the research is read once, when the first research bench
/// asks. Without the production system (a world that does not build it) items and crafts show their record names and no research shows.
/// </summary>
public sealed class ProductionNames(World world, ProductionSystem? production) : IWorkNames
{
    /// <summary>
    /// Whether <see cref="_research"/> has been read this tick.
    /// </summary>
    bool _researchRead;

    /// <summary>
    /// The research being worked, once read.
    /// </summary>
    (string Name, float Progress)? _research;

    /// <inheritdoc/>
    public string Item(string record) =>
        production?.Items.Info(record) is { } info ? ShownText.Record(record, info.Name) : record;

    /// <inheritdoc/>
    public string Craft(CraftRecipe recipe) => production is null ? recipe.Name : recipe.ShownName(production.Items.Db);

    /// <inheritdoc/>
    public (string Name, float Progress)? Research()
    {
        if (_researchRead) return _research;

        _researchRead = true;
        _research = FirstResearch();
        return _research;
    }

    /// <summary>
    /// The first queued research of the research window's view (on the simulation's thread, as the host's snapshot reads it).
    /// </summary>
    (string Name, float Progress)? FirstResearch()
    {
        if (production?.ResearchView(world).Queue is not { Count: > 0 } queue) return null;

        return (queue[0].Name, queue[0].Progress);
    }
}
