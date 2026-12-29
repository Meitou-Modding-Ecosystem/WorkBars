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
    static readonly PropertyInfo? NextCraft = typeof(CraftState).GetProperty("NextCraft");

    /// <summary>
    /// <c>CraftJob.Bill</c>; null on a game without bills.
    /// </summary>
    static readonly PropertyInfo? BillProperty = typeof(CraftJob).GetProperty("Bill");

    /// <summary>
    /// <c>CraftBill.Id</c> and <c>CraftBill.Settings</c>.
    /// </summary>
    static readonly PropertyInfo? IdProperty = BillProperty?.PropertyType.GetProperty("Id"), SettingsProperty = BillProperty?.PropertyType.GetProperty("Settings");

    /// <summary>
    /// <c>CraftBillSettings.Remaining</c> and <c>CraftBillSettings.StockTarget</c>.
    /// </summary>
    static readonly PropertyInfo? RemainingProperty = SettingsProperty?.PropertyType.GetProperty("Remaining"),
        TargetProperty = SettingsProperty?.PropertyType.GetProperty("StockTarget");

    /// <summary>
    /// <c>CraftBillSettings.CountStock</c>: a stock bill's count of the settlement's stock, with its grade filter.
    /// </summary>
    static readonly MethodInfo? CountStock = SettingsProperty?.PropertyType.GetMethod("CountStock", BindingFlags.Public | BindingFlags.Static);

    /// <summary>
    /// <c>CraftState.BillStock</c> and <c>CraftState.GradedBillStock</c>: the bench settlement's stock, refreshed by the production system.
    /// </summary>
    static readonly PropertyInfo? BaseStock = typeof(CraftState).GetProperty("BillStock", BindingFlags.NonPublic | BindingFlags.Instance),
        GradedStock = typeof(CraftState).GetProperty("GradedBillStock", BindingFlags.NonPublic | BindingFlags.Instance);

    /// <summary>
    /// The craft <paramref name="craft"/> works on: the first whose bill needs work, or the first in the queue on a game without bills; null when
    /// none does.
    /// </summary>
    public static CraftJob? Worked(CraftState craft)
    {
        if (NextCraft is null) return craft.Queue is [var first, ..] ? first : null;

        return NextCraft.GetValue(craft) as CraftJob;
    }

    /// <summary>
    /// The bill of <paramref name="job"/> on bench <paramref name="craft"/>; null for a craft without one (a single craft, or a game without
    /// bills).
    /// </summary>
    public static BillCount? Of(CraftState craft, CraftJob job)
    {
        if (BillProperty?.GetValue(job) is not { } bill || IdProperty?.GetValue(bill) is not Guid id || SettingsProperty?.GetValue(bill) is not { } settings) return null;
        if (RemainingProperty?.GetValue(settings) is not int remaining) return null;

        if (TargetProperty?.GetValue(settings) is not int target) return new BillCount(id, remaining, null, null);

        return new BillCount(id, remaining, target, Stock(craft, job.Option, settings));
    }

    /// <summary>
    /// A stock bill's count of what its bench's settlement holds of <paramref name="option"/>'s item, with the bill's grade filter where the game
    /// has one (after Meitou 0.56); null when the game does not tell.
    /// </summary>
    static int? Stock(CraftState craft, CraftOption option, object settings)
    {
        if (BaseStock?.GetValue(craft) is not IReadOnlyDictionary<string, int> baseStock) return null;
        if (CountStock is null || GradedStock?.GetValue(craft) is not { } graded) return baseStock.GetValueOrDefault(option.Item);

        try
        {
            return CountStock.Invoke(null, [baseStock, graded, option.Kind, option.Item, option.Level, settings]) as int?;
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
