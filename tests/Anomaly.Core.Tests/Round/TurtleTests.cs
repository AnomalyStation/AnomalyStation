using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Gaps;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Round;

/// <summary>
/// The flora turtle (basic/turtle/): the tree it grows from the nutrients it drinks, the three trees' pulses over trays and
/// vermin, the beaker it drinks from, the seeds it eats, its AI and cargo's turtle crate.
/// </summary>
public class TurtleTests
{
    private static string Diag(Feed feed, AudioRoom r) => "chat: " + string.Join(" | ", feed.Chat.Select(c => c.Html)) + " runtimes: " + string.Join("\n", r.Room.RuntimeText);

    private static List<string> OverlayStates(AudioRoom r, atom a) => r.In(() => Dm.each(a.overlays).Select(o => o is IDmAppearance x ? x.icon_state : Dm.str(o)).ToList());

    private static void Still(AudioRoom r, mob_living_basic mob) => r.In(() => qdel(mob.ai_controller as datum));

    private static string Examine(AudioRoom r, atom a, mob user) => r.In(() => string.Join("\n", Dm.each(Waiting.NoSleep(a.examine(user)) as DmList).Select(Dm.str)));

    private static void ResetGrowth(mob_living_basic_turtle turtle)
    {
        turtle.path_growth_progress["path_plant_healer"] = 0f;
        turtle.path_growth_progress["path_plant_mutator"] = 0f;
        turtle.path_growth_progress["path_pest_killer"] = 0f;
    }

    private static T Ability<T>(AudioRoom r, mob_living_basic_turtle turtle) where T : datum => r.In(() => Dm.each<T>(turtle.actions).FirstOrDefault());

    private static obj_machinery_hydroponics_constructable PlantedTray(AudioRoom r, int x, int y)
    {
        var tray = Place<obj_machinery_hydroponics_constructable>(r, x, y);
        r.In(() =>
        {
            var seed = Dm.@new<obj_item_seeds_tomato>(tray);
            seed.endurance = 100;
            Waiting.NoSleep(tray.set_seed(seed));
            tray.plant_health = 10f;
        });
        return tray;
    }

