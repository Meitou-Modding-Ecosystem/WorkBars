using Meitou.Simulation;

namespace WorkBars;

/// <summary>
/// The bars this mod shows (engine <c>CharacterCold.ModTaskBar</c>, the bar the game draws over a character picking a lock): set again each tick
/// from what the tick worked out; a bar set at the last tick and not now is taken off, but only while it is still this mod's (another mod may have
/// set its own since). Display only: not saved, set again by the first tick after a load.
/// </summary>
public sealed class ShownBars
{
    /// <summary>
    /// The bars set at the last tick, by character.
    /// </summary>
    Dictionary<CharacterId, TaskBar> _shown = [];

    /// <summary>
    /// How many characters have this mod's bar.
    /// </summary>
    public int Count => _shown.Count;

    /// <summary>
    /// Shows <paramref name="bars"/> (the last one for a character wins) and takes off this mod's bars of characters no longer in them.
    /// </summary>
    public void Show(World world, IEnumerable<(CharacterId Who, TaskBar Bar)> bars)
    {
        var next = new Dictionary<CharacterId, TaskBar>();
        foreach (var (who, bar) in bars) next[who] = bar;

        TakeOff(world, _shown.Where(shown => !next.ContainsKey(shown.Key)));

        foreach (var (who, bar) in next)
        {
            if (Cold(world, who) is { } cold) cold.ModTaskBar = bar;
        }

        _shown = next;
        OwnCaptions.Publish(next.Values.Select(bar => bar.Text));
    }

    /// <summary>
    /// Takes off every bar this mod shows.
    /// </summary>
    public void Clear(World world)
    {
        if (_shown.Count == 0) return;

        TakeOff(world, _shown);
        _shown = [];
        OwnCaptions.Publish([]);
    }

    /// <summary>
    /// Takes off each of <paramref name="bars"/> whose character still shows it.
    /// </summary>
    static void TakeOff(World world, IEnumerable<KeyValuePair<CharacterId, TaskBar>> bars)
    {
        foreach (var (who, bar) in bars)
        {
            if (Cold(world, who) is { } cold && cold.ModTaskBar == bar) cold.ModTaskBar = null;
        }
    }

    /// <summary>
    /// The character's cold data while it is in the world; null once it is gone.
    /// </summary>
    static CharacterCold? Cold(World world, CharacterId who) =>
        world.Characters.TryResolveNext(who, out int slot) ? world.Characters.Cold(slot) : null;
}
