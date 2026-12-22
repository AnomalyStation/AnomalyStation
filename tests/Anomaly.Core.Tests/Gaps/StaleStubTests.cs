using System.Linq;
using System.Text.Json;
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
/// Procs that waited for their mechanics: welding a robotic limb, a door on a mech, a shrapnel crystal, the emagged light replacer,
/// recolouring an ID, the zombie's bite, Summon Guns from the secrets menu and the dramatic shattering of a window and its grille.
/// </summary>
public class StaleStubTests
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

    private static T Hold<T>(AudioRoom r, mob_living_carbon_human who) where T : obj_item => r.In(() =>
    {
        var item = Dm.@new<T>(who.loc);
        Waiting.NoSleep(who.put_in_active_hand(item));
        return item;
    });

    // tgui_alert's AlertModal answered through its window
    private static void Answer(AudioRoom r, mob who, string choice)
    {
        r.Step(4);
        string window = null;
        foreach (TguiOutput o in Take(who))
        {
            if (o.Kind != TguiOutputKind.Message)
                continue;
            using JsonDocument doc = JsonDocument.Parse(o.Json);
            if (doc.RootElement.GetProperty("type").GetString() == "update" && InterfaceOf(doc.RootElement.GetProperty("payload")) == "AlertModal")
                window = o.WindowId;
        }
        Assert.NotNull(window);
        Act(r, who, window, "choose", ("choice", choice));
    }

    [Fact]
    public void A_welder_takes_the_dents_out_of_a_robotic_arm()
    {
        var (r, bob) = Room(30201);
        var carol = r.Join(5, 4, "Carol");
        r.Step(Second);
        var welder = Hold<obj_item_weldingtool>(r, bob);
        var arm = r.In(() =>
        {
            var robot = Dm.@new<obj_item_bodypart_arm_left_robot>(carol.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(robot.replace_limb(carol))));
            Waiting.NoSleep(robot.receive_damage(brute: 20, burn: 0));
            welder.switched_on(bob);
            bob.zone_selected = BODY_ZONE_L_ARM;
            return robot;
        });
        float before = r.In(() => arm.brute_dam);
        Assert.True(before > 0);
        r.In(() => Waiting.Detach(welder.try_heal_loop(carol, bob)));
        r.Step(2 * Second);
        Assert.True(r.In(() => arm.brute_dam) < before);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void An_unsafe_door_crushes_a_mech()
    {
        var (r, _) = Room(30202);
        var door = Make<obj_machinery_door_airlock>(r, 6, 4);
        var mech = Make<obj_vehicle_sealed_mecha_ripley>(r, 6, 4);
        float before = r.In(() => Dm.num(mech.atom_integrity));
        r.In(() => Waiting.Detach(door.crush()));
        r.Step(Second);
        Assert.True(r.In(() => Dm.num(mech.atom_integrity)) < before);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_shrapnel_crystal_gets_its_pellet_cloud()
    {
        var (r, _) = Room(30203);
        var crystal = Make<obj_item_grenade_gas_crystal_healium_crystal>(r, 6, 4);
        r.In(() =>
        {
            crystal.shrapnel_type = typeof(obj_projectile_bullet_shrapnel);
            crystal.shrapnel_radius = 2;
            Waiting.Detach(crystal.arm_grenade());
            Assert.NotNull(crystal.GetComponent(typeof(datum_component_pellet_cloud)));
        });
        r.Step(10 * Second);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void An_emagged_light_replacer_fits_a_bulb_full_of_plasma()
    {
        var (r, bob) = Room(30204);
        var replacer = Hold<obj_item_lightreplacer>(r, bob);
        var fixture = Make<obj_machinery_light>(r, 5, 4);
        r.In(() =>
        {
            replacer.obj_flags = Dm.num(Dm.bitor(replacer.obj_flags, EMAGGED));
            fixture.status = LIGHT_EMPTY;
            // a switched-off fixture: in a lit one the plasma would ignite at once
            ((area)get_area(fixture)).lightswitch = FALSE;
            Waiting.Detach(replacer.replace_light(fixture, bob));
        });
        r.Step(Second);
        Assert.True(r.In(() => Dm.num((fixture.reagents as datum_reagents).get_reagent_amount(typeof(datum_reagent_toxin_plasma)))) > 0);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_crayon_recolours_an_id_cards_department()
    {
        var (r, bob) = Room(30205);
        var card = Hold<obj_item_card_id_advanced>(r, bob);
        var crayon = r.In(() =>
        {
            var c = Dm.@new<obj_item_toy_crayon_red>(bob.loc);
            c.is_capped = FALSE;
            Waiting.NoSleep(bob.put_in_inactive_hand(c));
            return c;
        });
        Take(bob);
        r.In(() =>
        {
            usr = bob;
            Waiting.Detach(card.recolor_id(bob, crayon));
        });
        Answer(r, bob, "Department");
        r.Step(4 * Second);
        Assert.Equal(crayon.paint_color, r.In(() => Dm.str(card.department_color_override)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_zombies_bite_infects()
    {
        var (r, bob) = Room(30206);
        var zombie = Make<mob_living_basic_zombie>(r, 5, 4);
        r.In(() =>
        {
            zombie.infection_chance = 100;
            zombie.melee_damage_lower = 1;
            zombie.melee_damage_upper = 1;
            Waiting.Detach(zombie.melee_attack(bob, ignore_cooldown: TRUE));
        });
        r.Step(Second);
        Assert.IsType<obj_item_organ_zombie_infection>(r.In(() => bob.get_organ_slot(ORGAN_SLOT_ZOMBIE)));
    }

    [Fact]
    public void The_secrets_menu_summons_guns()
    {
        var (r, bob) = Room(30207);
        r.In(() => Dm.@new<datum_admins>(Dm.list(Dm.@new<datum_admin_rank>("!localhost!", RANK_SOURCE_LOCAL, R_EVERYTHING, R_DBRANKS, R_EVERYTHING)), bob.ckey, 1, 1));
        Take(bob);
        r.In(() => Waiting.Detach(secrets(bob.client)));
        Data(r, bob, out string window);
        Act(r, bob, window, "guns");
        Answer(r, bob, "No Antags");
        r.Step(Second);
        Assert.True(r.In(() => GLOB.summon_guns != null));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_window_and_its_grille_shatter_and_come_back()
    {
        var (r, _) = Room(30208);
        var grille = Make<obj_structure_grille>(r, 6, 4);
        var window = Make<obj_structure_window_fulltile>(r, 6, 4);
        var home = r.In(() => window.loc);
        float integrity = r.In(() => Dm.num(window.atom_integrity));
        r.In(() => window.temporary_shatter());
        r.Step(2 * Second);
        Assert.Null(r.In(() => window.loc));
        Assert.Null(r.In(() => grille.loc));
        r.Step(5 * Second);
        Assert.Same(home, r.In(() => window.loc));
        Assert.Same(home, r.In(() => grille.loc));
        r.AssertNoRuntimes();
        Assert.Equal(integrity, r.In(() => Dm.num(window.atom_integrity)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Reset_Thunderdome_rebuilds_the_arena_on_its_own_level_and_leaves_the_station()
    {
        var r = new AudioRoom(40, 16, seed: 30209, levels: 2);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        string file = System.IO.Path.Combine(Anomaly.Core.Tests.Tg.M3Maps.P2.MapFixtures.RepoRoot(), "maps", "templates", "admin_thunderdome.as3dmap");
        turf[] station = null;
        Type[] before = null;
        obj_item_crowbar litter = null;
        r.In(() =>
        {
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1, "station", Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))),
                Dm.@new<datum_space_level>(2, "CentCom", Dm.list(Dm.kv(ZTRAIT_CENTCOM, TRUE))));
            DmWorldState.Of(r.World).Files.WriteText("_maps/templates/admin_thunderdome.dmm", System.IO.File.ReadAllText(file));
            SSmapping.map_templates["admin_thunderdome.dmm"] = Dm.@new<datum_map_template>("_maps/templates/admin_thunderdome.dmm", "admin_thunderdome.dmm");
            var arena = Dm.@new<area_centcom_tdome_arena>(null);
            GLOB.areas_by_type[typeof(area_centcom_tdome_arena)] = arena;
            for (int x = 5; x <= 20; x++)
                for (int y = 3; y <= 8; y++)
                    { var t = (turf)locate(x, y, 2); t.change_area((area)t.loc, arena); }
            litter = Dm.@new<obj_item_crowbar>(locate(10, 5, 2));
            station = Enumerable.Range(1, 40).SelectMany(x => Enumerable.Range(1, 16).Select(y => (turf)locate(x, y, 1))).ToArray();
            before = station.Select(t => t.GetType()).ToArray();
            Dm.@new<datum_admins>(Dm.list(Dm.@new<datum_admin_rank>("!localhost!", RANK_SOURCE_LOCAL, R_EVERYTHING, R_DBRANKS, R_EVERYTHING)), bob.ckey, 1, 1);
        });
        Take(bob);
        r.In(() => Waiting.Detach(secrets(bob.client)));
        Data(r, bob, out string window);
        Act(r, bob, window, "tdomereset");
        Answer(r, bob, "No");
        r.Step(5 * Second);
        Assert.True(r.In(() => QDELETED(litter)));
        // the template's row 11 has fake glass at its x 10: the corner is (5 - 3, 3 - 1)
        Assert.IsType<turf_closed_indestructible_fakeglass>(r.In(() => locate(2 + 9, 2 + 10, 2)));
        Assert.Equal(before, r.In(() => station.Select(t => locate(t.x, t.y, 1).GetType()).ToArray()));
        r.AssertNoRuntimes();
    }
}
