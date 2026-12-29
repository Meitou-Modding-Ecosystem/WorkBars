using GutenStructure.Localisation;

namespace WorkBars;

/// <summary>
/// The details a bar's caption adds in brackets (docs/work-bars.md "What a bar shows"): the queue count and the time left, as the player reads them.
/// </summary>
public static class BarDetails
{
    /// <summary>
    /// A fixed-amount bill's "3 of 10": the one being made and the amount.
    /// </summary>
    public static string Count(int current, int total) => ModText.Format("{1} of {2}", current, total);

    /// <summary>
    /// A stock bill's "4 of 10 in stock": what the settlement holds and the target.
    /// </summary>
    public static string Stock(int stock, int target) => ModText.Format("{1} of {2} in stock", stock, target);

    /// <summary>
    /// A time left of <paramref name="hours"/> game hours, rounded: "~25m" under an hour, "~2h 10m" under a day (to 5 minutes), "~3d 4h" beyond.
    /// </summary>
    public static string TimeLeft(double hours)
    {
        int minutes = (int)Math.Max(1, Math.Round(hours * 60));
        if (minutes < 60) return ModText.Format("~{1}m", minutes);

        minutes = (int)(Math.Round(minutes / 5.0) * 5);
        if (minutes < 24 * 60) return ModText.Format("~{1}h {2}m", minutes / 60, minutes % 60);

        int wholeHours = (int)Math.Round(minutes / 60.0);
        return ModText.Format("~{1}d {2}h", wholeHours / 24, wholeHours % 24);
    }

    /// <summary>
    /// <paramref name="caption"/> with <paramref name="details"/> and then other mods' <paramref name="notes"/> in brackets, the details joined by
    /// ", ", the notes by "; " ("Plank (3 of 10, ~2h 10m; taught by Hollin)"); the caption alone with neither.
    /// </summary>
    public static string Captioned(string caption, IReadOnlyList<string> details, IReadOnlyList<string> notes)
    {
        string inside = string.Join("; ", new[] { string.Join(", ", details), string.Join("; ", notes) }.Where(part => part.Length > 0));
        return inside.Length == 0 ? caption : $"{caption} ({inside})";
    }
}
