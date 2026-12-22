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
/// The heretic, cult, mining and spell leftovers: the mirror walk jaunt, the mad touch, the curio's shield, the cursed blade, the
/// runed metal, the style meter, the maid in the mirror, the wolf pelt cloak and the supermatter spider.
/// </summary>
public class LeftoverMagicTests
{
    private static (AudioRoom R, mob_living_carbon_human Bob) Room(ulong seed)
    {
        var r = new AudioRoom(11, 9, seed: seed);
        r.In(() =>
        {
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1, "station", Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))));
            for (int x = 2; x <= 9; x++)
                for (int y = 2; y <= 7; y++)
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_floor_iron), Dm.list(typeof(turf_open_space), typeof(turf_open_floor_plating))));
        });
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        r.Step(Second);
        return (r, bob);
    }

    private static T Make<T>(AudioRoom r, int x, int y) where T : atom => r.In(() => Dm.@new<T>(locate(x, y, 1)));

    [Fact]
    public void The_mirror_walk_takes_the_caster_into_the_mirror_beside_a_window_and_out_again()
    {
        var (r, bob) = Room(30101);
        Make<obj_structure_window>(r, 5, 4);
        var walk = r.In(() =>
        {
            var spell = Dm.@new<datum_action_cooldown_spell_jaunt_mirror_walk>(bob);
            Waiting.NoSleep(spell.Grant(bob));
            return spell;
        });
        r.In(() => Waiting.Detach(walk.enter_jaunt(bob)));
        r.Step(3 * Second);
        Assert.True(r.In(() => bob.loc is obj_effect_dummy_phased_mob_mirror_walk));
        r.In(() => Waiting.Detach(walk.exit_jaunt(bob)));
        r.Step(4 * Second);
        Assert.True(r.In(() => bob.loc is turf));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_mad_touch_gives_the_victim_the_gates_of_mansus_mood()
    {
        var (r, bob) = Room(30102);
        var carol = r.Join(5, 4, "Carol");
        r.Step(Second);
        r.In(() =>
        {
            var spell = Dm.@new<datum_action_cooldown_spell_touch_mad_touch>(bob);
            Assert.True(Dm.truthy(Waiting.NoSleep(spell.is_valid_target(carol))));
            Waiting.NoSleep(spell.cast_on_hand_hit(null, carol, bob));
            Assert.True(Dm.truthy(carol.mob_mood.mood_events["gates_of_mansus"]));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_worn_curio_spends_its_charge_and_punishes_a_non_heretic()
    {
        var (r, bob) = Room(30103);
        r.In(() =>
        {
            var uniform = Dm.@new<obj_item_clothing_under_color_grey>(bob.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.equip_to_slot_if_possible(uniform, ITEM_SLOT_ICLOTHING))));
            var belt = Dm.@new<obj_item_storage_belt_unfathomable_curio>(bob.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.equip_to_slot_if_possible(belt, ITEM_SLOT_BELT))));
            var shield = belt.GetComponent(typeof(datum_component_shielded)) as datum_component_shielded;
            Waiting.NoSleep(bob.check_block(belt, 10, "the attack", MELEE_ATTACK, 0, BRUTE));
            // a non-heretic pays for it: the charge is spent, the curio falls off and the mind is damaged
            Assert.Equal(0, Dm.num(shield.current_charges));
            Assert.Null(bob.belt);
            Assert.True(Dm.num(bob.get_organ_loss(ORGAN_SLOT_BRAIN)) >= 40);
        });
    }

    [Fact]
    public void The_cursed_blade_takes_any_wielder_and_runed_metal_offers_the_cult_recipes()
    {
        var (r, bob) = Room(30104);
        r.In(() =>
        {
            var blade = Dm.@new<obj_item_melee_sickly_blade_cursed>(bob.loc);
            Assert.True(Dm.truthy(blade.check_usability(bob)));
            var sheets = Dm.@new<obj_item_stack_sheet_runed_metal_ten>(bob.loc);
            Assert.Equal(10, Dm.num(sheets.amount));
            var recipes = (DmList)sheets.get_main_recipes();
            Assert.Contains(Dm.each<datum_stack_recipe>(recipes), recipe => Dm.str(recipe.title) == "pylon");
            Assert.False(Dm.truthy(sheets.radial_check(bob)));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Worn_glasses_with_the_style_meter_count_style_points()
    {
        var (r, bob) = Room(30105);
        var (meter, glasses) = r.In(() => (Dm.@new<obj_item_style_meter>(bob.loc), Dm.@new<obj_item_clothing_glasses_sunglasses>(bob.loc)));
        r.In(() => Waiting.NoSleep(meter.interact_with_atom(glasses, bob)));
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.equip_to_slot_if_possible(glasses, ITEM_SLOT_EYES)))));
        r.Step(2);
        var style = r.In(() => bob.GetComponent(typeof(datum_component_style)) as datum_component_style);
        Assert.NotNull(style);
        r.In(() => style.add_action("KILL", 250));
        r.Step(3 * Second);
        Assert.True(r.In(() => style.style_points > 100 && style.rank > 1));
        r.In(() => Waiting.NoSleep(bob.dropItemToGround(glasses, TRUE)));
        Assert.Null(r.In(() => bob.GetComponent(typeof(datum_component_style))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Looking_at_the_maid_in_the_mirror_hurts_it()
    {
        var (r, bob) = Room(30106);
        var maid = Make<mob_living_basic_heretic_summon_maid_in_the_mirror>(r, 6, 4);
        r.Step(2);
        float before = r.In(() => maid.health);
        r.In(() => Waiting.NoSleep(maid.examine(bob)));
        float after = r.In(() => maid.health);
        Assert.True(after < before, "being looked at did not hurt it");
        // a second look within the cooldown does nothing
        r.In(() => Waiting.NoSleep(maid.examine(bob)));
        Assert.Equal(after, r.In(() => maid.health));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_wolf_pelt_cloak_has_a_hood_and_the_supermatter_spider_dusts_what_it_bites()
    {
        var (r, bob) = Room(30107);
        var cloak = Make<obj_item_clothing_neck_cloak_wolf_coat>(r, 4, 5);
        r.Step(2);
        Assert.NotNull(r.In(() => cloak.hood));
        var spider = Make<mob_living_basic_supermatter_spider>(r, 5, 4);
        r.In(() => Waiting.Detach(spider.early_melee_attack(bob)));
        r.Step(2 * Second);
        Assert.True(r.In(() => QDELETED(bob)));
        Assert.Equal(DEAD, r.In(() => (int)Dm.num(spider.stat)));
    }
}
