using Meitou.Simulation;
using Meitou.Simulation.Production;

namespace WorkBars;

/// <summary>
/// Sets the bars at the end of each tick (docs/work-bars.md): over every character that did machine work this tick (<c>CharacterCold.Operating</c>
/// at <c>OperateSite</c>), the player's own unless <see cref="WorkBarsSettings.Everyone"/>; with <see cref="WorkBarsSettings.Shown"/> off, none.
/// Other mods' captions (<see cref="WorkBarsApi"/>) are added to each bar.
/// </summary>
public sealed class WorkBarsSystem(WorkBarsSettings settings, ProductionSystem? production, Func<World, string, Machine?>? machineAt = null)
    : ITickSystem
{
    /// <summary>
    /// The machine of a building site: the world's machine registry unless the caller gave another lookup (tests).
    /// </summary>
    readonly Func<World, string, Machine?> _machineAt = machineAt ?? ((world, site) => world.Machines.Find(site));

    /// <summary>
    /// The bars set at the last tick.
    /// </summary>
    readonly ShownBars _bars = new();

    /// <summary>
    /// How many characters have this mod's bar.
    /// </summary>
    public int Shown => _bars.Count;

    /// <summary>
    /// Sets this tick's bars, or takes them all off while the setting is off.
    /// </summary>
    public void SlowWorld(World world)
    {
        if (!settings.Shown)
        {
            _bars.Clear(world);
            return;
        }

        var names = new ProductionNames(world, production);
        _bars.Show(world, Bars(world, settings.Everyone, site => _machineAt(world, site), names)
            .Select(b => (b.Who, WorkBarsApi.Captioned(world, b.Who, b.Bar))));
    }

    /// <summary>
    /// The bar of each character that did machine work this tick (the player's own unless <paramref name="everyone"/>), its machine found with
    /// <paramref name="machineAt"/>.
    /// </summary>
    public static IEnumerable<(CharacterId Who, TaskBar Bar)> Bars(World world, bool everyone, Func<string, Machine?> machineAt, IWorkNames names)
    {
        var characters = world.Characters;
        for (int slot = 0; slot < characters.Previous.Length; slot++)
        {
            if (BarOf(characters.Cold(slot), everyone, machineAt, names) is { } bar) yield return (characters.IdOf(slot), bar);
        }
    }

    /// <summary>
    /// The bar of the character with <paramref name="cold"/> data; null unless it did machine work this tick at a machine with something to show.
    /// </summary>
    static TaskBar? BarOf(CharacterCold? cold, bool everyone, Func<string, Machine?> machineAt, IWorkNames names)
    {
        if (cold is not { Operating: true, OperateSite: { } site }) return null;
        if (!everyone && !cold.IsPlayer) return null;

        return machineAt(site) is { } m ? MachineBars.Of(m, names) : null;
    }
}
