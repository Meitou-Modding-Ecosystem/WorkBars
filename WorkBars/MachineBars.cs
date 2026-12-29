using Meitou.Data.Gameplay.Construction;
using Meitou.Simulation;
using Meitou.Simulation.Production;

namespace WorkBars;

/// <summary>
/// The bar over a character working a machine (docs/work-bars.md "What a bar shows"): what the work makes and how far the current one is, the same
/// fill as the machine's window. A crafting bench shows the craft it works on (its first, or with crafting bills the first bill that needs work), a
/// research bench the research its owner is working on, a farm the plant being harvested, any other machine with an output the item it makes. A
/// training dummy shows none, since the game draws its own bar there.
/// </summary>
public static class MachineBars
{
    /// <summary>
    /// The bar of <paramref name="m"/>'s work, captioned with <paramref name="names"/>; null when it makes nothing to show.
    /// </summary>
    public static TaskBar? Of(Machine m, IWorkNames names) => Work(m, names)?.Bar;

    /// <summary>
    /// The bar of <paramref name="m"/>'s work and, at a crafting bench, the craft it shows; null when it makes nothing to show.
    /// </summary>
    public static (TaskBar Bar, CraftJob? Job)? Work(Machine m, IWorkNames names)
    {
        if (m.Data.IsTraining) return null;
        if (m.Craft is { } craft) return CraftBills.Worked(craft) is { } job ? Shown(Bar(names.Craft(job.Recipe), job.Progress), job) : null;
        if (m.Data.IsResearch) return names.Research(m.Site) is { } research ? Shown(Bar(research.Name, research.Progress)) : null;
        if (m.Output is not { } output) return null;

        return Shown(Bar(names.Item(output.Recipe.Item), m.Farm is { } farm ? farm.HarvestProgress : output.Progress));
    }

    /// <summary>
    /// <paramref name="bar"/> with the craft it shows (none: not a crafting bench).
    /// </summary>
    static (TaskBar Bar, CraftJob? Job)? Shown(TaskBar bar, CraftJob? job = null) => (bar, job);

    /// <summary>
    /// A bar captioned <paramref name="text"/> filled by <paramref name="progress"/>, clamped to 0..1 (not a finite number: empty).
    /// </summary>
    public static TaskBar Bar(string text, float progress) => new(text, float.IsFinite(progress) ? Math.Clamp(progress, 0, 1) : 0);
}
