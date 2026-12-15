using Meitou.Data.Gameplay.Construction;
using Meitou.Simulation;
using Meitou.Simulation.Production;

namespace WorkBars.Tests;

/// <summary>
/// What a machine's bar shows (docs/work-bars.md "What a bar shows"): the first craft of a bench, the research being worked, the plant being
/// harvested or the item being made, and nothing at a training dummy or a machine with nothing to show.
/// </summary>
public sealed class MachineBarsTests
{
    [Fact]
    public void A_crafting_bench_shows_its_first_craft()
    {
        var craft = new CraftState();
        craft.Queue.Add(new CraftJob(Recipe("katana", "Katana")) { Progress = 0.4f });
        craft.Queue.Add(new CraftJob(Recipe("sabre", "Sabre")) { Progress = 0.9f });
        var bench = new Machine { Site = "bench", Data = Data("Weapon smithy"), Craft = craft };

        Assert.Equal(new TaskBar("craft:Katana", 0.4f), MachineBars.Of(bench, new Names()));
    }

    [Fact]
    public void A_crafting_bench_with_an_empty_queue_shows_nothing()
    {
        var bench = new Machine { Site = "bench", Data = Data("Weapon smithy"), Craft = new CraftState() };

        Assert.Null(MachineBars.Of(bench, new Names()));
    }

    [Fact]
    public void A_research_bench_shows_the_research_being_worked()
    {
        var bench = new Machine { Site = "bench", Data = Data("Research bench", MachineData.ResearchFunction) };

        Assert.Equal(new TaskBar("Hydroponics", 0.25f), MachineBars.Of(bench, new Names { Researching = ("Hydroponics", 0.25f) }));
        Assert.Null(MachineBars.Of(bench, new Names()));
    }

    [Fact]
    public void A_farm_shows_the_plant_being_harvested()
    {
        var farm = new Machine
        {
            Site = "field", Data = Data("Wheat farm"), Output = new OutputSlot(new RecipeOutput("wheat", 50)) { Progress = 0.9f },
            Farm = new FarmState(25) { HarvestProgress = 0.3f },
        };

        Assert.Equal(new TaskBar("item:wheat", 0.3f), MachineBars.Of(farm, new Names()));
    }

    [Fact]
    public void A_machine_with_an_output_shows_the_item_it_makes()
    {
        var stove = new Machine { Site = "stove", Data = Data("Stove"), Output = new OutputSlot(new RecipeOutput("dried meat", 10)) { Progress = 0.6f } };

        Assert.Equal(new TaskBar("item:dried meat", 0.6f), MachineBars.Of(stove, new Names()));
    }

    [Fact]
    public void A_training_dummy_shows_none_since_the_game_draws_its_own()
    {
        var dummy = new Machine
        {
            Site = "dummy", Data = Data("Training dummy", MachineData.TrainingFunction) with { Stat = 1 },
            Output = new OutputSlot(new RecipeOutput("nothing", 1)) { Progress = 0.5f },
        };

        Assert.Null(MachineBars.Of(dummy, new Names()));
    }

    [Fact]
    public void A_machine_without_an_output_shows_nothing()
    {
        var generator = new Machine { Site = "generator", Data = Data("Wind generator") };

        Assert.Null(MachineBars.Of(generator, new Names()));
    }

    [Theory]
    [InlineData(-1f, 0f)]
    [InlineData(0.4f, 0.4f)]
    [InlineData(3f, 1f)]
    [InlineData(float.NaN, 0f)]
    public void A_bars_fill_is_clamped(float progress, float fill) => Assert.Equal(fill, MachineBars.Bar("Stove", progress).Progress, 0.0001f);

    /// <summary>
    /// A machine record named <paramref name="name"/> of building function <paramref name="function"/> (-1: none).
    /// </summary>
    static MachineData Data(string name, int function = -1) => new() { Id = name.ToLowerInvariant(), Name = name, Function = function };

    /// <summary>
    /// A craft of item record <paramref name="item"/> named <paramref name="name"/>.
    /// </summary>
    static CraftRecipe Recipe(string item, string name) => new(new CraftOption(CraftKind.Item, item, null, 1, 1), name, 4, [], 1);
}
