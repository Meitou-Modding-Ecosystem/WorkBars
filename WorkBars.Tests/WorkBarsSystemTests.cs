using Meitou.Data.Gameplay.Construction;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Production;

namespace WorkBars.Tests;

/// <summary>
/// Who gets a bar (docs/work-bars.md): characters that did machine work this tick, the player's own unless the setting says everyone; bars come off
/// once the work stops or the setting is turned off, and another mod's bar is left alone.
/// </summary>
public sealed class WorkBarsSystemTests
{
    [Fact]
    public void Only_a_player_character_working_a_machine_gets_a_bar()
    {
        var world = NewWorld();
        var worker = Put(world, player: true, operating: true);
        var walking = Put(world, player: true, operating: false);
        var townsman = Put(world, player: false, operating: true);

        var bars = WorkBarsSystem.Bars(world, everyone: false, Stove, new Names()).ToList();

        var (who, bar) = Assert.Single(bars);
        Assert.Equal(worker, who);
        Assert.Equal(new TaskBar("item:dried meat", 0.6f), bar);
        Assert.DoesNotContain(bars, b => b.Who == walking || b.Who == townsman);
    }

    [Fact]
    public void Everyone_working_a_machine_gets_a_bar_with_the_everyone_setting()
    {
        var world = NewWorld();
        var worker = Put(world, player: true, operating: true);
        var townsman = Put(world, player: false, operating: true);

        var bars = WorkBarsSystem.Bars(world, everyone: true, Stove, new Names()).Select(b => b.Who).ToList();

        Assert.Equal(new[] { worker, townsman }, bars);
    }

    [Fact]
    public void A_character_at_a_site_with_no_machine_gets_no_bar()
    {
        var world = NewWorld();
        Put(world, player: true, operating: true);

        Assert.Empty(WorkBarsSystem.Bars(world, everyone: true, _ => null, new Names()));
    }

    [Fact]
    public void The_system_sets_bars_and_takes_them_off_when_the_work_stops()
    {
        var world = NewWorld();
        var worker = Put(world, player: true, operating: true);
        var system = new WorkBarsSystem(new WorkBarsSettings(), production: null, (_, site) => Stove(site));

        system.SlowWorld(world);
        Assert.Equal(1, system.Shown);
        Assert.Equal("dried meat", Cold(world, worker).ModTaskBar?.Text);

        Cold(world, worker).Operating = false;
        system.SlowWorld(world);

        Assert.Null(Cold(world, worker).ModTaskBar);
        Assert.Equal(0, system.Shown);
    }

    [Fact]
    public void Turning_the_setting_off_takes_the_bars_off()
    {
        var world = NewWorld();
        var worker = Put(world, player: true, operating: true);
        var settings = new WorkBarsSettings();
        var system = new WorkBarsSystem(settings, production: null, (_, site) => Stove(site));
        system.SlowWorld(world);

        settings.Shown = false;
        system.SlowWorld(world);

        Assert.Null(Cold(world, worker).ModTaskBar);
        Assert.Equal(0, system.Shown);
    }

    [Fact]
    public void Another_mods_bar_set_since_stays()
    {
        var world = NewWorld();
        var worker = Put(world, player: true, operating: true);
        var bars = new ShownBars();
        bars.Show(world, [(worker, new TaskBar("Cooking", 0.1f))]);
        var theirs = new TaskBar("Fishing", 0.3f);
        Cold(world, worker).ModTaskBar = theirs;

        bars.Show(world, []);

        Assert.Equal(theirs, Cold(world, worker).ModTaskBar);
    }

    /// <summary>
    /// The stove every operating test character works: dried meat, 60% along.
    /// </summary>
    static Machine? Stove(string site) =>
        new() { Site = site, Data = new MachineData { Id = "stove", Name = "Stove" }, Output = new OutputSlot(new RecipeOutput("dried meat", 10)) { Progress = 0.6f } };

    /// <summary>
    /// An empty world on flat ground.
    /// </summary>
    static World NewWorld() => new(new WorldSettings(), new OpenGroundWalkability((_, _) => 0));

    /// <summary>
    /// A character in <paramref name="world"/>, the player's or not, working the stove this tick or not.
    /// </summary>
    static CharacterId Put(World world, bool player, bool operating) =>
        world.Characters.Spawn(new CharacterHot { Health = 100 },
            new CharacterCold { IsPlayer = player, Operating = operating, OperateSite = "stove", Medical = new MedicalState([]) }, 0);

    /// <summary>
    /// The character's cold data.
    /// </summary>
    static CharacterCold Cold(World world, CharacterId id) => world.Characters.Cold(id.Slot)!;
}
