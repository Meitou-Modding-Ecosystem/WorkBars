using Meitou.Data.Gameplay.Construction;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Production;

namespace WorkBars.Tests;

/// <summary>
/// The queue count and the time left a bar adds (docs/work-bars.md "Queue count", "Time left"): a crafting bill's "3 of 10" kept through a load and
/// raised with the amount, a stock bill's stock against its target, the bench's working bill rather than a finished one, the time left measured
/// from the fill, the settings that turn each off, and the caption's layout with other mods' notes.
/// </summary>
[Collection(OwnCaptionsCollection.Name)]
public sealed class QueueAndTimeTests
{
    [Fact]
    public void A_bill_counts_from_its_amount_and_follows_what_the_player_adds()
    {
        var totals = new BillTotals();
        var bill = Guid.NewGuid();

        Assert.Equal((1, 10), totals.Count("bench", bill, 10));
        Assert.Equal((3, 10), totals.Count("bench", bill, 8));
        Assert.Equal((3, 15), totals.Count("bench", bill, 13));
        Assert.Null(totals.Count("bench", bill, 0));
    }

    [Fact]
    public void A_bills_amount_survives_a_save_and_load()
    {
        var totals = new BillTotals();
        var bill = Guid.NewGuid();
        totals.Count("bench", bill, 10);
        totals.Count("bench", bill, 7);

        using var saved = new MemoryStream();
        totals.Write(saved);
        saved.Position = 0;
        var loaded = new BillTotals();
        loaded.Read(saved);

        Assert.Equal((5, 10), loaded.Count("bench", bill, 6));
    }

    [Fact]
    public void Damaged_save_data_loads_as_no_bills()
    {
        var totals = new BillTotals();
        totals.Read(new MemoryStream([1, 2, 3]));
        Assert.Equal(0, totals.Known);

        totals.Read(new MemoryStream([9, 0, 0, 0, 1, 0, 0, 0]));
        Assert.Equal(0, totals.Known);
    }

    [Fact]
    public void A_bill_gone_from_its_bench_is_forgotten_and_others_stay()
    {
        var totals = new BillTotals();
        Guid gone = Guid.NewGuid(), kept = Guid.NewGuid(), elsewhere = Guid.NewGuid();
        totals.Count("bench", gone, 5);
        totals.Count("bench", kept, 5);
        totals.Count("other bench", elsewhere, 5);

        totals.Keep("bench", new HashSet<Guid> { kept });

        Assert.Equal(2, totals.Known);
        Assert.Equal((1, 3), totals.Count("bench", gone, 3));
    }

    [Fact]
    public void The_time_left_comes_from_how_fast_the_bar_fills()
    {
        var rates = new WorkRates();

        Assert.Null(rates.HoursLeft("stove", "Dried meat", 0.1f, 10));
        Assert.Null(rates.HoursLeft("stove", "Dried meat", 0.1f + 0.01f, 10 + WorkRates.SpanHours / 2));
        double? left = rates.HoursLeft("stove", "Dried meat", 0.2f, 10.5);

        Assert.Equal(4, left!.Value, 3);
    }

    [Fact]
    public void A_new_item_keeps_the_rate_and_a_new_caption_starts_again()
    {
        var rates = new WorkRates();
        rates.HoursLeft("stove", "Dried meat", 0f, 0);
        rates.HoursLeft("stove", "Dried meat", 0.5f, 1);

        Assert.Equal(2, rates.HoursLeft("stove", "Dried meat", 0f, 1.01)!.Value, 3);
        Assert.Null(rates.HoursLeft("stove", "Foodcube", 0f, 1.02));
    }

    [Theory]
    [InlineData(0.001, "~1m")]
    [InlineData(0.4, "~24m")]
    [InlineData(2.16, "~2h 10m")]
    [InlineData(23.99, "~1d 0h")]
    [InlineData(76.2, "~3d 4h")]
    public void A_time_left_is_rounded_for_reading(double hours, string shown) => Assert.Equal(shown, BarDetails.TimeLeft(hours));

    [Fact]
    public void Details_come_before_other_mods_notes_in_one_bracket()
    {
        Assert.Equal("Plank", BarDetails.Captioned("Plank", [], []));
        Assert.Equal("Plank (3 of 10, ~2h 10m)", BarDetails.Captioned("Plank", ["3 of 10", "~2h 10m"], []));
        Assert.Equal("Plank (taught; tired)", BarDetails.Captioned("Plank", [], ["taught", "tired"]));
        Assert.Equal("Plank (3 of 10; taught)", BarDetails.Captioned("Plank", ["3 of 10"], ["taught"]));
    }

