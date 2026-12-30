namespace WorkBars;

/// <summary>
/// The captions of the bars this mod showed at the last two ticks, for the interface's thread to tell this mod's bars from the game's and other
/// mods' (<see cref="TaskBarRoom"/> sizes only this mod's). The frame on screen can be a tick behind the world, so the tick before counts too.
/// Replaced whole on each tick, never changed in place, so a reader on another thread sees one set or the other.
/// </summary>
public static class OwnCaptions
{
    /// <summary>
    /// The captions set at the last tick.
    /// </summary>
    static volatile HashSet<string> s_now = [];

    /// <summary>
    /// The captions set at the tick before.
    /// </summary>
    static volatile HashSet<string> s_before = [];

    /// <summary>
    /// Records <paramref name="captions"/> as the bars set at this tick.
    /// </summary>
    public static void Publish(IEnumerable<string> captions)
    {
        s_before = s_now;
        s_now = new HashSet<string>(captions, StringComparer.Ordinal);
    }

    /// <summary>
    /// Whether a bar captioned <paramref name="caption"/> is this mod's.
    /// </summary>
    public static bool Contains(string caption) => s_now.Contains(caption) || s_before.Contains(caption);
}
