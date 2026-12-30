using Meitou.Modding;

namespace WorkBars;

/// <summary>
/// The mod's settings on the Settings screen's Mods page (docs/work-bars.md "Settings"); the page sets them on the interface's thread and the
/// system reads them each tick.
/// </summary>
public sealed class WorkBarsSettings
{
    /// <summary>
    /// Whether the bars show at all; off takes this mod's bars away at the next tick.
    /// </summary>
    [Setting("Machine work bars", Hint = "A bar over each of your people working a machine, with what it makes and how far along it is.")]
    public bool Shown { get; set; } = true;

    /// <summary>
    /// Whether town workers and other characters not in the player's faction get a bar too.
    /// </summary>
    [Setting("Bars for everyone", Hint = "Also show the bar over town workers and anyone else working a machine.", VisibleWhen = nameof(Shown))]
    public bool Everyone { get; set; }

    /// <summary>
    /// Whether a crafting bill's bar shows its count: "3 of 10", or the stock against its target.
    /// </summary>
    [Setting("Show queue count", Hint = "A crafting bill's bar shows which one of how many is being made, or the stock against its target.",
        VisibleWhen = nameof(Shown))]
    public bool QueueCount { get; set; } = true;

    /// <summary>
    /// Whether a bar shows the game time left to fill it, once the mod has seen it fill for a while.
    /// </summary>
    [Setting("Show time left", Hint = "A bar shows about how much game time is left until it fills.", VisibleWhen = nameof(Shown))]
    public bool TimeLeft { get; set; } = true;

    /// <summary>
    /// The smallest and largest sizes of <see cref="BarSize"/> and <see cref="TextSize"/>, percent of the game's, and the slider's step.
    /// </summary>
    public const int MinSize = 100, MaxSize = 500, SizeStep = 25;

    /// <summary>
    /// How large this mod's bars are drawn, percent of the game's bar: wider and taller about the bar's top middle (<see cref="TaskBarRoom"/>).
    /// </summary>
    [Setting("Bar size (%)", Hint = "How large work bars are drawn, up to five times the game's bar.", Min = MinSize, Max = MaxSize, Step = SizeStep,
        VisibleWhen = nameof(Shown))]
    public int BarSize { get; set; } = MinSize;

    /// <summary>
    /// How large this mod's bars' text is drawn, percent of the game's standard text; a bar grows to fit it (<see cref="TaskBarRoom"/>).
    /// </summary>
    [Setting("Bar text size (%)", Hint = "How large the text on work bars is drawn, up to five times the game's text. A bar grows to fit it.",
        Min = MinSize, Max = MaxSize, Step = SizeStep, VisibleWhen = nameof(Shown))]
    public int TextSize { get; set; } = MinSize;

    /// <summary>
    /// The mod version whose What's new window the player closed ("" for none; GutenStructure docs/whats-new.md). Never shown in the menu.
    /// </summary>
    [Setting("What's new seen at", VisibleWhen = nameof(HideSeenVersion))]
    public string SeenVersion { get; set; } = "";

    /// <summary>
    /// Always false: hides <see cref="SeenVersion"/> from the settings page.
    /// </summary>
    public bool HideSeenVersion => false;
}