    [Fact]
    public void A_bench_shows_the_bill_it_works_on_not_a_finished_one()
    {
        var bench = Bench(Bill("katana", "Katana", left: 0), Bill("sabre", "Sabre", left: 4, progress: 0.3f));

        Assert.Equal(new TaskBar("craft:Sabre", 0.3f), MachineBars.Of(bench, new Names()));
    }

    [Fact]
    public void A_bills_bar_counts_which_one_of_how_many_is_being_made()
    {
        var (world, worker) = Worker();
        var job = Bill("plank", "Plank", left: 10);
        var bench = Bench(job);
        var system = new WorkBarsSystem(new WorkBarsSettings(), production: null, (_, _) => bench);

        system.SlowWorld(world);
        Assert.Equal("Plank (1 of 10)", Text(world, worker));

        job.Bill = job.Bill! with { Settings = job.Bill.Settings with { Remaining = 8 } };
        system.SlowWorld(world);
        Assert.Equal("Plank (3 of 10)", Text(world, worker));
    }

    [Fact]
    public void A_stock_bills_bar_shows_the_stock_against_its_target()
    {
        var (world, worker) = Worker();
        var job = new CraftJob(Recipe("plank", "Plank")) { Bill = new CraftBill(Guid.NewGuid(), new CraftBillSettings("Planks", 0, StockTarget: 10)) };
        var system = new WorkBarsSystem(new WorkBarsSettings(), production: null, (_, _) => Bench(job));

        system.SlowWorld(world);

        Assert.Equal("Plank (0 of 10 in stock)", Text(world, worker));
    }

    [Fact]
    public void A_bar_shows_its_time_left_once_it_has_filled_for_a_while()
    {
        var (world, worker) = Worker();
        var job = Bill("plank", "Plank", left: 2);
        var system = new WorkBarsSystem(new WorkBarsSettings(), production: null, (_, _) => Bench(job));

        system.SlowWorld(world);
        world.GameHours += 1;
        job.Progress = 0.25f;
        system.SlowWorld(world);

        Assert.Equal("Plank (1 of 2, ~3h 0m)", Text(world, worker));
    }

    [Fact]
    public void The_settings_turn_the_count_and_the_time_left_off()
    {
        var (world, worker) = Worker();
        var job = Bill("plank", "Plank", left: 2);
        var settings = new WorkBarsSettings { QueueCount = false, TimeLeft = false };
        var system = new WorkBarsSystem(settings, production: null, (_, _) => Bench(job));

        system.SlowWorld(world);
        world.GameHours += 1;
        job.Progress = 0.25f;
        system.SlowWorld(world);

        Assert.Equal("Plank", Text(world, worker));
    }

    /// <summary>
    /// A craft of <paramref name="item"/> named <paramref name="name"/> on a fixed-amount bill with <paramref name="left"/> to make.
    /// </summary>
    static CraftJob Bill(string item, string name, int left, float progress = 0) =>
        new(Recipe(item, name)) { Bill = new CraftBill(Guid.NewGuid(), new CraftBillSettings(name, left)), Progress = progress };

    /// <summary>
    /// A crafting bench queuing <paramref name="jobs"/>.
    /// </summary>
    static Machine Bench(params CraftJob[] jobs)
    {
        var craft = new CraftState();
        craft.Queue.AddRange(jobs);
        return new Machine { Site = "bench", Data = new MachineData { Id = "bench", Name = "Bench" }, Craft = craft };
    }

    /// <summary>
    /// A craft of item record <paramref name="item"/> named <paramref name="name"/>.
    /// </summary>
    static CraftRecipe Recipe(string item, string name) => new(new CraftOption(CraftKind.Item, item, null, 1, 1), name, 4, [], 1);

    /// <summary>
    /// A world with one player character working the bench.
    /// </summary>
    static (World World, CharacterId Worker) Worker()
    {
        var world = new World(new WorldSettings(), new OpenGroundWalkability((_, _) => 0));
        var id = world.Characters.Spawn(new CharacterHot { Health = 100 },
            new CharacterCold { IsPlayer = true, Operating = true, OperateSite = "bench", Medical = new MedicalState([]) }, 0);
        return (world, id);
    }

    /// <summary>
    /// The caption of <paramref name="who"/>'s bar.
    /// </summary>
    static string? Text(World world, CharacterId who) => world.Characters.Cold(who.Slot)?.ModTaskBar?.Text;
}