    [Fact]
    public void The_turtle_grows_the_tree_of_the_nutrient_it_drinks_most_and_withers_with_it()
    {
        var r = new AudioRoom(13, 9, seed: 19330);
        var bob = r.Join(4, 4, "Bob");
        var turtle = Place<mob_living_basic_turtle>(r, 6, 4);
        Still(r, turtle);
        r.In(() =>
        {
            Assert.False(InertSeam.IsInert(turtle));
            Assert.Contains(Dm.str(turtle.desc), new[] { "Likely Dog...", "Praise the Dog!", "Dog ahead.", "Could this be a Dog?" });
            Assert.Equal("turtle", Dm.str(turtle.icon_state));
            Assert.Equal(150f, ((datum_reagents)turtle.reagents).maximum_volume);
        });
        Assert.Contains("growing_tree", OverlayStates(r, turtle));

        r.In(() =>
        {
            ResetGrowth(turtle);
            var holder = (datum_reagents)turtle.reagents;
            Waiting.NoSleep(holder.add_reagent(typeof(datum_reagent_plantnutriment_eznutriment), 60));
            Waiting.NoSleep(holder.add_reagent(typeof(datum_reagent_toxin_pestkiller), 5));
            turtle.process(1f);
            Assert.Equal(3f, Dm.num(turtle.path_growth_progress["path_plant_healer"])); // 50 units and more: 3 a tick
            Assert.Equal(1f, Dm.num(turtle.path_growth_progress["path_pest_killer"])); // under 10 units: 1 a tick
            Assert.Equal(59.5f, Dm.num(holder.get_reagent_amount(typeof(datum_reagent_plantnutriment_eznutriment))), 3);
            Assert.Equal(4.5f, Dm.num(holder.get_reagent_amount(typeof(datum_reagent_toxin_pestkiller))), 3);
        });
        string young = Examine(r, turtle, bob);
        Assert.Contains("exuding plant healing properties... which is yet to develop.", young);

        // grown: the healer's tree and its ability, and no more growing
        r.In(() =>
        {
            turtle.path_growth_progress["path_plant_healer"] = 249f;
            turtle.process(1f);
            Assert.Equal("path_plant_healer", turtle.developed_path);
            Assert.Equal("healer_tree", Dm.str(turtle.grown_tree.icon_state));
        });
        Assert.Contains("healer_tree", OverlayStates(r, turtle));
        Assert.NotNull(Ability<datum_action_cooldown_mob_cooldown_turtle_tree_healer>(r, turtle));
        Assert.Contains("which seems to be fully grown.", Examine(r, turtle, bob));

        r.In(() => Waiting.NoSleep(turtle.set_resting(TRUE, TRUE)));
        r.Step(2);
        r.In(() => Assert.Equal("turtle_resting", Dm.str(turtle.icon_state)));

        r.In(() => Waiting.NoSleep(turtle.death()));
        r.Step(2);
        r.In(() => Assert.Equal("turtle_dead", Dm.str(turtle.icon_state)));
        Assert.Contains("dead_tree", OverlayStates(r, turtle));
        Assert.Contains("Its tree seems to be all withered...", Examine(r, turtle, bob));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Each_tree_pulses_over_the_trays_around_it_by_its_kind()
    {
        var r = new AudioRoom(15, 11, seed: 19331);
        var turtle = Place<mob_living_basic_turtle>(r, 4, 5);
        Still(r, turtle);
        var tray = PlantedTray(r, 7, 5);
        var rat = Place<mob_living_basic_mouse_rat>(r, 4, 8);
        Still(r, rat);

        // the healer: +5 health to a planted tray within five tiles
        r.In(() => turtle.evolve_turtle("path_plant_healer"));
        var healer = Ability<datum_action_cooldown_mob_cooldown_turtle_tree_healer>(r, turtle);
        r.In(() =>
        {
            Assert.Equal(1f, Dm.num(healer.tree_effect()));
            Assert.Equal(15f, Dm.num(tray.plant_health));
            Assert.Contains(Dm.each(turtle.vis_contents).Cast<object>(), o => o is obj_effect_temp_visual_circle_wave_tree_healer);
        });

        // the pest killer: weeds down by 2, 20 damage to a rat
        var killer = r.In(() => Dm.@new<datum_action_cooldown_mob_cooldown_turtle_tree_killer>(turtle));
        r.In(() => Waiting.NoSleep(killer.Grant(turtle)));
        r.In(() =>
        {
            tray.set_weedlevel(5);
            float ratHealth = rat.health;
            Assert.Equal(1f, Dm.num(killer.tree_effect()));
            Assert.Equal(3f, Dm.num(tray.weedlevel));
            Assert.True(rat.health < ratHealth || rat.stat == DEAD);
        });

        // the mutator: +1 instability to the tray's seed
        var mutator = r.In(() => Dm.@new<datum_action_cooldown_mob_cooldown_turtle_tree_mutator>(turtle));
        r.In(() => Waiting.NoSleep(mutator.Grant(turtle)));
        r.In(() =>
        {
            float instability = tray.myseed.instability;
            Assert.Equal(1f, Dm.num(mutator.tree_effect()));
            Assert.Equal(instability + 1, tray.myseed.instability);
        });

        // a use: the warp field fades in, six pulses three seconds apart, then the field goes
        r.In(() =>
        {
            tray.plant_health = 10f;
            Waiting.NoSleep(healer.Activate(null));
            Assert.NotNull(healer.warp);
            Assert.Contains(Dm.each(turtle.vis_contents).Cast<object>(), o => ReferenceEquals(o, healer.warp));
        });
        r.Step(16 * Second);
        r.In(() => Assert.Equal(40f, Dm.num(tray.plant_health), 3));
        r.Step(4 * Second);
        r.In(() => Assert.Null(healer.warp));

        // a dead turtle's tree does nothing
        r.In(() =>
        {
            Waiting.NoSleep(turtle.death());
            Assert.Equal(0f, Dm.num(healer.tree_effect()));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_turtle_drinks_plant_nutrients_from_a_beaker_and_refuses_water()
    {
        var r = new AudioRoom(13, 9, seed: 19332);
        Feed feed = Listen(r);
        var bob = r.Join(4, 4, "Bob");
        var turtle = Place<mob_living_basic_turtle>(r, 5, 4);
        Still(r, turtle);
        var water = Place<obj_item_reagent_containers_cup_beaker>(r, 4, 4);
        var nutrient = Place<obj_item_reagent_containers_cup_beaker>(r, 4, 4);
        r.In(() =>
        {
            Waiting.NoSleep(((datum_reagents)water.reagents).add_reagent(typeof(datum_reagent_water), 30));
            Waiting.NoSleep(((datum_reagents)nutrient.reagents).add_reagent(typeof(datum_reagent_toxin_pestkiller), 30));
            Assert.Equal((float)ITEM_INTERACT_SUCCESS, Dm.num(Waiting.NoSleep(turtle.item_interaction(bob, water, Dm.list()))));
        });
        Assert.True(feed.Any("refuses to drink!"), Diag(feed, r));

        r.In(() => Waiting.Detach(turtle.item_interaction(bob, nutrient, Dm.list())));
        r.Step(3 * Second);
        // five units drunk, less what the turtle's growth has used since (0.5 a second)
        r.In(() => Assert.InRange(Dm.num(((datum_reagents)turtle.reagents).get_reagent_amount(typeof(datum_reagent_toxin_pestkiller))), 4f, 5f));
        Assert.True(feed.Any("drinks happily"), Diag(feed, r));
        Assert.Contains(r.Sounds.Heard, s => (s.File ?? "").EndsWith("drink.ogg", StringComparison.Ordinal));

        r.In(() =>
        {
            Waiting.NoSleep(turtle.death());
            Waiting.NoSleep(turtle.item_interaction(bob, nutrient, Dm.list()));
        });
        Assert.True(feed.Any("its dead!"), Diag(feed, r));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_turtle_eats_seeds_that_grow_food_and_spits_out_their_fruit()
    {
        var r = new AudioRoom(13, 9, seed: 19333);
        Feed feed = Listen(r);
        r.Join(4, 4, "Bob");
        var turtle = Place<mob_living_basic_turtle>(r, 6, 4);
        Still(r, turtle);
        var tomato = Place<obj_item_seeds_tomato>(r, 6, 5);
        var odd = Place<obj_item_seeds_tomato>(r, 6, 5);
        r.In(() =>
        {
            Assert.Equal((float)NONE, Dm.num(turtle.pre_eat_food(turtle, tomato)));
            odd.product = typeof(obj_item_stack_sheet_mineral_wood);
            Assert.Equal((float)COMSIG_MOB_CANCEL_EAT, Dm.num(turtle.pre_eat_food(turtle, odd)));
            Assert.Equal((float)NONE, Dm.num(turtle.post_eat(turtle, tomato)));
        });
        r.Step(31 * Second);
        r.In(() => Assert.NotNull(Dm.locate<obj_item_food_grown_tomato>(turtle.loc)));
        Assert.True(feed.Any("spits out some food"), Diag(feed, r));

        // a random seed cannot be digested: swallowed, then spat out whole
        var random = Place<obj_item_seeds_random>(r, 6, 5);
        r.In(() => Assert.Equal((float)COMSIG_MOB_TERMINATE_EAT, Dm.num(turtle.post_eat(turtle, random))));
        r.In(() => Assert.Same(turtle, random.loc));
        r.Step(21 * Second);
        r.In(() => Assert.Same(turtle.loc, random.loc));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_turtle_crate_ships_a_turtle_in_stasis()
    {
        var r = new AudioRoom(13, 9, seed: 19334);
        var crate = r.In(() =>
        {
            var pack = Dm.@new<datum_supply_pack_critter_stasis_turtle>();
            return Waiting.NoSleep(pack.generate(locate(6, 4, 1))) as atom;
        });
        r.In(() =>
        {
            var turtle = Dm.locate<mob_living_basic_turtle>(crate);
            Assert.NotNull(turtle);
            Assert.True(Dm.truthy(turtle.has_status_effect(typeof(datum_status_effect_grouped_stasis))));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_turtle_wanders_by_its_behaviour_tree_and_a_grown_one_uses_its_tree_on_its_own()
    {
        var r = new AudioRoom(15, 11, seed: 19335);
        var turtle = Place<mob_living_basic_turtle>(r, 5, 5);
        PlantedTray(r, 9, 5);
        r.Join(2, 2, "Bob"); // a basic mob's AI idles with no player on its level
        r.Dummy(5, 8);
        r.Step(40 * Second);
        r.In(() => turtle.evolve_turtle("path_pest_killer"));
        var killer = Ability<datum_action_cooldown_mob_cooldown_turtle_tree_killer>(r, turtle);
        r.Step(20 * Second);
        r.In(() =>
        {
            Assert.Same(killer, (turtle.ai_controller as datum_ai_controller).blackboard[BB_GENERIC_ACTION]);
            Assert.True(killer.next_use_time > 0, "the AI used the tree");
        });
        r.AssertNoRuntimes();
    }
}
