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
/// The departments' small tools in a booted toy room with Bob as a player: tg's gun crafting parts (guncrafting.dm: the receiver,
/// stock and giant wrench's slapcrafting, a smoothbore disabler slapcrafted onto a stock), the reflex hammer (reflex_hammer.dm: the
/// knee tap), the paramedic's jaws of recovery (crowbar.dm:311: the forced door's alert on the security and the medical channels)
/// and the held bee's holder (inhand_holder.dm:139: the bee dies with it); and the jobs' outfit extras (janitor.dm:48, lawyer.dm:49,
/// scientist.dm:58, shaft_miner.dm:104).
/// </summary>
public class DepartmentToolsTests
{
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Bob) Room(ulong seed)
    {
        var r = new AudioRoom(13, 9, seed: seed);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        r.In(() => ADD_TRAIT(bob, TRAIT_ADVANCEDTOOLUSER, "test"));
        r.Step(Second);
        return (r, feed, bob);
    }

    private static T Hold<T>(AudioRoom r, mob_living_carbon_human who) where T : obj_item
    {
        T item = r.In(() => Dm.@new<T>(who.loc));
        r.Step(2);
        r.In(() =>
        {
            Waiting.NoSleep(who.drop_all_held_items());
            Waiting.NoSleep(who.put_in_active_hand(item));
        });
        r.In(() => Assert.Same(item, who.get_active_held_item()));
        return item;
    }

    private static bool Heard(AudioRoom r, string file) => r.Sounds.Heard.Any(s => (s.File ?? "").Contains(file, StringComparison.Ordinal));

    [Fact]
    public void TheReceiverStockAndGiantWrenchCarryTheirSlapcraftingRecipesAndTheKitsInitialize()
    {
        var (r, _, _) = Room(19300);
        var receiver = Place<obj_item_weaponcrafting_receiver>(r, 6, 4);
        var stock = Place<obj_item_weaponcrafting_stock>(r, 7, 4);
        var wrench = Place<obj_item_weaponcrafting_giant_wrench>(r, 8, 4);
        var kit = Place<obj_item_weaponcrafting_gunkit_nuclear>(r, 9, 4);
        r.In(() =>
        {
            Assert.NotNull(receiver._listen_lookup?[COMSIG_ATOM_ATTACKBY]);
            Assert.NotNull(stock._listen_lookup?[COMSIG_ATOM_ATTACKBY]);
            Assert.NotNull(wrench._listen_lookup?[COMSIG_ATOM_ATTACKBY]);
            Assert.Null(kit._listen_lookup?[COMSIG_ATOM_ATTACKBY]); // the kit is slapped onto the gun instead
            Assert.Equal(new[] { typeof(datum_crafting_recipe_pipegun) },
                Dm.each<Type>(TgState.Current.obj_item_weaponcrafting_receiver__create_slapcraft_component__slapcraft_recipe_list).ToArray());
            Assert.Equal(new[] { typeof(datum_crafting_recipe_smoothbore_disabler), typeof(datum_crafting_recipe_laser_musket) },
                Dm.each<Type>(TgState.Current.obj_item_weaponcrafting_stock__create_slapcraft_component__slapcraft_recipe_list).ToArray());
            Assert.Equal(new[] { typeof(datum_crafting_recipe_giant_wrench) },
                Dm.each<Type>(TgState.Current.obj_item_weaponcrafting_giant_wrench__create_slapcraft_component__slapcraft_recipe_list).ToArray());
            Assert.Equal("receiver", receiver.icon_state);
            Assert.Equal("riflestock", stock.icon_state);
            Assert.Equal("weaponkit_gw", wrench.icon_state);
            Assert.Equal("kitsuitcase", kit.icon_state);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void APipeSlappedOntoARifleStockCraftsASmoothboreDisablerFromThePartsNearby()
    {
        var (r, _, bob) = Room(19301);
        var stock = Place<obj_item_weaponcrafting_stock>(r, 5, 4);
        r.In(() =>
        {
            Dm.@new<obj_item_stack_cable_coil>(locate(4, 3, 1), 5f);
            Dm.@new<obj_item_stock_parts_micro_laser>(locate(4, 3, 1));
            Dm.@new<obj_item_stock_parts_power_store_cell>(locate(4, 3, 1));
            Dm.@new<obj_item_assembly_mousetrap>(locate(3, 3, 1));
            Dm.@new<obj_item_screwdriver>(locate(3, 4, 1));
            Dm.@new<obj_item_wrench>(locate(3, 4, 1));
        });
        var pipe = Hold<obj_item_pipe_quaternary>(r, bob);
        Click(r, bob, stock);
        r.Step(10 * Second + Second);
        var guns = r.In(() => Dm.each_cast<atom>(range(1, bob)).OfType<obj_item_gun_energy_disabler_smoothbore>().ToList());
        Assert.Single(guns);
        Assert.True(r.In(() => QDELETED(stock)), "the stock became the grip");
        Assert.True(r.In(() => QDELETED(pipe)), "the pipe went into the gun");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheReflexHammerTapsABuckledKnee()
    {
        var (r, feed, bob) = Room(19302);
        var hammer = Hold<obj_item_reflexhammer>(r, bob);
        r.In(() =>
        {
            Assert.Equal("reflex_hammer", hammer.icon_state);
            Assert.Equal(1f, Dm.num(hammer.force));
        });
        var dummy = r.Dummy(4, 5);
        r.In(() =>
        {
            var chair = Dm.@new<obj_structure_chair>(locate(4, 5, 1));
            Waiting.NoSleep(chair.buckle_mob(dummy, force: TRUE));
            bob.zone_selected = BODY_ZONE_L_LEG;
        });
        float brute = r.In(() => Dm.num(dummy.get_brute_loss()));
        r.Step(Second);
        r.Command(() => ClientSeam.Click(bob.client, dummy, "icon-x=16;icon-y=16;right=1;button=right"));
        r.Step(4);
        Assert.True(feed.Any("gently taps"));
        Assert.True(feed.Any("leg kicks out sharply"));
        r.In(() => Assert.Equal(brute, Dm.num(dummy.get_brute_loss())));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheJawsOfRecoveryAlertBothSecurityAndMedicalWhenTheyForceADoor()
    {
        var (r, feed, bob) = Room(19303);
        var jaws = Hold<obj_item_crowbar_power_paramedic>(r, bob);
        var door = Place<obj_machinery_door_airlock>(r, 5, 4);
        r.In(() =>
        {
            var announcer = Dm.@new<obj_machinery_announcement_system>(locate(2, 2, 1));
            // the toy room has no telecomms: the announcer falls back to a mundane broadcast that station radios hear
            announcer.radio.subspace_transmission = FALSE;
            foreach (object freq in new object[] { FREQ_SECURITY, FREQ_MEDICAL })
            {
                var radio = Dm.@new<obj_item_radio>(locate(4, 4, 1));
                radio.set_frequency(freq);
                radio.set_listening(TRUE);
            }
        });
        r.Step(Second);
        r.In(() => Waiting.NoSleep(jaws.sound_the_alarms(bob, door)));
        r.Step(3 * Second);
        string who = r.In(() => Dm.str(bob.name));
        Assert.True(feed.Any(Dm.text("SECURITY ALERT: [] has forced open a door at Test Room using jaws of recovery.", who)), "the security channel's line");
        Assert.True(feed.Any(Dm.text("MEDICAL ALERT: [] has forced open a door at Test Room using jaws of recovery.", who)), "the medical channel's line");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AHeldBeeDiesWithItsHolder()
    {
        var (r, _, bob) = Room(19304);
        var bee = r.In(() => Dm.@new<mob_living_basic_bee>(locate(5, 4, 1)));
        var holder = r.In(() => Dm.@new<obj_item_mob_holder_destructible>(locate(4, 4, 1), bee));
        r.Step(2);
        r.In(() => Assert.Same(holder, bee.loc));
        r.In(() => qdel(holder));
        r.Step(2);
        Assert.True(r.In(() => QDELETED(bee)), "the held bee is deleted with its holder");
        // tg's own qdel loop, kept: deleting the bee calls the holder's on_mob_deleted, which qdels the holder already in its Destroy
        Assert.All(r.Room.RuntimeText, t => Assert.Contains("destroy proc was called multiple times", t, StringComparison.Ordinal));
    }

    [Fact]
    public void TheSecondLawyerOfTheRoundJoinsInThePurpleSuit()
    {
        var (r, _, _) = Room(19310);
        var first = r.Dummy(5, 4);
        var second = r.Dummy(6, 4);
        r.In(() => Waiting.NoSleep(first.equipOutfit(typeof(datum_outfit_job_lawyer))));
        r.In(() => Waiting.NoSleep(second.equipOutfit(typeof(datum_outfit_job_lawyer))));
        r.In(() =>
        {
            Assert.IsNotType<obj_item_clothing_under_rank_civilian_lawyer_purpsuit>(first.w_uniform);
            Assert.IsType<obj_item_clothing_under_rank_civilian_lawyer_purpsuit>(second.w_uniform);
            Assert.IsType<obj_item_clothing_suit_toggle_lawyer_purple>(second.wear_suit);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void OnGarbageDayTheJanitorStartsWithARevolverAndASpeedloader()
    {
        var (r, _, _) = Room(19311);
        var plain = r.Dummy(5, 4);
        r.In(() => Waiting.NoSleep(plain.equipOutfit(typeof(datum_outfit_job_janitor))));
        r.In(() => Assert.Null(Dm.locate<obj_item_gun_ballistic_revolver>(plain.get_all_contents() as DmList)));
        r.In(() =>
        {
            ((datum_config_entry)config.entries_by_type[typeof(datum_config_entry_flag_allow_holidays)]).config_entry_value = TRUE;
            GLOB.holidays = Dm.list(Dm.kv(GARBAGEDAY, TRUE));
        });
        var janitor = r.Dummy(6, 4);
        r.In(() => Waiting.NoSleep(janitor.equipOutfit(typeof(datum_outfit_job_janitor))));
        r.In(() =>
        {
            Assert.NotNull(Dm.locate<obj_item_gun_ballistic_revolver>(janitor.get_all_contents() as DmList));
            Assert.IsType<obj_item_ammo_box_speedloader_c357>(janitor.r_store);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void OneScientistInTwoHundredAndFiftyGetsTheHorribleTieAndTheConsistentOutfitNever()
    {
        var (r, _, _) = Room(19312);
        int ties = r.In(() =>
        {
            r.World.Rng.Reseed(19312, 1);
            int n = 0;
            for (int i = 0; i < 5000; i++)
            {
                var outfit = Dm.@new<datum_outfit_job_scientist>();
                outfit.try_giving_horrible_tie();
                if (outfit.neck == typeof(obj_item_clothing_neck_tie_horrible))
                    n++;
            }
            return n;
        });
        Assert.InRange(ties, 5, 45); // prob(0.4) of 5000: 20 expected
        r.In(() =>
        {
            for (int i = 0; i < 1000; i++)
            {
                var outfit = Dm.@new<datum_outfit_job_scientist_consistent>();
                outfit.try_giving_horrible_tie();
                Assert.NotEqual(typeof(obj_item_clothing_neck_tie_horrible), outfit.neck);
            }
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCombatMinerStartsWithAPlatedExplorerSuitAndABayonetAndALightOnTheAccelerator()
    {
        var (r, _, _) = Room(19313);
        var miner = r.Dummy(5, 4);
        r.In(() => Waiting.NoSleep(miner.equipOutfit(typeof(datum_outfit_job_miner_equipped_combat))));
        r.In(() =>
        {
            DmList contents = miner.get_all_contents() as DmList;
            var suit = Dm.locate<obj_item_clothing_suit_hooded_explorer>(contents);
            Assert.NotNull(suit);
            var plates = suit.GetComponent(typeof(datum_component_armor_plate)) as datum_component_armor_plate;
            Assert.Equal(3f, Dm.num(plates.amount));
            var hoodPlates = suit.hood.GetComponent(typeof(datum_component_armor_plate)) as datum_component_armor_plate;
            Assert.Equal(3f, Dm.num(hoodPlates.amount));
            var accelerator = Dm.locate<obj_item_gun_energy_recharge_kinetic_accelerator>(contents);
            Assert.NotNull(accelerator);
            Assert.IsType<obj_item_knife_combat_survival>(((datum_component_bayonet_attachable)accelerator.GetComponent(typeof(datum_component_bayonet_attachable))).bayonet);
            Assert.NotNull(((datum_component_seclite_attachable)accelerator.GetComponent(typeof(datum_component_seclite_attachable))).light);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheAnnouncementSystemMakesAnEntryOfEveryAnnouncementType()
    {
        var (r, _, _) = Room(19305);
        r.In(() =>
        {
            var announcer = Dm.@new<obj_machinery_announcement_system>(locate(2, 2, 1));
            var made = Dm.each<datum_aas_config_entry>(announcer.config_entries).Select(e => e.GetType()).ToHashSet();
            // the entries tg's departments announce through: the arrivals shuttle, the gulag, the requests console, the bounty cube,
            // Orion Trail, the brig cell, the bitrunning server, cargo, the lost crew, the labour stacker, department orders, the
            // turbine and the vendors' age check
            foreach (Type entry in new[]
            {
                typeof(datum_aas_config_entry_arrivals_broken), typeof(datum_aas_config_entry_gulag_produce),
                typeof(datum_aas_config_entry_rc_new_message), typeof(datum_aas_config_entry_bounty_cube_created),
                typeof(datum_aas_config_entry_bounty_cube_unsent), typeof(datum_aas_config_entry_orion_violent_behavior_alert),
                typeof(datum_aas_config_entry_brig_cell_release_announcement), typeof(datum_aas_config_entry_bitrunning_QS_ready_announcement),
                typeof(datum_aas_config_entry_cargo_orders_announcement), typeof(datum_aas_config_entry_medical_lost_crew_reward),
                typeof(datum_aas_config_entry_security_labor_stacker), typeof(datum_aas_config_entry_department_orders),
                typeof(datum_aas_config_entry_department_orders_cargo), typeof(datum_aas_config_entry_engineering_turbine_failure),
                typeof(datum_aas_config_entry_vendomat_age_control),
            })
                Assert.Contains(entry, made);
            // and every other announcement type tg declares
            var all = typeof(datum_aas_config_entry).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(datum_aas_config_entry)));
            Assert.Empty(all.Except(made));
        });
        r.AssertNoRuntimes();
    }
}
