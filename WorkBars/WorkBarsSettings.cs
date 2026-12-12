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
    /// The mod version whose What's new window the player closed ("" for none; GutenStructure docs/whats-new.md). Never shown in the menu.
    /// </summary>
    [Setting("What's new seen at", VisibleWhen = nameof(HideSeenVersion))]
    public string SeenVersion { get; set; } = "";

    /// <summary>
    /// Always false: hides <see cref="SeenVersion"/> from the settings page.
    /// </summary>
    public bool HideSeenVersion => false;
}
