using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Production;

namespace WorkBars;

/// <summary>
/// Sets the bars at the end of each tick (docs/work-bars.md): over every character that did machine work this tick (<c>CharacterCold.Operating</c>
/// at <c>OperateSite</c>), the player's own unless <see cref="WorkBarsSettings.Everyone"/>; with <see cref="WorkBarsSettings.Shown"/> off, none.
/// Each caption gets the queue count and the time left (as the settings say) and other mods' captions (<see cref="WorkBarsApi"/>). The bills'
/// amounts go into the save (<see cref="BillTotals"/>).
/// </summary>
public sealed class WorkBarsSystem(WorkBarsSettings settings, ProductionSystem? production, Func<World, string, Machine?>? machineAt = null)
    : ITickSystem, IModSaveData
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
    /// The amount each crafting bill was set to make.
    /// </summary>
    readonly BillTotals _totals = new();

    /// <summary>
    /// How fast each worked machine's bar fills.
    /// </summary>
    readonly WorkRates _rates = new();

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
        var work = Work(world, settings.Everyone, site => _machineAt(world, site), names).ToList();
        var details = Details(world, work);
        _bars.Show(world, work.Select(w => (w.Who, Captioned(world, w, details[w.Machine.Site]))));
    }

    /// <summary>
    /// The bar of each character that did machine work this tick (the player's own unless <paramref name="everyone"/>), its machine found with
    /// <paramref name="machineAt"/>.
    /// </summary>
    public static IEnumerable<(CharacterId Who, TaskBar Bar)> Bars(World world, bool everyone, Func<string, Machine?> machineAt, IWorkNames names) =>
        Work(world, everyone, machineAt, names).Select(w => (w.Who, w.Bar));

    /// <inheritdoc/>
    public void Write(Stream stream) => _totals.Write(stream);

    /// <inheritdoc/>
    public void Read(Stream stream) => _totals.Read(stream);

    /// <summary>
    /// One character's work this tick: its machine, its bar and, at a crafting bench, the craft the bar shows.
    /// </summary>
    readonly record struct Worker(CharacterId Who, Machine Machine, TaskBar Bar, CraftJob? Job);

    /// <summary>
    /// Each character's work this tick, as <see cref="Bars"/> picks them.
    /// </summary>
    static IEnumerable<Worker> Work(World world, bool everyone, Func<string, Machine?> machineAt, IWorkNames names)
    {
        var characters = world.Characters;
        for (int slot = 0; slot < characters.Previous.Length; slot++)
        {
            var cold = characters.Cold(slot);
            if (cold is not { Operating: true, OperateSite: { } site }) continue;
            if (!everyone && !cold.IsPlayer) continue;
            if (machineAt(site) is not { } m || MachineBars.Work(m, names) is not { } work) continue;

            yield return new Worker(characters.IdOf(slot), m, work.Bar, work.Job);
        }
    }

    /// <summary>
    /// The details of each worked machine's caption, by site, worked out once however many work it; machines and bills no longer worked are
    /// forgotten.
    /// </summary>
    Dictionary<string, IReadOnlyList<string>> Details(World world, List<Worker> work)
    {
        var details = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var w in work)
        {
            if (!details.ContainsKey(w.Machine.Site)) details[w.Machine.Site] = MachineDetails(world, w);
        }

        _rates.Keep(details.Keys.ToHashSet());
        return details;
    }

    /// <summary>
    /// One machine's details: its queue count, then its time left, each when its setting is on and it has one.
    /// </summary>
    IReadOnlyList<string> MachineDetails(World world, Worker w)
    {
        var details = new List<string>(2);
        if (QueueCount(w) is { } count && settings.QueueCount) details.Add(count);

        double? left = _rates.HoursLeft(w.Machine.Site, w.Bar.Text, w.Bar.Progress, world.GameHours);
        if (left is { } hours && settings.TimeLeft) details.Add(BarDetails.TimeLeft(hours));

        return details;
    }

    /// <summary>
    /// A crafting bench's count of the bill it works on ("3 of 10", or "4 of 10 in stock"); null for other machines and crafts without a bill.
    /// Notes the bench's bills either way, so a count is right once the setting is turned on.
    /// </summary>
    string? QueueCount(Worker w)
    {
        if (w.Machine.Craft is not { } craft || w.Job is not { } job) return null;

        var onBench = craft.Queue.Select(j => CraftBills.Of(craft, j)?.Id).OfType<Guid>().ToHashSet();
        _totals.Keep(w.Machine.Site, onBench);
        if (CraftBills.Of(craft, job) is not { } bill) return null;

        if (bill.StockTarget is int target) return bill.Stock is int stock ? BarDetails.Stock(stock, target) : null;

        return _totals.Count(w.Machine.Site, bill.Id, bill.Remaining) is { } n ? BarDetails.Count(n.Current, n.Total) : null;
    }

    /// <summary>
    /// <paramref name="w"/>'s bar with its machine's <paramref name="details"/> and other mods' captions.
    /// </summary>
    static TaskBar Captioned(World world, Worker w, IReadOnlyList<string> details) =>
        w.Bar with { Text = BarDetails.Captioned(w.Bar.Text, details, WorkBarsApi.Notes(world, w.Who)) };
}
