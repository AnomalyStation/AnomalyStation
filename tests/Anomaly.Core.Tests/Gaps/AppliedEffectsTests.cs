using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Gaps;

/// <summary>
/// Status effects, elements and components that other code applies: each does its own thing, not only what its parent type does
/// (decloning, slime, the wands' effects, the bounty, the rust cloud, brittle cutlery, the delivery lock, the window smashing,
/// the mech drill's butchering, the Vim's sounds, the weak spore, the null rod against spirits).
/// </summary>
public class AppliedEffectsTests
{
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Bob) Room(ulong seed)
    {
        var r = new AudioRoom(13, 9, seed: seed);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        r.Step(Second);
        return (r, feed, bob);
    }

    private static T Make<T>(AudioRoom r, int x, int y) where T : atom
    {
        T thing = r.In(() => Dm.@new<T>(locate(x, y, 1)));
        r.Step(2);
        return thing;
    }

    private static T Apply<T>(AudioRoom r, mob_living who, params object[] args) where T : datum_status_effect
    {
        r.In(() => Waiting.Detach(who.apply_status_effect(typeof(T), args)));
        r.Step(1);
        return r.In(() => who.has_status_effect(typeof(T)) as T);
    }

    private static float Brute(AudioRoom r, mob_living who) => r.In(() => Dm.num(who.get_brute_loss()));

    [Fact]
    public void Decloning_wears_the_body_down_and_mutadone_heals_it()
    {
        var (r, feed, bob) = Room(41001);
        var effect = Apply<datum_status_effect_decloning>(r, bob);
        Assert.NotNull(effect);
        Assert.True(feed.Any("begun deforming"));
        r.Step(120 * Second);
        float left = effect.strikes_left;
        Assert.True(left < 100, "no strike was lost in two minutes");
        r.In(() => effect.strikes_left = 30);
        Assert.Contains("severely deformed", r.In(() => Dm.str(effect.get_examine_text(bob))));

        r.In(() => Waiting.NoSleep(((datum_reagents)bob.reagents).add_reagent(typeof(datum_reagent_medicine_mutadone), 20)));
        r.Step(12 * Second);
        Assert.True(effect.strikes_left > 30, "mutadone restored no strike");

        r.In(() => bob.remove_status_effect(typeof(datum_status_effect_decloning)));
        Assert.Null(Apply<datum_status_effect_decloning>(r, bob)); // mutadone in the blood keeps it off
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Slime_eats_at_its_victim_until_it_is_washed_off()
    {
        var (r, feed, bob) = Room(41002);
        var effect = Apply<datum_status_effect_slimed>(r, bob, "#aabbcc", FALSE);
        Assert.NotNull(effect);
        Assert.Contains("covered in bubbling slime", r.In(() => Dm.str(effect.get_examine_text(bob))));
        r.Step(7 * Second);
        Assert.True(Brute(r, bob) > 0, "the slime did no damage");
        // clicking the alert scrubs a stack every second and a half
        r.In(() => Waiting.Detach(((atom_movable_screen_alert_status_effect_slimed)effect.linked_alert).remove_slime()));
        r.Step(20 * Second);
        Assert.Null(r.In(() => bob.has_status_effect(typeof(datum_status_effect_slimed))));
        Assert.True(feed.Any("wash off the layer of slime completely"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_pax_wand_and_the_speed_orb_say_what_they_do()
    {
        var (r, feed, bob) = Room(41003);
        var calm = Apply<datum_status_effect_pacify_visible>(r, bob, 2 * SECONDS);
        Assert.NotNull(calm.linked_alert);
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_PACIFISM)));
        Assert.True(feed.Any("will to fight melt away"));
        r.Step(4 * Second);
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_PACIFISM)));
        Assert.True(feed.Any("violence is an option"));

        float before = r.In(() => Dm.num(bob.cached_multiplicative_slowdown));
        Assert.NotNull(Apply<datum_status_effect_lightningorb>(r, bob));
        Assert.True(r.In(() => Dm.num(bob.cached_multiplicative_slowdown)) < before);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_bald_flare_draws_rays_and_ends()
    {
        var (r, _, bob) = Room(41004);
        Assert.NotNull(Apply<datum_status_effect_bald_flare>(r, bob));
        Assert.NotNull(r.In(() => bob.get_filter("bald_ray")));
        r.Step(3 * Second);
        Assert.Null(r.In(() => bob.get_filter("bald_ray")));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_bounty_heals_its_caster_when_the_marked_one_dies()
    {
        var (r, feed, bob) = Room(41005);
        mob_living_carbon_human alice = r.Join(6, 4, "Alice");
        r.In(() => Waiting.NoSleep(bob.adjust_brute_loss(40)));
        float hurt = Brute(r, bob);
        Assert.NotNull(Apply<datum_status_effect_bounty>(r, alice, bob));
        r.In(() => Waiting.Detach(alice.death()));
        r.Step(4 * Second);
        Assert.True(Brute(r, bob) < hurt, "the caster was not healed");
        Assert.True(feed.Any("surge of mana"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_rust_cloud_blinds_for_a_while()
    {
        var (r, _, bob) = Room(41006);
        Assert.NotNull(Apply<datum_status_effect_cloudstruck>(r, bob, 2 * SECONDS));
        Assert.True(r.In(() => Dm.truthy(bob.is_blind())));
        r.Step(4 * Second);
        Assert.False(r.In(() => Dm.truthy(bob.is_blind())));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_prank_and_tentacle_wands_kill_their_suicidal_users()
    {
        var (r, _, bob) = Room(41007);
        mob_living_carbon_human slipper = r.Dummy(6, 4);
        Apply<datum_status_effect_slippery_death>(r, slipper);
        r.Step(6 * Second);
        Assert.True(r.In(() => QDELETED(slipper)), "the slipping body never burst");

        mob_living_carbon_human grabbed = r.Dummy(8, 6);
        r.In(() => Dm.@new<obj_effect_wizard_tentacle_suicide>(grabbed.loc, grabbed));
        r.Step(8 * Second);
        Assert.True(r.In(() => QDELETED(grabbed)), "the tentacle let its victim go");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_strand_chokes_until_it_is_pulled_off()
    {
        var (r, feed, bob) = Room(41008);
        var strand = Apply<datum_status_effect_strandling>(r, bob);
        Assert.NotNull(strand);
        r.In(() => Waiting.Detach(strand.try_remove_effect(bob)));
        r.Step(5 * Second);
        Assert.Null(r.In(() => bob.has_status_effect(typeof(datum_status_effect_strandling))));
        Assert.True(feed.Any("strand from around"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_brittle_tool_snaps_when_it_is_used()
    {
        var (r, feed, bob) = Room(41009);
        var fork = Make<obj_item_kitchen_fork>(r, 4, 4);
        r.In(() => Waiting.NoSleep(fork.AddElement(typeof(datum_element_easily_fragmented), 100)));
        r.In(() => fork._SendSignal(COMSIG_ITEM_AFTERATTACK, Dm.list(fork, bob, bob, Dm.list())));
        r.Step(2);
        Assert.True(r.In(() => QDELETED(fork)));
        Assert.True(feed.Any("into tiny pieces"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_departments_crate_opens_only_where_it_was_ordered_to()
    {
        var (r, feed, bob) = Room(41010);
        Type here = r.In(() => ((area)get_area(bob)).type);
        var locked = Make<obj_structure_closet_crate>(r, 5, 4);
        r.In(() => Waiting.NoSleep(locked.AddElement(typeof(datum_element_deliver_first), typeof(area_station_science), 1000)));
        r.In(() => Waiting.Detach(locked.open(bob)));
        r.Step(4);
        Assert.False(r.In(() => Dm.truthy(locked.opened)), "the delivery lock did not hold");
        Assert.True(feed.Any("access denied until delivery"));
        Assert.True(r.In(() => HAS_TRAIT(locked, TRAIT_BANNED_FROM_CARGO_SHUTTLE)));

        var delivered = Make<obj_structure_closet_crate>(r, 5, 5);
        r.In(() => Waiting.NoSleep(delivered.AddElement(typeof(datum_element_deliver_first), here, 1000)));
        float money = r.In(() => Dm.num(SSeconomy.get_dep_account(ACCOUNT_CAR).account_balance));
        r.In(() => Waiting.Detach(delivered.open(bob)));
        r.Step(4);
        Assert.True(r.In(() => Dm.truthy(delivered.opened)));
        Assert.True(r.In(() => Dm.num(SSeconomy.get_dep_account(ACCOUNT_CAR).account_balance)) > money, "cargo was not paid");
        Assert.False(r.In(() => HAS_TRAIT(delivered, TRAIT_BANNED_FROM_CARGO_SHUTTLE)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_passenger_thrown_from_the_tram_breaks_the_window_in_the_way()
    {
        var (r, _, bob) = Room(41011);
        var pane = Make<obj_structure_window_fulltile>(r, 6, 4);
        r.In(() => Waiting.NoSleep(bob.AddElement(typeof(datum_element_window_smashing), Dm.named("duration", 2 * SECONDS))));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_PASSWINDOW)));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(6, 4, 1))));
        r.Step(4);
        Assert.True(r.In(() => QDELETED(pane)), "the window stands");
        r.Step(3 * Second);
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_PASSWINDOW)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_mechs_drill_butchers_only_while_it_is_mounted()
    {
        var (r, _, _) = Room(41012);
        var drill = Make<obj_item_mecha_parts_mecha_equipment_drill>(r, 5, 4);
        var butchering = r.In(() => drill.GetComponent(typeof(datum_component_butchering_mecha)) as datum_component_butchering_mecha);
        Assert.False(Dm.truthy(butchering.butchering_enabled));
        r.In(() => drill._SendSignal(COMSIG_MECHA_EQUIPMENT_ATTACHED, Dm.list(drill)));
        Assert.True(Dm.truthy(butchering.butchering_enabled));
        var mouse = Make<mob_living_basic_mouse>(r, 6, 4);
        r.In(() => Waiting.Detach(mouse.death()));
        r.Step(2);
        r.In(() => drill._SendSignal(COMSIG_MECHA_DRILL_MOB, Dm.list(drill, null, mouse)));
        r.Step(Second);
        Assert.True(r.In(() => QDELETED(mouse)));
        r.In(() => drill._SendSignal(COMSIG_MECHA_EQUIPMENT_DETACHED, Dm.list(drill)));
        Assert.False(Dm.truthy(butchering.butchering_enabled));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_weak_spore_ignores_its_strain_and_raises_no_corpse()
    {
        var (r, _, _) = Room(41013);
        var spore = Make<mob_living_basic_blob_minion_spore_minion_weak>(r, 6, 4);
        mob_living_carbon_human corpse = r.Dummy(7, 4);
        r.In(() => Waiting.Detach(corpse.death()));
        r.In(() => { spore.on_strain_updated(null, null); Waiting.Detach(spore.zombify(corpse)); });
        r.Step(4);
        Assert.False(r.In(() => QDELETED(spore)));
        Assert.False(r.In(() => QDELETED(corpse)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_null_rod_hurts_a_spirit_more()
    {
        var (r, _, bob) = Room(41014);
        var rod = Make<obj_item_nullrod>(r, 4, 4);
        float Hit(bool spirit)
        {
            var target = Make<mob_living_basic_carp>(r, 5, 4);
            r.In(() => { target.maxHealth = target.health = 500; if (spirit) target.mob_biotypes = Dm.num(Dm.bitor(target.mob_biotypes, MOB_SPIRIT)); });
            float health = r.In(() => target.health);
            r.In(() => Waiting.Detach(rod.melee_attack_chain(bob, target, Dm.list())));
            r.Step(2 * Second);
            float dealt = health - r.In(() => target.health);
            r.In(() => qdel(target));
            return dealt;
        }
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(rod)))));
        float plain = Hit(false);
        Assert.Equal(plain + 25, Hit(true), 1f);
        r.AssertNoRuntimes();
    }
}
