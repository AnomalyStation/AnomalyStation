using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Character;

/// <summary>
/// The voidwalker and the sunwalker (antagonists/voidwalker/ and their components): the mob with its abilities, its space
/// camouflage, its pass through windows that leaves the glass wobbly, its draining slash, the kidnap of a fallen crewman, the wall it
/// turns into void windows, Unsettle; the voided traumas and the cosmic skull; the sunwalker; the "Voidwalker" midround ruleset.
/// </summary>
public class VoidwalkerTests
{
    private const int Second = 20; // ticks: tg's tick_lag is half a decisecond

    private static (AudioRoom R, mob_living_basic_voidwalker Walker) Room(ulong seed, int x = 5, int y = 5)
    {
        var r = new AudioRoom(15, 11, seed: seed);
        Listen(r);
        r.Join(1, 9, "Witness"); // the visible messages reach players only
        var walker = Place<mob_living_basic_voidwalker>(r, x, y);
        return (r, walker);
    }

    private static void Space(AudioRoom r, int x, int y) => r.In(() => Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_space))));

    [Fact]
    public void A_voidwalker_is_live_with_tg_numbers_its_abilities_and_its_components()
    {
        var (r, walker) = Room(19930);
        Assert.False(r.In(() => InertSeam.IsInert(walker)));
        Assert.Equal(150f, Dm.num(walker.maxHealth));
        Assert.Equal("oxygen", Dm.str(walker.melee_damage_type));
        Assert.Equal(15f, Dm.num(walker.melee_damage_upper));
        Assert.IsType<datum_action_cooldown_spell_pointed_unsettle>(walker.unsettle);
        Assert.IsType<datum_action_cooldown_spell_list_target_telepathy_voidwalker>(walker.telepathy);
        Assert.IsType<datum_action_cooldown_mob_cooldown_charge_voidwalker>(walker.charge);
        var actions = r.In(() => Dm.each<datum_action>(walker.actions).ToList());
        Assert.Contains(walker.unsettle, actions);
        Assert.Contains((datum_action)walker.charge, actions);
        Assert.True(r.In(() => HAS_TRAIT(walker, TRAIT_PASSWINDOW) && HAS_TRAIT(walker, TRAIT_FREE_HYPERSPACE_MOVEMENT)));
        foreach (Type component in new[] { typeof(datum_component_space_camo), typeof(datum_component_space_dive), typeof(datum_component_glass_passer),
            typeof(datum_component_planet_allergy), typeof(datum_component_regenerator), typeof(datum_component_debris_bleeder) })
            Assert.NotNull(r.In(() => walker.GetComponent(component)));
        // its name is one of strings/names/voidwalker.txt
        Assert.Contains(Dm.str(walker.real_name), r.In(() => Dm.each(GLOB.voidwalker_names).Select(Dm.str).ToList()));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void In_space_the_voidwalker_fades_out_and_off_space_it_shows_again()
    {
        var (r, walker) = Room(19931);
        Space(r, 6, 5);
        var camo = r.In(() => walker.GetComponent(typeof(datum_component_space_camo))) as datum_component_space_camo;
        r.In(() => Waiting.NoSleep(walker.Move(locate(6, 5, 1), EAST)));
        r.Step(Second);
        Assert.True(Dm.truthy(camo.is_camouflaged));
        Assert.Equal(0f, Dm.num(walker.alpha));
        r.In(() => Waiting.NoSleep(walker.Move(locate(7, 5, 1), EAST)));
        r.Step(Second);
        Assert.False(Dm.truthy(camo.is_camouflaged));
        Assert.Equal(255f, Dm.num(walker.alpha));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_voidwalker_passes_through_a_window_which_stays_wobbly_and_open_for_five_seconds()
    {
        var (r, walker) = Room(19932);
        var window = Place<obj_structure_window_fulltile>(r, 6, 5);
        r.In(() => Waiting.NoSleep(walker.Move(locate(6, 5, 1), EAST)));
        r.Step(1);
        Assert.Same(r.In(() => locate(6, 5, 1)), walker.loc);
        r.In(() => Waiting.NoSleep(walker.Move(locate(7, 5, 1), EAST)));
        r.Step(1);
        Assert.Same(r.In(() => locate(7, 5, 1)), walker.loc);
        Assert.False(Dm.truthy(window.density));
        Assert.NotNull(r.In(() => window.get_filter("wibbly-1")));
        r.Step(6 * Second);
        Assert.True(Dm.truthy(window.density));
        // a crewman bumps the window and stays out
        var bob = r.Dummy(5, 5);
        r.In(() => Waiting.NoSleep(bob.Move(locate(6, 5, 1), EAST)));
        Assert.Same(r.In(() => locate(5, 5, 1)), bob.loc);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_draining_slash_takes_breath_and_a_fallen_crewman_in_space_is_kidnapped_and_voided()
    {
        var (r, walker) = Room(19933);
        Space(r, 6, 5);
        var bob = r.Dummy(6, 5);
        r.Step(1);
        r.In(() => Waiting.NoSleep(walker.melee_attack(bob, Dm.list(Dm.kv(LEFT_CLICK, "1")), ignore_cooldown: TRUE)));
        Assert.True(Dm.num(r.In(() => bob.get_oxy_loss())) >= 12);
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_void_chomped))));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_NODEATH)));

        // knocked out, the next slash starts the six-second kidnap
        r.In(() => Waiting.NoSleep(bob.Unconscious(60 * Second)));
        r.Step(1);
        r.In(() => Waiting.Detach(walker.melee_attack(bob, Dm.list(Dm.kv(LEFT_CLICK, "1")), ignore_cooldown: TRUE)));
        r.Step(1);
        Assert.True(Dm.truthy(walker.kidnapping));
        Assert.NotNull(r.In(() => bob.get_filter("wave_filter_kidnap")));
        r.Step(7 * Second);
        Assert.True(Dm.truthy(r.In(() => bob.has_trauma_type(typeof(datum_brain_trauma_voided)))));
        // the voided crewman: pacifist, banned from space, space-textured, shedding glass
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_PACIFISM)));
        Assert.NotNull(r.In(() => bob.GetComponent(typeof(datum_component_banned_from_space))));
        Assert.NotNull(r.In(() => bob.GetComponent(typeof(datum_component_debris_bleeder))));
        Assert.Equal("Nude", Dm.str(bob.underwear));
        // a harness room has no maps folder, so loading the void CRASHes (lazy_template.dm:52) and the runtime unwinds the kidnap
        // (DV1): its cleanup after it is left undone here. The server's gameplay test loads the void (VoidwalkerGameplayTests).
        Assert.Contains(r.Room.RuntimeText, t => t.Contains("voidwalker_void", StringComparison.Ordinal) && t.Contains("invalid load_path", StringComparison.Ordinal));
    }

    [Fact]
    public void A_voided_crewman_stepping_into_space_is_sent_back()
    {
        var (r, _) = Room(19934);
        Space(r, 4, 3);
        var bob = r.Dummy(2, 3);
        r.In(() => Waiting.NoSleep(bob.gain_trauma(typeof(datum_brain_trauma_voided))));
        r.In(() => Waiting.NoSleep(bob.Move(locate(3, 3, 1), EAST)));
        r.In(() => Waiting.NoSleep(bob.Move(locate(4, 3, 1), EAST)));
        r.Step(1);
        Assert.NotSame(r.In(() => locate(4, 3, 1)), r.In(() => get_turf(bob)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_right_click_turns_a_wall_into_void_windows_once_a_minute()
    {
        var (r, walker) = Room(19935);
        r.In(() => Waiting.NoSleep(locate(6, 5, 1).ChangeTurf(typeof(turf_closed_wall))));
        r.In(() => Waiting.NoSleep(locate(6, 6, 1).ChangeTurf(typeof(turf_closed_wall))));
        r.Step(1);
        r.In(() => Waiting.Detach(walker.melee_attack(locate(6, 5, 1), Dm.list(Dm.kv(RIGHT_CLICK, "1")), ignore_cooldown: TRUE)));
        r.Step(9 * Second);
        var window = r.In(() => Dm.locate_type(typeof(obj_structure_window_fulltile_voidwalker), locate(6, 5, 1)) as obj_structure_window_fulltile_voidwalker);
        Assert.NotNull(window);
        Assert.NotNull(r.In(() => Dm.locate_type(typeof(obj_structure_grille), locate(6, 5, 1))));
        Assert.NotNull(r.In(() => Dm.locate_type(typeof(obj_structure_window_fulltile_voidwalker), locate(6, 6, 1)))); // the wall beside it too
        Assert.NotNull(window.spooky_particles);
        Assert.Equal(1f, Dm.num(walker.conversions_remaining));
        Assert.True(walker.wall_conversion > Dm.num(r.In(() => world.time)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Unsettle_stuns_a_crewman_who_keeps_the_voidwalker_in_view()
    {
        var (r, walker) = Room(19936);
        var bob = r.Dummy(8, 5);
        r.Step(1);
        float staminaBefore = Dm.num(r.In(() => bob.get_stamina_loss()));
        r.In(() => Waiting.Detach(walker.unsettle.Trigger(null, null, bob)));
        r.Step(7 * Second);
        Assert.True(Dm.num(r.In(() => bob.get_stamina_loss())) >= staminaBefore + 60);
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_speech_slurring_generic))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_cosmic_skull_gives_the_stable_voided_trauma_and_a_dead_voidwalker_leaves_it()
    {
        var (r, walker) = Room(19937);
        r.In(() => Waiting.NoSleep(walker.death()));
        r.Step(1);
        var skull = r.In(() => Dm.locate_type(typeof(obj_item_clothing_head_helmet_skull_cosmic), locate(5, 5, 1)) as obj_item_clothing_head_helmet_skull_cosmic);
        Assert.NotNull(skull);
        Assert.NotEmpty(r.In(() => Dm.each<obj_item_shard>(Dm.world).Where(sh => sh.loc is turf st && Math.Abs(st.x - 5) <= 2 && Math.Abs(st.y - 5) <= 2).ToList()));

        var bob = r.Dummy(5, 5);
        r.In(() => Waiting.NoSleep(bob.put_in_hands(skull)));
        r.In(() => Waiting.Detach(skull.attack_self(bob)));
        r.Step(11 * Second);
        Assert.True(Dm.truthy(r.In(() => bob.has_trauma_type(typeof(datum_brain_trauma_voided_stable)))));
        Assert.NotNull(r.In(() => bob.GetComponent(typeof(datum_component_glass_passer))));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_RESISTLOWPRESSURE)));
        Assert.Equal("cosmic_skull_drained", skull.icon_state);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_sunwalker_burns_with_its_rays_and_is_hurt_by_water()
    {
        var r = new AudioRoom(15, 11, seed: 19938);
        Listen(r);
        var sun = Place<mob_living_basic_voidwalker_sunwalker>(r, 5, 5);
        Assert.False(r.In(() => InertSeam.IsInert(sun)));
        Assert.Equal("burn", Dm.str(sun.melee_damage_type));
        Assert.Equal(200f, Dm.num(sun.maxHealth));
        Assert.IsType<datum_action_cooldown_mob_cooldown_charge_sunwalker>(sun.charge);
        Assert.Null(sun.unsettle);
        Assert.Null(r.In(() => sun.GetComponent(typeof(datum_component_space_camo))));
        Assert.NotNull(r.In(() => sun.GetComponent(typeof(datum_component_igniter))));
        Assert.NotNull(r.In(() => sun.get_filter("sunwalker_rays")));
        float before = Dm.num(sun.health);
        r.In(() => Waiting.NoSleep(sun.reagent_expose(Dm.@new<datum_reagent_water>(), TOUCH, 10)));
        Assert.Equal(before - 10, Dm.num(sun.health));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_antagonists_get_their_windows_and_objectives_and_the_ruleset_has_tg_numbers()
    {
        var (r, walker) = Room(19939);
        datum_mind mind = r.In(() => Dm.@new<datum_mind>("Walker"));
        r.In(() => Waiting.NoSleep(mind.transfer_to(walker)));
        r.In(() => Waiting.Detach(mind.add_antag_datum(typeof(datum_antagonist_voidwalker))));
        r.Step(Second);
        var antag = Assert.IsType<datum_antagonist_voidwalker>(r.In(() => mind.has_antag_datum(typeof(datum_antagonist_voidwalker))));
        Assert.Equal("AntagInfoVoidwalker", Dm.str(antag.ui_name));
        Assert.IsType<datum_objective_voidwalker_objective>(r.In(() => Dm.each(antag.objectives).Single()));
        Assert.Equal(TRUE, r.In(() => (Dm.each(antag.objectives).Single() as datum_objective).check_completion()));
        Assert.Equal("AntagInfoSunwalker", Dm.str(r.In(() => Dm.@new<datum_antagonist_sunwalker>()).ui_name));

        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_voidwalker>());
        Assert.Equal(5f, Dm.num(ruleset.weight));
        Assert.Equal(40f, Dm.num(ruleset.min_pop));
        r.AssertNoRuntimes();
    }
}
