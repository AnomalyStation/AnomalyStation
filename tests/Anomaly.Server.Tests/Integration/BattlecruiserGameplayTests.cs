using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Server.Tests.M3Maps.R4;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The Syndicate battlecruiser through the real server on MetaStation: the call loads the Starfury in deep space with its crew
/// spawners and the station hears the warning; a ghost takes a spawner and wakes as a battlecruiser crewman with the nuke objective and
/// the self destruct code; the same ghost cannot take a second spawner.
/// </summary>
public class BattlecruiserGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Do(RealHeadlessWorld w, Action f)
    {
        using (w.World.Enter())
            f();
    }

    [MetaServerFact]
    public void On_MetaStation_the_battlecruiser_loads_and_a_ghost_wakes_as_its_crewman()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19996, TimeoutSteps = 90000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player crew = w.Join("Crew");
        RealHeadlessWorld.Player volunteer = w.Join("Volunteer");
        mob_living volunteerBody = w.MobOf(volunteer);
        var crewChat = new List<string>();
        crew.Client.ServerTextReceived += t => crewChat.Add(t.Html);
        w.Run(4 * Second);
        Do(w, () => volunteerBody.ghostize(Dm.FALSE));
        w.Run(Second);

        // the call: the ghosts' poll (nobody signs up), the ship in deep space, the warning
        Do(w, () => Waiting.Detach(summon_battlecruiser()));
        w.Run(33 * Second);
        var spawners = In(w, () => Dm.each<obj_effect_mob_spawn_ghost_role_human_syndicate_battlecruiser>(Dm.world).ToList());
        Assert.NotEmpty(spawners);
        Assert.All(spawners, s => Assert.Equal(In(w, () => SSmapping.empty_space.z_value), s.z));
        Assert.Contains(crewChat, t => t.Contains("Unidentified armed ship", StringComparison.Ordinal));

        // a ghost takes the first spawner
        mob ghost = In(w, () => Dm.each<mob_dead_observer>(Dm.world).Single(g => g.client != null && g.ckey == "volunteer"));
        var spawner = spawners[0];
        Do(w, () => spawner.create_from_ghost(ghost as mob_dead_observer));
        w.Run(3 * Second);
        var crewman = In(w, () => Dm.each<mob_living_carbon_human>(Dm.world).Single(h => h.ckey == "volunteer"));
        var antag = In(w, () => crewman.mind.has_antag_datum(typeof(datum_antagonist_battlecruiser))) as datum_antagonist_battlecruiser;
        Assert.NotNull(antag);
        Assert.Equal(1, In(w, () => Dm.length(antag.objectives)));
        Assert.True(In(w, () => Dm.@in(crewman.ckey, (antag.get_team() as datum_team_battlecruiser).players_spawned)));

        // the ghost used up its chance
        Assert.False(In(w, () => Dm.truthy(spawners[1].allow_spawn(crewman, Dm.TRUE))));
    }
}
