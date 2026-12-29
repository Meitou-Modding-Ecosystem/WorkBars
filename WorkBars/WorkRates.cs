namespace WorkBars;

/// <summary>
/// How fast each machine's bar fills, for its time left (docs/work-bars.md "Time left"): measured from the bar itself over game time, so the
/// worker's skill, power, the machine's speed and the game's production speed setting all count. Not saved: after a load a bar shows its time
/// left again once it has filled for a while.
/// </summary>
public sealed class WorkRates
{
    /// <summary>
    /// The game hours a measurement spans before it counts: shorter spans are mostly rounding.
    /// </summary>
    public const double SpanHours = 0.05;

    /// <summary>
    /// How much a new measurement moves the rate: the rest is the rate measured before, which steadies it.
    /// </summary>
    const double Weight = 0.3;

    /// <summary>
    /// Each machine's work: what it makes, the fill and hour the current measurement started at, and the rate (fill per game hour, 0: not yet).
    /// </summary>
    readonly Dictionary<string, (string Caption, float From, double Since, double Rate)> _machines = [];

    /// <summary>
    /// Notes machine <paramref name="site"/>'s bar captioned <paramref name="caption"/> at <paramref name="progress"/> at game hour
    /// <paramref name="hours"/>, and returns the game hours left to fill it; null until the rate is known. A new caption starts again; a fill that
    /// went back (the next one begun) starts a new measurement and keeps the rate.
    /// </summary>
    public double? HoursLeft(string site, string caption, float progress, double hours)
    {
        if (!_machines.TryGetValue(site, out var known) || known.Caption != caption || hours < known.Since)
        {
            _machines[site] = (caption, progress, hours, 0);
            return null;
        }

        double rate = known.Rate;
        if (progress < known.From) known = known with { From = progress, Since = hours };
        else if (hours - known.Since >= SpanHours)
        {
            double measured = (progress - known.From) / (hours - known.Since);
            rate = rate > 0 ? rate + Weight * (measured - rate) : measured;
            known = known with { From = progress, Since = hours };
        }

        _machines[site] = known with { Rate = rate };
        return rate > 0 ? Math.Max(0, 1 - progress) / rate : null;
    }

    /// <summary>
    /// Forgets every machine not in <paramref name="worked"/>: no one works it now.
    /// </summary>
    public void Keep(IReadOnlySet<string> worked)
    {
        foreach (var site in _machines.Keys.Where(site => !worked.Contains(site)).ToList()) _machines.Remove(site);
    }
}
