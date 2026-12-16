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
/// crewman knocks him down and spends a charge. A sacrifice target beaten into critical condition and offered on a rune is dragged
/// into the shadow realm, the lazy template the heretic's arrival loaded, where his own client sees him wake. A heretic's click on a
/// mawed crucible opens tg's radial of its brews; the brew he picks lands at its foot, and his use key drinks it. His click on the floor
/// with the carving knife opens the radial of its carvings, and the grasping carving he cuts fells the crewman who steps on it.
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
    [MetaServerFact]
    public void On_MetaStation_a_heretic_brews_dusk_and_dawn_at_the_crucible_and_drinks_it()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19582, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player her = w.Join("Heretic");
        var heretic = (mob_living_carbon_human)w.MobOf(her);
        w.Run(4 * Second);
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        Do(w, () => Waiting.NoSleep(heretic.mind.add_antag_datum(typeof(datum_antagonist_heretic))));
        w.Run(2 * Second);
        // the crucible beside him, full, as the ritual leaves it
        var crucible = In(w, () =>
        {
            turf east = get_step(heretic, Dm.EAST) as turf;
            turf spot = east != null && !Dm.truthy(east.density) ? east : get_turf(heretic) as turf;
            return Dm.@new<obj_structure_destructible_eldritch_crucible>(spot);
        });
        w.Run(4);
        Assert.Contains(her.Session.Replica.Entities, e => e.Id == crucible.dm_id);

        // his click with an empty hand opens tg's radial of the three brews; he picks dusk and dawn
        Assert.True(her.Session.Click(Thing(w, crucible), ClickButton.Left, ClickModifiers.None));
        w.Run(Second / 2);
        RadialMenuMessage menu = her.Session.Replica.TopRadial;
        Assert.True(menu != null, "no radial");
        _output.WriteLine("radial: " + string.Join(", ", menu.Elements.Select(e => e.Name)));
        Assert.Equal(3, menu.Elements.Count(e => !string.IsNullOrEmpty(e.Name)));
        int slice = menu.Elements.FindIndex(e => (e.Name ?? "").Contains("dusk and dawn", StringComparison.OrdinalIgnoreCase));
        Assert.True(slice >= 0, "no dusk and dawn slice");
        Assert.True(her.Session.RadialPick(menu.MenuId, slice + 1));
        w.Run(Second);
        var potion = In(w, () => Dm.each<obj_item_eldritch_potion_duskndawn>(range(1, crucible)).FirstOrDefault());
        Assert.NotNull(potion);
        Assert.Equal("crucible_empty", In(w, () => Dm.str(crucible.icon_state)));

        // in his hand, the use key drinks it: x-ray sight for ninety seconds
        Do(w, () => Waiting.NoSleep(heretic.put_in_active_hand(potion)));
        w.Run(4);
        her.Session.Keybinding(KeybindingCode.ActivateInhand);
        w.Run(Second);
        Assert.True(In(w, () => QDELETED(potion)));
        Assert.True(In(w, () => HAS_TRAIT(heretic, TRAIT_XRAY_VISION)));

        Assert.Empty(runtimes);
    }

    [MetaServerFact]
    public void On_MetaStation_a_heretic_carves_a_grasping_rune_that_fells_a_crewman()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19597, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player her = w.Join("Heretic");
        RealHeadlessWorld.Player crew = w.Join("Crew");
        var heretic = (mob_living_carbon_human)w.MobOf(her);
        var crewman = (mob_living_carbon_human)w.MobOf(crew);
        w.Run(4 * Second);
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        Do(w, () => Waiting.NoSleep(heretic.mind.add_antag_datum(typeof(datum_antagonist_heretic))));
        w.Run(2 * Second);
        // the carving knife in his hand, an open floor beside him
        turf spot = In(w, () => Dm.each<turf>(RANGE_TURFS(1, heretic)).FirstOrDefault(t => t is turf_open_floor && !Dm.truthy(t.density)
            && t != get_turf(heretic) && !Dm.each<atom>(t.contents).Any(a => Dm.truthy(a.density))));
        Assert.NotNull(spot);
        var carver = In(w, () => Dm.@new<obj_item_melee_rune_carver>(heretic.loc));
        Do(w, () => Waiting.NoSleep(heretic.put_in_active_hand(carver)));
        w.Run(4);

        // his click on the floor opens tg's radial of the three carvings; he picks the grasping one and holds still for five seconds
        Assert.True(her.Session.Click(TurfAt(spot), ClickButton.Left, ClickModifiers.None));
        w.Run(Second / 2);
        RadialMenuMessage menu = her.Session.Replica.TopRadial;
        Assert.True(menu != null, "no radial");
        _output.WriteLine("radial: " + string.Join(", ", menu.Elements.Select(e => e.Name)));
        int slice = menu.Elements.FindIndex(e => (e.Name ?? "").Contains("grasping carving", StringComparison.OrdinalIgnoreCase));
        Assert.True(slice >= 0, "no grasping carving slice");
        Assert.True(her.Session.RadialPick(menu.MenuId, slice + 1));
        w.Run(7 * Second);
        var rune = In(w, () => Dm.locate<obj_structure_trap_eldritch_tentacle>(spot));
        Assert.NotNull(rune);
        Assert.Contains(her.Session.Replica.Entities, e => e.Id == rune.dm_id);

        // a crewman who steps on it is paralyzed and his legs torn (past the rune's 45 s cooldown, which counts from world.time 0)
        while (In(w, () => Dm.num(Dm.world.time)) < 46 * SECONDS)
            w.Run(Second);
        float brute = In(w, () => Dm.num(crewman.get_brute_loss()));
        Do(w, () => Waiting.NoSleep(crewman.forceMove(spot)));
        w.Run(4);
        Assert.True(In(w, () => Dm.truthy(crewman.IsParalyzed())));
        Assert.True(In(w, () => Dm.num(crewman.get_brute_loss())) >= brute + 39);

        Assert.Empty(runtimes);
    }

    [MetaServerFact]
    public void On_MetaStation_a_sacrifice_on_the_rune_sends_the_target_to_the_shadow_realm()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19557, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player her = w.Join("Heretic");
        RealHeadlessWorld.Player crew = w.Join("Crew");
        var heretic = (mob_living_carbon_human)w.MobOf(her);
        var crewman = (mob_living_carbon_human)w.MobOf(crew);
        w.Run(4 * Second);
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        // the heretic's arrival loads the shadow realm and its landmarks
        Do(w, () => Waiting.NoSleep(heretic.mind.add_antag_datum(typeof(datum_antagonist_heretic))));
        w.Run(10 * Second);
        datum_antagonist_heretic role = In(w, () => GET_HERETIC(heretic));
        Assert.NotNull(role);
        Assert.NotNull(In(w, () => GLOB.heretic_sacrifice_landmarks[PATH_START]));

        // the crewman, a target, lies in critical condition on a rune beside the heretic
        Do(w, () =>
        {
            turf stand = get_turf(heretic);
            turf spot = Dm.each<turf>(range(1, stand)).OrderBy(t => t.dm_id).First(t => t != stand && t is turf_open_floor && !Dm.truthy(t.density));
            Waiting.NoSleep(crewman.forceMove(spot));
            role.add_sacrifice_target(crewman);
            Waiting.NoSleep(crewman.apply_damage(120, BRUTE));
        });
        w.Run(4);
        var rune = In(w, () => Dm.@new<obj_effect_heretic_rune_big>(get_turf(crewman)));
        var knowledge = In(w, () => role.get_knowledge(typeof(datum_heretic_knowledge_hunt_and_sacrifice)) as datum_heretic_knowledge_hunt_and_sacrifice);
        Assert.Equal(1f, In(w, () => Dm.num(Waiting.NoSleep(rune.do_ritual(heretic, knowledge)))));
        Assert.Equal(1f, In(w, () => role.total_sacrifices));

        // six seconds into his slumber he is in the realm, where his own client follows him
        w.Run(7 * Second);
        Assert.IsAssignableFrom<area_centcom_heretic_sacrifice>(In(w, () => get_area(crewman)));
        Assert.True(In(w, () => Dm.truthy(crewman.has_status_effect(typeof(datum_status_effect_unholy_determination)))));
        int realmZ = In(w, () => (int)((turf)get_turf(crewman)).z);
        _output.WriteLine($"the shadow realm is on level {realmZ}");
        Assert.Contains(crew.Session.Replica.Entities, e => e.Id == In(w, () => crewman.dm_id));

        Assert.Empty(runtimes);
    }

    [MetaServerFact]
    public void On_MetaStation_a_heretic_curses_a_crewman_through_the_codex_morbus_on_a_rune()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19587, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player her = w.Join("Heretic");
        RealHeadlessWorld.Player crew = w.Join("Crew");
        var heretic = (mob_living_carbon_human)w.MobOf(her);
        var crewman = (mob_living_carbon_human)w.MobOf(crew);
        w.Run(4 * Second);
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        Do(w, () => Waiting.NoSleep(heretic.mind.add_antag_datum(typeof(datum_antagonist_heretic))));
        w.Run(2 * Second);
        // a big rune beside him, the Codex Morbus in his hand and a pen the crewman touched in the other
        var rune = In(w, () =>
        {
            turf stand = get_turf(heretic);
            turf spot = Dm.each<turf>(range(1, stand)).OrderBy(t => t.dm_id).First(t => t != stand && t is turf_open_floor && !Dm.truthy(t.density));
            var pen = Dm.@new<obj_item_pen>(stand);
            pen.add_fingerprint(crewman);
            Waiting.NoSleep(heretic.put_in_inactive_hand(pen));
            Waiting.NoSleep(heretic.put_in_active_hand(Dm.@new<obj_item_codex_cicatrix_morbus>(stand)));
            return Dm.@new<obj_effect_heretic_rune_big>(spot);
        });
        w.Run(4);

        // his right click on the rune asks for the curse, then for the victim among the crew whose prints he holds
        Assert.True(her.Session.Click(Thing(w, rune), ClickButton.Right, ClickModifiers.None));
        w.Run(Second / 2);
        Submit(w, her, "Curse of Paralysis");
        string victim = In(w, () => Dm.str(crewman.real_name));
        Submit(w, her, victim);
        Assert.True(In(w, () => HAS_TRAIT(crewman, TRAIT_PARALYSIS_L_LEG) && HAS_TRAIT(crewman, TRAIT_PARALYSIS_R_LEG)));
        Assert.NotNull(In(w, () => crewman.get_filter("Curse of Paralysis")));

        Assert.Empty(runtimes);
    }

    private static void Submit(RealHeadlessWorld w, RealHeadlessWorld.Player p, string entry)
    {
        UiWindowState window = p.Session.Replica.UiWindows.Values.FirstOrDefault(v => v.Interface == "ListInputWindow");
        Assert.True(window != null, "no ListInputWindow (" + string.Join(", ", p.Session.Replica.UiWindows.Values.Select(v => v.Interface)) + ")");
        Assert.Contains(window.Merged.Get("items").Items, i => i.Text == entry);
        Assert.True(p.Session.UiAct(window.Window, "submit", UiValue.ObjectOf(new[] { ("entry", UiValue.Of(entry)) })));
        w.Run(Second);
    }
}
