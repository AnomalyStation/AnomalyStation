using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The heretic's core through the real server on MetaStation. A crewman made a heretic gets the AntagInfoHeretic window, the Mansus
/// Grasp and the Living Heart, and the station gets his five influences. His client casts the grasp, takes a pen in the other hand
/// and clicks the floor beside him: twenty seconds later the transmutation rune lies there. Back in his active hand, the grasp's click on another
/// crewman knocks him down and spends a charge.
/// </summary>
public class HereticGameplayTests
{
    private const int Second = 20;

    private readonly ITestOutputHelper _output;

    public HereticGameplayTests(ITestOutputHelper output) => _output = output;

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

    private static ClickTarget TurfAt(turf t) => new(TargetKind.Turf, 0, (int)t.x, (int)t.y, (int)t.z, 16, 16);

    private static ClickTarget Thing(RealHeadlessWorld w, atom a) => new(TargetKind.Entity, In(w, () => a.dm_id), 0, 0, 0, 16, 16);

    /// A floor whose neighbours are all open, non-space floors (tg's rune needs its 3x3 on them), with an open neighbour to stand on.
    private static bool RuneFloor(turf t) =>
        t is turf_open_floor && Dm.each<turf>(RANGE_TURFS(1, t)).All(n => n is turf_open_floor && !Dm.truthy(n.density) && !Dm.each<atom>(n.contents).Any(a => Dm.truthy(a.density)));

    [MetaServerFact]
    public void On_MetaStation_a_heretic_draws_a_rune_with_a_pen_and_the_grasp_and_the_grasp_knocks_a_crewman_down()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19542, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player her = w.Join("Heretic");
        RealHeadlessWorld.Player crew = w.Join("Crew");
        var heretic = (mob_living_carbon_human)w.MobOf(her);
        var crewman = (mob_living_carbon_human)w.MobOf(crew);
        w.Run(4 * Second);
        // Meta's boot reaches code of later milestones (strict: false); from here on every runtime is kept
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        // a rune floor near the heretic: he stands beside it, the crewman two tiles off
        (turf spot, turf stand) = In(w, () =>
        {
            foreach (turf t in Dm.each<turf>(range(12, heretic)).OrderBy(t => t.dm_id))
            {
                if (!RuneFloor(t) || !Dm.truthy(is_station_level(t.z)))
                    continue;
                turf east = get_step(t, Dm.EAST) as turf;
                turf further = get_step(east, Dm.EAST) as turf;
                if (further is turf_open_floor && !Dm.truthy(further.density))
                    return (t, east);
            }
            return ((turf)null, (turf)null);
        });
        Assert.NotNull(spot);
        Do(w, () =>
        {
            Waiting.NoSleep(heretic.forceMove(stand));
            Waiting.NoSleep(crewman.forceMove(get_step(stand, Dm.EAST)));
        });
        w.Run(Second);

        // the heretic: the window, the grasp, the living heart, the influences
        Do(w, () => Waiting.NoSleep(heretic.mind.add_antag_datum(typeof(datum_antagonist_heretic))));
        w.Run(2 * Second);
        datum_antagonist_heretic role = In(w, () => GET_HERETIC(heretic));
        Assert.NotNull(role);
        Assert.NotNull(her.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == "AntagInfoHeretic"));
        var grasp = In(w, () => role.get_knowledge(typeof(datum_heretic_knowledge_spell_basic)) as datum_heretic_knowledge_spell_basic);
        Assert.Same(heretic, In(w, () => grasp.created_action_ref.owner));
        Assert.Equal(HERETIC_HAS_LIVING_HEART, In(w, () => role.has_living_heart()));
        int influences = In(w, () => (int)GLOB.reality_smash_track.smashes.len);
        _output.WriteLine($"influences on the station: {influences}");
        Assert.Equal(5, influences);

        // the grasp in the active hand, a pen in the other: a click on the floor draws the rune
        Do(w, () => Waiting.Detach(grasp.created_action_ref.Trigger(heretic)));
        w.Run(4);
        Assert.IsType<obj_item_melee_touch_attack_mansus_fist>(In(w, () => heretic.get_active_held_item()));
        Do(w, () =>
        {
            heretic.swap_hand();
            var pen = Dm.@new<obj_item_pen>(get_turf(heretic));
            Waiting.NoSleep(heretic.put_in_active_hand(pen));
        });
        w.Run(4);
        Assert.True(her.Session.Click(TurfAt(spot), ClickButton.Left, ClickModifiers.None));
        w.Run(Second);
        Assert.True(In(w, () => Dm.truthy(role.drawing_rune)), "the heretic is drawing");
        w.Run(21 * Second);
        var rune = In(w, () => Dm.locate<obj_effect_heretic_rune_big>(spot));
        Assert.NotNull(rune);
        Assert.Contains(her.Session.Replica.Entities, e => e.Id == rune.dm_id);
        Assert.Contains(crew.Session.Replica.Entities, e => e.Id == rune.dm_id);

        // the grasp, still in the other hand: a click on the crewman knocks him down
        Do(w, () => heretic.swap_hand());
        w.Run(4);
        Assert.IsType<obj_item_melee_touch_attack_mansus_fist>(In(w, () => heretic.get_active_held_item()));
        float before = In(w, () => grasp.charges);
        Assert.True(her.Session.Click(Thing(w, crewman), ClickButton.Left, ClickModifiers.None));
        w.Run(Second);
        Assert.NotNull(In(w, () => crewman.has_status_effect(typeof(datum_status_effect_incapacitating_knockdown))));
        Assert.True(In(w, () => crewman.staminaloss) >= 60f);
        Assert.Equal(before - 1, In(w, () => grasp.charges));

        Assert.Empty(runtimes);
    }
}
