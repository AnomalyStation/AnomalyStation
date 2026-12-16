using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using Anomaly.Core.Tests.Tools;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Character;

/// <summary>
/// The pirates' gear: the cargo hold pad and its terminal selling cash, holochips and hostages to the pirates' market; the shuttle
/// scrambler siphoning the cargo budget and blockading trade; the loot locator; the cannons (cannonballs, gunpowder or welding fuel,
/// lit fuse), the canister gatling and the improvised ballista; the Hand of Midas and its Midas Blight; the deathmatch's lizard
/// and felinid loadouts.
/// </summary>
public class PirateGearTests
{
    /// A room with a station level and a powered area, Dynamic's economy fired once.
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Bob) StationRoom(ulong seed)
    {
        var r = new AudioRoom(15, 11, seed: seed);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(3, 4, "Bob");
        r.In(() =>
        {
            GLOB.station_levels_cache.len = 1;
            GLOB.station_levels_cache[1] = TRUE;
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1, "station", Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))));
            var room = (area)get_area(bob);
            room.requires_power = FALSE; // the toy room has no APC
            GLOB.the_station_areas = Dm.list(room.type);
        });
        r.Step(Second);
        for (int i = 0; i < 30 && r.In(() => SSeconomy.times_fired) < 1; i++)
            r.Step(Second);
        return (r, feed, bob);
    }

    /// Puts the item in the active hand and waits out the click cooldown of the last use.
    private static void Hold(AudioRoom r, mob_living_carbon_human who, obj_item item)
    {
        r.In(() => Waiting.NoSleep(who.put_in_active_hand(item, forced: TRUE)));
        r.Step(Second);
    }

    [Fact]
    public void The_pirates_gear_is_live()
    {
        foreach (Type t in new[]
        {
            typeof(obj_machinery_shuttle_scrambler), typeof(obj_machinery_loot_locator), typeof(datum_export_pirate_ransom),
            typeof(datum_export_pirate_parrot), typeof(datum_export_pirate_cash), typeof(datum_export_pirate_holochip),
            typeof(obj_structure_cannon), typeof(obj_structure_cannon_trash), typeof(obj_structure_cannon_mystery_box),
            typeof(obj_item_stack_cannonball_fourteen), typeof(obj_item_stack_cannonball_shellball_seven), typeof(obj_item_stack_cannonball_emp),
            typeof(obj_structure_mounted_gun_organ_gun), typeof(obj_structure_mounted_gun_canister_gatling),
            typeof(obj_structure_mounted_gun_ratvarian_repeater), typeof(obj_structure_mounted_gun_ballista),
            typeof(obj_projectile_bullet_ballista_spear_dragonator), typeof(obj_projectile_bullet_ballista_spear_prod),
            typeof(datum_component_projectile_instance_drop), typeof(obj_item_gun_magic_midas_hand), typeof(obj_projectile_magic_midas_round),
            typeof(datum_status_effect_midas_blight),
        })
            Assert.False(InertSeam.IsInertType(t), t.Name + " is inert");
    }

    [Fact]
    public void The_cargo_hold_terminal_sells_the_cash_and_chips_on_its_pad()
    {
        var r = new AudioRoom(11, 9, seed: 19870);
        mob_living_carbon_human bob = r.Join(5, 5, "Bob");
        var pad = Place<obj_machinery_piratepad>(r, 5, 4);
        var terminal = Place<obj_machinery_computer_piratepad_control>(r, 5, 6);
        Assert.Same(pad, r.In(() => terminal.pad_ref?.resolve()));
        var (chip, cash) = r.In(() =>
        {
            turf on_pad = get_turf(pad);
            return (Dm.@new<obj_item_holochip>(on_pad, 250), Dm.@new<obj_item_stack_spacecash_c100>(on_pad, 2));
        });

        Click(r, bob, terminal);
        OpenedWindow(r, bob, out string window, out var data);
        Assert.Equal("CargoHoldTerminal", r.In(() => terminal.interface_type));
        Assert.Equal(0, data.GetProperty("points").GetDouble());
        Assert.Equal(1, data.GetProperty("pad").GetInt32());

        Act(r, bob, window, "recalc");
        string predicted = r.In(() => terminal.status_report);
        Assert.StartsWith("Predicted value: ", predicted);
        Assert.Contains("250", predicted);
        Assert.Contains("200", predicted);
        Assert.Equal(0f, r.In(() => terminal.points));

        Act(r, bob, window, "send");
        Assert.True(Dm.truthy(r.In(() => terminal.sending)));
        r.Step((int)r.In(() => terminal.warmup_time) / 10 * Second + Second);
        Assert.Equal(450f, r.In(() => terminal.points));
        Assert.True(r.In(() => QDELETED(chip) && QDELETED(cash)));
        Assert.StartsWith("Sold: ", r.In(() => terminal.status_report));
        Assert.NotNull(r.In(() => terminal.total_report));
    }

    private static void OpenedWindow(AudioRoom r, mob who, out string window, out System.Text.Json.JsonElement data)
    {
        var outputs = Take(who);
        System.Text.Json.JsonElement full = LastFullUpdate(outputs, out window);
        Assert.Equal("CargoHoldTerminal", InterfaceOf(full));
        data = full.GetProperty("data");
    }

    [Fact]
    public void The_pirates_ransom_a_conscious_crewman_and_their_locator_finds_a_parrot()
    {
        var (r, feed, bob) = StationRoom(19871);
        var ransom = r.In(() => Dm.each<datum_export_pirate_ransom>(GLOB.exports_list).Single());
        Assert.Equal(1000f, r.In(() => Dm.num(ransom.get_base_cost(bob))));
        r.In(() => ADD_TRAIT(bob, TRAIT_HIGH_VALUE_RANSOM, "test"));
        Assert.Equal(3000f, r.In(() => Dm.num(ransom.get_base_cost(bob))));
        r.In(() => bob.faction = Dm.list(FACTION_PIRATE));
        Assert.Equal(0f, r.In(() => Dm.num(ransom.get_base_cost(bob)))); // a fellow pirate is worth nothing
        r.In(() => bob.faction = Dm.list(FACTION_NEUTRAL));
        r.In(() => Waiting.NoSleep(bob.set_stat(SOFT_CRIT)));
        Assert.Equal(0f, r.In(() => Dm.num(ransom.get_base_cost(bob)))); // mint condition only
        r.In(() => Waiting.NoSleep(bob.set_stat(STABLE)));

        var locator = Place<obj_machinery_loot_locator>(r, 4, 4);
        r.In(() => Waiting.NoSleep(locator.interact(bob)));
        r.Step(4);
        Assert.True(feed.Any("No valuables located. Try again later."), "nothing of value on the station yet");
        var polly = Place<mob_living_basic_parrot>(r, 8, 6);
        r.In(() => Waiting.NoSleep(locator.interact(bob)));
        r.Step(4);
        Assert.True(feed.Any("locator recharging!"), "the locator recharges for 10 seconds");
        r.Step(10 * Second);
        r.In(() => Waiting.NoSleep(locator.interact(bob)));
        r.Step(4);
        Assert.True(feed.Any("Located: " + r.In(() => polly.name)), "the locator names the parrot");

        // the pad sells the parrot alive to the pirates for 2000
        var parrot_export = r.In(() => Dm.each<datum_export_pirate_parrot>(GLOB.exports_list).Single());
        Assert.Same(polly, r.In(() => parrot_export.find_loot()));
        Assert.Equal(2000f, r.In(() => parrot_export.get_cost(polly)));
    }

    [Fact]
    public void The_shuttle_scrambler_siphons_the_cargo_budget_and_blockades_trade_until_destroyed()
    {
        var (r, feed, bob) = StationRoom(19872);
        // the room has no map, so SSshuttle has no cargo shuttle for the blockade to strand: one idle in a corner
        r.In(() => SSshuttle.supply = Dm.@new<obj_docking_port_mobile_supply>(locate(13, 9, 1)));
        var scrambler = Place<obj_machinery_shuttle_scrambler>(r, 4, 6);
        Assert.Equal("dominator", r.In(() => scrambler.icon_state));
        float before = r.In(() => SSeconomy.get_dep_account(ACCOUNT_CAR).account_balance);

        r.In(() =>
        {
            Waiting.NoSleep(scrambler.toggle_on(bob));
            scrambler.update_appearance();
            scrambler.send_notification();
        });
        r.Step(5 * Second);
        Assert.Equal("dominator-Blue", r.In(() => scrambler.icon_state));
        Assert.True(Dm.truthy(r.In(() => SSshuttle.trade_blockade[scrambler])));
        Assert.NotNull(r.In(() => scrambler.GetComponent(typeof(datum_component_gps))));
        Assert.True(feed.Any("The scrambling signal can now be tracked by GPS."));
        Assert.True(feed.Any("Data theft signal detected; source registered on local GPS units."));
        float stored = r.In(() => scrambler.credits_stored);
        Assert.True(stored >= 5, "it siphons 5 credits a tick");
        float after = r.In(() => SSeconomy.get_dep_account(ACCOUNT_CAR).account_balance);
        Assert.Equal(before - stored, after);

        // using it while active dumps the siphoned credits as a holochip
        r.In(() => Waiting.NoSleep(scrambler.interact(bob)));
        r.Step(2);
        var chip = r.In(() => Around<obj_item_holochip>(scrambler).Single());
        Assert.True(r.In(() => Dm.num(chip.credits)) >= stored);
        Assert.Equal(0f, r.In(() => scrambler.credits_stored));

        r.In(() => qdel(scrambler));
        r.Step(2);
        Assert.False(Dm.truthy(r.In(() => SSshuttle.trade_blockade[scrambler])));
    }

    [Fact]
    public void A_cannon_loaded_with_a_ball_and_gunpowder_fires_when_lit()
    {
        var r = new AudioRoom(15, 9, seed: 19873);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(3, 4, "Bob");
        var cannon = r.In(() =>
        {
            var c = Dm.@new<obj_structure_cannon>(locate(4, 4, 1));
            Waiting.NoSleep(c.setDir(EAST));
            return c;
        });
        r.Step(Second);

        var balls = r.In(() => Dm.@new<obj_item_stack_cannonball_four>(get_turf(bob)));
        Hold(r, bob, balls);
        Click(r, bob, cannon);
        Assert.NotNull(r.In(() => cannon.loaded_cannonball));
        Assert.Equal(3f, r.In(() => Dm.num(balls.amount)));
        Assert.Equal("cannonballs_3", r.In(() => balls.icon_state));
        r.In(() => qdel(balls));

        var keg = r.In(() =>
        {
            var b = Dm.@new<obj_item_reagent_containers_cup_beaker>(get_turf(bob));
            Waiting.NoSleep(((datum_reagents)b.reagents).add_reagent(typeof(datum_reagent_gunpowder), 30));
            return b;
        });
        Hold(r, bob, keg);
        Click(r, bob, cannon);
        Assert.True(feed.Any("loaded with gunpowder"));
        Assert.Equal(15f, r.In(() => Dm.num(((datum_reagents)cannon.reagents).get_reagent_amount(typeof(datum_reagent_gunpowder)))));
        r.In(() => qdel(keg));

        var lighter = r.In(() =>
        {
            var l = Dm.@new<obj_item_lighter>(get_turf(bob));
            l.set_lit(TRUE);
            return l;
        });
        Hold(r, bob, lighter);
        Click(r, bob, cannon);
        Assert.True(Dm.truthy(r.In(() => cannon.charge_ignited)));
        r.Step(2 * Second);
        Assert.False(Dm.truthy(r.In(() => cannon.charge_ignited)));
        Assert.Null(r.In(() => cannon.loaded_cannonball));
        Assert.Contains(r.Sounds.Heard, h => h.File == "sound/items/weapons/gun/general/cannon.ogg");
        // tg's remove_all() takes one unit by default: the rest of the charge stays in the barrel
        Assert.Equal(14f, r.In(() => Dm.num(((datum_reagents)cannon.reagents).total_volume)));

        // welding fuel weakens the ball by 20 damage
        float fuel_damage = r.In(() =>
        {
            Waiting.NoSleep(((datum_reagents)cannon.reagents).remove_all(100));
            Waiting.NoSleep(((datum_reagents)cannon.reagents).add_reagent(typeof(datum_reagent_fuel), 15));
            cannon.loaded_cannonball = Dm.@new<obj_item_stack_cannonball>(cannon);
            Waiting.NoSleep(cannon.fire());
            return Dm.num(Dm.each<obj_projectile_bullet_cannonball>(Dm.world).Last().damage);
        });
        Assert.Equal(110f - 20, fuel_damage); // cannonball.dm:4 damage = 110, cannon.dm:2 BAD_FUEL_DAMAGE_TAX
    }

    [Fact]
    public void The_canister_gatling_sprays_fifty_shots_and_takes_a_canister_to_reload()
    {
        var r = new AudioRoom(15, 9, seed: 19874);
        mob_living_carbon_human bob = r.Join(3, 4, "Bob");
        var gatling = r.In(() =>
        {
            var g = Dm.@new<obj_structure_mounted_gun_canister_gatling>(locate(4, 4, 1));
            Waiting.NoSleep(g.setDir(EAST));
            return g;
        });
        r.Step(Second);
        Assert.Equal(50f, r.In(() => gatling.shots_in_gun));

        Click(r, bob, gatling);
        r.Step(6);
        Assert.True(Dm.truthy(r.In(() => gatling.is_firing)));
        Assert.Equal("canister_gatling_fire", r.In(() => gatling.icon_state));
        r.Step(6 * Second);
        Assert.False(Dm.truthy(r.In(() => gatling.is_firing)));
        Assert.Equal("canister_gatling", r.In(() => gatling.icon_state));
        Assert.Equal(0f, r.In(() => gatling.shots_in_gun));
        r.AssertNoRuntimes();
        // tg queues every shot before the first fires (fire_sequence's loop empties shots_in_gun), so each plays the last shot's sound
        Assert.Contains(r.Sounds.Heard, h => h.File == "sound/items/weapons/gun/general/mountedgunend.ogg");
        Assert.DoesNotContain(r.Sounds.Heard, h => h.File == "sound/items/weapons/gun/general/mountedgun.ogg");

        var canister = r.In(() => Dm.@new<obj_item_ammo_casing_canister_shot>(get_turf(bob)));
        Hold(r, bob, canister);
        Click(r, bob, gatling);
        Assert.Equal(50f, r.In(() => gatling.shots_in_gun));
        Assert.True(r.In(() => QDELETED(canister)));
    }

    [Fact]
    public void The_ballista_loads_a_spear_and_fires_it_down_range_where_it_drops()
    {
        var r = new AudioRoom(15, 9, seed: 19875);
        mob_living_carbon_human bob = r.Join(3, 4, "Bob");
        var ballista = r.In(() =>
        {
            var b = Dm.@new<obj_structure_mounted_gun_ballista>(locate(4, 4, 1));
            Waiting.NoSleep(b.setDir(EAST));
            return b;
        });
        r.Step(Second);
        var spear = r.In(() => Dm.@new<obj_item_spear>(get_turf(bob)));
        Hold(r, bob, spear);
        Click(r, bob, ballista);
        r.Step(7 * Second); // six seconds to load
        Assert.Same(spear, r.In(() => ballista.loaded_spear));
        Assert.Same(ballista, r.In(() => spear.loc));
        Assert.Equal("improvised_ballista_loaded", r.In(() => ballista.icon_state));

        r.In(() => bob.swap_hand());
        Click(r, bob, ballista);
        r.Step(5 * Second);
        Assert.Null(r.In(() => ballista.loaded_spear));
        Assert.Equal("improvised_ballista", r.In(() => ballista.icon_state));
        Assert.IsAssignableFrom<turf>(r.In(() => spear.loc));
        Assert.True(r.In(() => Dm.num(spear.x)) > 4, "the spear flew east before dropping");
        Assert.Contains(r.Sounds.Heard, h => h.File == "sound/items/xbow_lock.ogg");
    }

    [Fact]
    public void The_hand_of_midas_blights_a_target_and_drains_the_gold_back_to_reload()
    {
        var r = new AudioRoom(15, 9, seed: 19876);
        mob_living_carbon_human bob = r.Join(3, 4, "Bob");
        mob_living_carbon_human vic = r.Join(4, 4, "Vic");
        var gun = r.In(() => Dm.@new<obj_item_gun_magic_midas_hand>(get_turf(bob)));
        Hold(r, bob, gun);
        r.Step(Second);
        Assert.Equal(30f, r.In(() => gun.gold_timer));

        // the gold pellet takes the gun's gold and gives the target three seconds of Midas Blight
        r.In(() =>
        {
            var pellet = Dm.@new<obj_projectile_magic_midas_round>(get_turf(bob));
            pellet.fired_from = gun;
            pellet.firer = bob;
            Waiting.NoSleep(pellet.fire(dir2angle(EAST)));
        });
        r.Step(Second);
        Assert.Equal(0f, r.In(() => gun.gold_timer));
        var blight = r.In(() => vic.has_status_effect(typeof(datum_status_effect_midas_blight)) as datum_status_effect_midas_blight);
        Assert.NotNull(blight);
        Assert.True(r.In(() => Dm.num(((datum_reagents)vic.reagents).get_reagent_amount(typeof(datum_reagent_gold_cursed)))) > 0, "the blood turns to gold");
        Assert.Equal("midas_1", r.In(() => blight.midas_state));
        Assert.NotNull(r.In(() => vic.movespeed_modification?[MOVESPEED_ID_MIDAS_BLIGHT]));
        r.Step(4 * Second);
        Assert.Null(r.In(() => vic.has_status_effect(typeof(datum_status_effect_midas_blight))));
        Assert.Null(r.In(() => vic.movespeed_modification?[MOVESPEED_ID_MIDAS_BLIGHT]));

        // a right click drains the gold from the target's blood: one second, then the gun holds that gold as its next shot
        float gold = r.In(() => Dm.num(((datum_reagents)vic.reagents).get_reagent_amount(typeof(datum_reagent_gold), type_check: REAGENT_SUB_TYPE)));
        Assert.True(gold > 0);
        r.In(() => Waiting.Detach(gun.interact_with_atom_secondary(vic, bob)));
        r.Step(2 * Second);
        Assert.Equal(0f, r.In(() => Dm.num(((datum_reagents)vic.reagents).get_reagent_amount(typeof(datum_reagent_gold), type_check: REAGENT_SUB_TYPE))));
        Assert.True(r.In(() => gun.gold_timer) > 0);
        Assert.Equal(1f, r.In(() => Dm.num(gun.charges)));
    }

    [Fact]
    public void The_deathmatch_lizard_and_felinid_loadouts_change_the_species()
    {
        var r = new AudioRoom(9, 9, seed: 19877);
        mob_living_carbon_human liz = r.Join(3, 4, "Liz");
        mob_living_carbon_human cat = r.Join(5, 4, "Cat");
        r.In(() => Waiting.NoSleep(liz.equipOutfit(typeof(datum_outfit_deathmatch_loadout_lizardkind))));
        r.In(() => Waiting.NoSleep(cat.equipOutfit(typeof(datum_outfit_deathmatch_loadout_felinid))));
        r.Step(Second);
        Assert.True(r.In(() => islizard(liz)));
        Assert.True(r.In(() => isfelinid(cat)));
        Assert.IsType<obj_item_mop_advanced>(r.In(() => liz.get_active_held_item() ?? liz.get_inactive_held_item()));
        Assert.IsType<obj_item_melee_curator_whip>(r.In(() => cat.belt));
    }
}
