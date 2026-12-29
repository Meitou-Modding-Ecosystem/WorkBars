using Meitou.Simulation;

namespace WorkBars;

/// <summary>
/// For other mods (docs/work-bars.md "Captions from other mods"): a short note added to the bar of a character Work Bars shows a bar for, such
/// as "taught by Hollin, x1.7". Call it by reflection so your mod still runs without Work Bars: type <c>WorkBars.WorkBarsApi</c> in assembly
/// <c>WorkBars</c>; read <see cref="Version"/> first.
/// </summary>
public static class WorkBarsApi
{
    /// <summary>
    /// The API's version: 1 has <see cref="AddCaption"/> and <see cref="RemoveCaption"/>.
    /// </summary>
    public const int Version = 1;

    static readonly Lock Gate = new();

    /// <summary>
    /// The registered captions, replaced whole on each change so a tick reads them without the lock.
    /// </summary>
    static volatile Func<World, CharacterId, string?>[] s_captions = [];

    /// <summary>
    /// Adds a caption: asked once a tick for each character Work Bars shows a bar for, on the thread that ticks the world, after every other
    /// system. Its text (null or blank for none) is added to the bar in brackets: "Dried meat (taught by Hollin, x1.7)". A caption that throws
    /// is dropped. Adding the same caption twice adds it once.
    /// </summary>
    public static void AddCaption(Func<World, CharacterId, string?> caption)
    {
        ArgumentNullException.ThrowIfNull(caption);
        lock (Gate)
        {
            if (!s_captions.Contains(caption)) s_captions = [.. s_captions, caption];
        }
    }

    /// <summary>
    /// Removes a caption added with <see cref="AddCaption"/>; false when it was not there.
    /// </summary>
    public static bool RemoveCaption(Func<World, CharacterId, string?> caption)
    {
        lock (Gate)
        {
            if (!s_captions.Contains(caption)) return false;
            s_captions = [.. s_captions.Where(c => c != caption)];
            return true;
        }
    }

    /// <summary>
    /// Every added caption's text for <paramref name="who"/>, trimmed, without the null or blank ones (<see cref="BarDetails.Captioned"/> puts
    /// them in brackets after the bar's own details).
    /// </summary>
    internal static IReadOnlyList<string> Notes(World world, CharacterId who)
    {
        var captions = s_captions;
        if (captions.Length == 0) return [];

        List<string>? texts = null;
        foreach (var caption in captions)
        {
            string? text;
            try
            {
                text = caption(world, who);
            }
            catch (Exception)
            {
                RemoveCaption(caption);
                continue;
            }

            if (!string.IsNullOrWhiteSpace(text)) (texts ??= []).Add(text.Trim());
        }

        return texts is null ? [] : texts;
    }
}
