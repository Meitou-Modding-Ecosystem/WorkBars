namespace WorkBars;

/// <summary>
/// How many each fixed-amount crafting bill was set to make, for its "3 of 10" (docs/work-bars.md "Queue count"): the game keeps only what is left,
/// so the mod notes the amount the first time it sees a bill and adds what the player adds later. Saved with the world (<see cref="Write"/>), so a
/// load keeps the count; a bill first seen part made counts from what was left then. A bill is forgotten once its bench is worked without it.
/// </summary>
public sealed class BillTotals
{
    /// <summary>
    /// Each bill's bench, amount and the count left when last seen.
    /// </summary>
    readonly Dictionary<Guid, (string Site, int Total, int Left)> _bills = [];

    /// <summary>
    /// The saved format's number.
    /// </summary>
    const int Format = 1;

    /// <summary>
    /// How many bills are known.
    /// </summary>
    public int Known => _bills.Count;

    /// <summary>
    /// Notes that <paramref name="bill"/> at bench <paramref name="site"/> has <paramref name="left"/> to make and returns the one being made and the amount ("3 of 10"); null when
    /// none is left. More left than last seen means the player raised the amount, which raises the total by as many.
    /// </summary>
    public (int Current, int Total)? Count(string site, Guid bill, int left)
    {
        if (left <= 0) return null;

        int total = _bills.TryGetValue(bill, out var known) ? known.Total + Math.Max(0, left - known.Left) : left;
        _bills[bill] = (site, total, left);
        return (total - left + 1, total);
    }

    /// <summary>
    /// Forgets every bill of bench <paramref name="site"/> not in <paramref name="onBench"/>, the bills its queue holds now: removed ones.
    /// </summary>
    public void Keep(string site, IReadOnlySet<Guid> onBench)
    {
        foreach (var bill in _bills.Where(b => b.Value.Site == site && !onBench.Contains(b.Key)).Select(b => b.Key).ToList()) _bills.Remove(bill);
    }

    /// <summary>
    /// Writes the known bills: a format number, a count, then each bill's id, bench, amount and count left.
    /// </summary>
    public void Write(Stream stream)
    {
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write(Format);
        writer.Write(_bills.Count);
        foreach (var (id, (site, total, left)) in _bills)
        {
            writer.Write(id.ToByteArray());
            writer.Write(site);
            writer.Write(total);
            writer.Write(left);
        }
    }

    /// <summary>
    /// Reads the bills <see cref="Write"/> wrote, replacing the known ones; another format reads as none, and a short or damaged stream keeps
    /// what it read before the damage.
    /// </summary>
    public void Read(Stream stream)
    {
        _bills.Clear();
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        try
        {
            if (reader.ReadInt32() != Format) return;

            int count = reader.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                var id = new Guid(reader.ReadBytes(16));
                string site = reader.ReadString();
                int total = reader.ReadInt32(), left = reader.ReadInt32();
                if (total > 0 && left > 0 && left <= total) _bills[id] = (site, total, left);
            }
        }
        catch (Exception e) when (e is EndOfStreamException or ArgumentException)
        {
        }
    }
}
