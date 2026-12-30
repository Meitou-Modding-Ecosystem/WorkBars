using GutenStructure.Localisation;
using GutenStructure.WhatsNew;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Production;

namespace WorkBars;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: the settings and the system that sets the bars (docs/work-bars.md).
/// </summary>
public sealed class WorkBarsMod : IMod
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "work.bars";

    /// <summary>
    /// The registered system's name.
    /// </summary>
    public const string SystemName = "work-bars";

    /// <summary>
    /// Gives the engine the translations, registers the settings, then the system at the end of the tick, after production has marked who did work,
    /// and sizes the engine's bars: wider for long captions, this mod's at the settings' sizes (<see cref="TaskBarRoom"/>).
    /// </summary>
    public void Initialize(ModContext context)
    {
        ModText.Register(context);
        var settings = new WorkBarsSettings();
        WhatsNewWindow.Add(context, context.AddSettings(settings));
        context.AddSystem(SystemName, build => new WorkBarsSystem(settings, build.Find<ProductionSystem>()), SystemAnchor.End);
        context.Log(TaskBarRoom.Patch(context.Harmony, settings));
    }
}
