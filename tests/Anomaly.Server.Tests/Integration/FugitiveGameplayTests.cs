using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The fugitives and their hunters through the real server on MetaStation. A ghost volunteers and the live "Fugitive" ruleset makes
/// him a prison escapee in maintenance: his client owns the renamed body, gets the greeting and the generic antagonist info window.
/// The hunters arrive: the space cops' ship loads in deep space with its pod, the station hears Spacepol Command, a second ghost wakes
/// in the pod as a Spacepol officer, and the ship docks at the station's auxiliary dock, where the crew's client sees it. The officer
/// drags the escapee into the bluespace capture machine: five seconds later he is inside, captured, and his player a ghost.
/// </summary>
public class FugitiveGameplayTests
{
    private const int Second = 20;

    private readonly ITestOutputHelper _output;

    public FugitiveGameplayTests(ITestOutputHelper output) => _output = output;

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

    private static bool Sees(RealHeadlessWorld.Player p, long id) => p.Session.Replica.Entities.Any(e => e.Id == id);

    [MetaServerFact]
    public void On_MetaStation_a_ghost_becomes_a_fugitive_and_the_space_cops_dock_and_capture_him()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19960, TimeoutSteps = 90000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player crew = w.Join("Crew");
        RealHeadlessWorld.Player volunteer = w.Join("Volunteer");
        RealHeadlessWorld.Player officer = w.Join("Officer");
        mob_living volunteerBody = w.MobOf(volunteer);
        mob_living officerBody = w.MobOf(officer);
        var chat = new List<string>();
        volunteer.Client.ServerTextReceived += t => chat.Add(t.Html);
        var crewChat = new List<string>();
        crew.Client.ServerTextReceived += t => crewChat.Add(t.Html);
        w.Run(4 * Second);
        // Meta's boot reaches code of later milestones (strict: false); from here on every runtime is kept
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        Do(w, () => { volunteerBody.ghostize(Dm.FALSE); officerBody.ghostize(Dm.FALSE); });
        w.Run(Second);
        mob ghost = In(w, () => Dm.each<mob_dead_observer>(Dm.world).Single(g => g.client != null && g.ckey == "volunteer"));

        // the ruleset, as the Dynamic panel's execute runs it for a picked candidate, with the panel's configured backstories
        var ruleset = In(w, () => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_fugitives>());
        Do(w, () => { ruleset.fugitive_backstory = FUGITIVE_BACKSTORY_PRISONER; ruleset.hunter_backstory = HUNTER_PACK_COPS; });
        Assert.True(Dm.truthy(In(w, () => ruleset.can_be_selected())));
        async DmTask Execute(datum_mind mind)
        {
            Dm.append(ref ruleset.selected_minds, mind);
            await ruleset.prepare_for_role(mind);
            DmList args = await ruleset.create_execute_args() as DmList;
            await ruleset.assign_role(mind, Dm.each(args).ToArray());
        }
        Do(w, () => Waiting.Detach(Execute(ruleset.get_candidate_mind(ghost) as datum_mind)));
        w.Run(3 * Second);
        var fugitive = In(w, () => Dm.each<mob_living_carbon_human>(Dm.world).Single(h => h.ckey == "volunteer"));
        Assert.Equal(fugitive.dm_id, volunteer.Session.Replica.OwnEntity);
        var antag = In(w, () => fugitive.mind.has_antag_datum(typeof(datum_antagonist_fugitive))) as datum_antagonist_fugitive;
        Assert.NotNull(antag);
        Assert.StartsWith("NTP #CC-0", Dm.str(fugitive.real_name));
        Assert.IsType<datum_job_fugitive>(fugitive.mind.assigned_role);
        Assert.IsType<obj_item_storage_toolbox_mechanical>(In(w, () => fugitive.get_active_held_item()));
        Assert.Contains(chat, t => t.Contains("superjail", StringComparison.Ordinal));
        Assert.NotNull(volunteer.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == "AntagInfoGeneric"));

        // the hunters: the ghosts' poll (nobody signs up), the cops' ship in deep space, the announcement
        Do(w, () => Waiting.Detach(ruleset.spawn_hunters()));
        w.Run(33 * Second);
        var pod = In(w, () => Dm.each<obj_effect_mob_spawn_ghost_role_human_fugitive_spacepol>(Dm.world).First());
        Assert.Equal(In(w, () => SSmapping.empty_space.z_value), pod.z);
        Assert.Contains(crewChat, t => t.Contains("Spacepol Command", StringComparison.Ordinal));

        // a ghost wakes in the pod as a Spacepol officer
        mob officerGhost = In(w, () => Dm.each<mob_dead_observer>(Dm.world).Single(g => g.client != null && g.ckey == "officer"));
        Do(w, () => pod.create_from_ghost(officerGhost as mob_dead_observer));
        w.Run(3 * Second);
        var cop = In(w, () => Dm.each<mob_living_carbon_human>(Dm.world).Single(h => h.ckey == "officer"));
        var hunter = In(w, () => cop.mind.has_antag_datum(typeof(datum_antagonist_fugitive_hunter))) as datum_antagonist_fugitive_hunter;
        Assert.NotNull(hunter);
        Assert.Equal(HUNTER_PACK_COPS, hunter.backstory);
        Assert.IsType<obj_item_clothing_under_rank_security_officer_spacepol>(cop.w_uniform);

        // the ship docks at the station's auxiliary dock, where the crewman beside it sees its capture machine
        Do(w, () => Waiting.Detach(SSshuttle.moveShuttle("huntership", "whiteship_home", Dm.FALSE)));
        w.Run(3 * Second);
        var machine = In(w, () => Dm.each<obj_machinery_fugitive_capture>(Dm.world).Single());
        turf dock = In(w, () => get_turf(SSshuttle.getDock("whiteship_home") as atom));
        Assert.Equal(dock.z, machine.z);
        _output.WriteLine($"docked: the capture machine at ({machine.x},{machine.y},{machine.z}), the locator at "
            + In(w, () => { var l = Dm.each<obj_machinery_fugitive_locator>(Dm.world).Single(); return $"({l.x},{l.y},{l.z})"; }));
        mob_living crewman = w.MobOf(crew);
        Do(w, () => Waiting.NoSleep(crewman.forceMove(Dm.each<turf>(range(2, machine)).First(t => t is turf_open_floor && !Dm.truthy(t.density) && t != machine.loc))));
        w.Run(Second);
        Assert.True(Sees(crew, machine.dm_id), "the crewman sees the docked ship's capture machine");

        // the officer drags the escapee into the capture machine
        Do(w, () =>
        {
            Waiting.NoSleep(fugitive.forceMove(get_step(machine, Dm.EAST) is turf e && !Dm.truthy(e.density) ? e : get_step(machine, Dm.WEST)));
            Waiting.NoSleep(cop.forceMove(get_step(machine, Dm.NORTH) is turf n && !Dm.truthy(n.density) ? n : get_step(machine, Dm.SOUTH)));
            Waiting.Detach(machine.mouse_drop_receive(fugitive, cop));
        });
        w.Run(6 * Second);
        Assert.Same(machine, fugitive.loc);
        Assert.Equal(1f, antag.is_captured);
        Assert.Contains(chat, t => t.Contains("You have failed to avoid capture.", StringComparison.Ordinal));
        Assert.NotEqual(fugitive.dm_id, volunteer.Session.Replica.OwnEntity);
        Assert.Equal(FUGITIVE_RESULT_BADASS_HUNTER, In(w, () => hunter.hunter_team.get_result()));

        Assert.Empty(runtimes);
    }
}
