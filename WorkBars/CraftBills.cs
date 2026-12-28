using System.Reflection;
using Meitou.Data.Gameplay.Construction;
using Meitou.Simulation.Production;

namespace WorkBars;

/// <summary>
/// A crafting bench's bills (Meitou 0.53.0 crafting bills, docs/work-bars.md "Queue count"): the craft the bench works on and the bill it belongs
/// to. Read by reflection, so the mod keeps running on a game older than the bills (the mod's floor): there a bench works its first craft and
/// no craft has a bill.
/// </summary>
public static class CraftBills
{
    /// <summary>
    /// <c>CraftState.NextCraft</c>: the first craft whose bill still needs work; null on a game without bills.
    /// </summary>
    static readonly PropertyInfo? s_nextCraft = typeof(CraftState).GetProperty("NextCraft");

    /// <summary>
    /// <c>CraftJob.Bill</c>; null on a game without bills.
    /// </summary>
    static readonly PropertyInfo? s_bill = typeof(CraftJob).GetProperty("Bill");

    /// <summary>
    /// <c>CraftBill.Id</c> and <c>CraftBill.Settings</c>.
    /// </summary>
    static readonly PropertyInfo? s_id = s_bill?.PropertyType.GetProperty("Id"), s_settings = s_bill?.PropertyType.GetProperty("Settings");

    /// <summary>
    /// <c>CraftBillSettings.Remaining</c> and <c>CraftBillSettings.StockTarget</c>.
    /// </summary>
    static readonly PropertyInfo? s_remaining = s_settings?.PropertyType.GetProperty("Remaining"),
        s_target = s_settings?.PropertyType.GetProperty("StockTarget");

    /// <summary>
    /// <c>CraftBillSettings.CountStock</c>: a stock bill's count of the settlement's stock, with its grade filter.
    /// </summary>
    static readonly MethodInfo? s_countStock = s_settings?.PropertyType.GetMethod("CountStock", BindingFlags.Public | BindingFlags.Static);

    /// <summary>
    /// <c>CraftState.BillStock</c> and <c>CraftState.GradedBillStock</c>: the bench settlement's stock, refreshed by the production system.
    /// </summary>
    static readonly PropertyInfo? s_baseStock = typeof(CraftState).GetProperty("BillStock", BindingFlags.NonPublic | BindingFlags.Instance),
        s_gradedStock = typeof(CraftState).GetProperty("GradedBillStock", BindingFlags.NonPublic | BindingFlags.Instance);

    /// <summary>
    /// The craft <paramref name="craft"/> works on: the first whose bill needs work, or the first in the queue on a game without bills; null when
    /// none does.
    /// </summary>
    public static CraftJob? Worked(CraftState craft)
    {
        if (s_nextCraft is null) return craft.Queue is [var first, ..] ? first : null;

        return s_nextCraft.GetValue(craft) as CraftJob;
    }

    /// <summary>
    /// The bill of <paramref name="job"/> on bench <paramref name="craft"/>; null for a craft without one (a single craft, or a game without
    /// bills).
    /// </summary>
    public static BillCount? Of(CraftState craft, CraftJob job)
    {
        if (s_bill?.GetValue(job) is not { } bill || s_id?.GetValue(bill) is not Guid id || s_settings?.GetValue(bill) is not { } settings) return null;
        if (s_remaining?.GetValue(settings) is not int remaining) return null;

        if (s_target?.GetValue(settings) is not int target) return new BillCount(id, remaining, null, null);

        return new BillCount(id, remaining, target, Stock(craft, job.Option, settings));
    }

    /// <summary>
    /// A stock bill's count of what its bench's settlement holds of <paramref name="option"/>'s item, with the bill's grade filter where the game
    /// has one (after Meitou 0.56); null when the game does not tell.
    /// </summary>
    static int? Stock(CraftState craft, CraftOption option, object settings)
    {
        if (s_baseStock?.GetValue(craft) is not IReadOnlyDictionary<string, int> baseStock) return null;
        if (s_countStock is null || s_gradedStock?.GetValue(craft) is not { } graded) return baseStock.GetValueOrDefault(option.Item);

        try
        {
            return s_countStock.Invoke(null, [baseStock, graded, option.Kind, option.Item, option.Level, settings]) as int?;
        }
        catch (Exception e) when (e is TargetInvocationException or ArgumentException)
        {
            return null;
        }
    }
}

/// <summary>
/// A crafting bill as a bar counts it: its identity, how many are left to make, and for a bill that crafts until the settlement holds a stock,
/// that stock target and how much the settlement holds now (null when the game does not tell).
/// </summary>
public readonly record struct BillCount(Guid Id, int Remaining, int? StockTarget, int? Stock);
