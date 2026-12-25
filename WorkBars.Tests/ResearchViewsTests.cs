using System.Numerics;
using System.Reflection;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Player;
using Meitou.Simulation.Production;

namespace WorkBars.Tests;

/// <summary>
/// Whose research a research bench's bar shows (docs/work-bars.md "What a bar shows"): its building's owner's, so a clan's bench shows the clan's
/// research and not the host's.
/// </summary>
public sealed class ResearchViewsTests
{
    /// <summary>
    /// The host's faction in these worlds.
    /// </summary>
    const int Host = 2;

    /// <summary>
    /// A clan's faction.
    /// </summary>
    const int Clan = 5;

    [Fact]
    public void A_bench_shows_the_research_of_its_owners_faction()
    {
        var world = NewWorld();
        Build(world, "host bench", Host);
        Build(world, "clan bench", Clan);
        var views = new Dictionary<int, ResearchSnapshot> { [Host] = Researching("Hydroponics", 0.25f), [Clan] = Researching("Crossbows", 0.5f) };
        var names = new ProductionNames(world, production: null, owner => views.GetValueOrDefault(owner));

        Assert.Equal(("Crossbows", 0.5f), names.Research("clan bench"));
        Assert.Equal(("Hydroponics", 0.25f), names.Research("host bench"));
        Assert.Null(names.Research("no such bench"));
    }

    [Fact]
    public void The_owner_is_the_played_faction_at_its_index_or_the_host()
    {
        var world = NewWorld();
        var clan = AddClan(world, Clan);

        Assert.True(ResearchViews.PerFaction);
        Assert.Same(clan, ResearchViews.Played(world, Clan));
        Assert.Same(world.Players.Factions[0], ResearchViews.Played(world, Host));
        Assert.Null(ResearchViews.Played(world, 9));
        Assert.Null(ResearchViews.Played(world, -1));
    }

    /// <summary>
    /// A research view whose queue starts with <paramref name="name"/> at <paramref name="progress"/>.
    /// </summary>
    static ResearchSnapshot Researching(string name, float progress) => new(1, 1, [("id", name, progress, 10)], 1, []);

    /// <summary>
    /// An empty world on flat ground, the host playing <see cref="Host"/>.
    /// </summary>
    static World NewWorld()
    {
        var world = new World(new WorldSettings(), new OpenGroundWalkability((_, _) => 0));
        world.Player.Faction = Host;
        return world;
    }

    /// <summary>
    /// A complete building of <paramref name="owner"/> with id <paramref name="id"/>.
    /// </summary>
    static void Build(World world, string id, int owner) =>
        world.Buildings.Add(new BuildSite { Id = id, Record = "bench", Position = Vector3.Zero, Owner = owner, Materials = [], Complete = true });

    /// <summary>
    /// Adds a clan playing <paramref name="faction"/> (the engine's internal roster call, as a joined player's founding does).
    /// </summary>
    static PlayerFaction AddClan(World world, int faction)
    {
        var add = typeof(PlayerRoster).GetMethod("AddFaction", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(int)])
            ?? throw new InvalidOperationException("PlayerRoster.AddFaction(int) is gone: update the test's clan setup.");
        return (PlayerFaction)add.Invoke(world.Players, [faction])!;
    }
}
