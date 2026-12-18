using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Syndicate;

/// <summary>
/// The spy (modules/antagonists/spy/): the uplink hidden in a pen, PDA or headset, the backup action when there is none, the bounty
/// handler's reward pools, a bounty scanned with the uplink and rewarded, the round-end report, the roundstart ruleset, and the
/// cycler shotgun of the rewards.
/// </summary>
public class SpyTests
{
    private const int Y = 4;
    private const int Second = 20;

    private static void AsUsr(AudioRoom r, mob user, Action body) => r.In(() =>
    {
        mob caller = usr;
        usr = user;
        try { body(); }
        finally { usr = caller; }
    });

    [Fact]
    public void The_spy_and_its_pieces_are_live()
    {
        foreach (Type type in new[]
        {
            typeof(datum_antagonist_spy), typeof(datum_action_backup_uplink), typeof(datum_component_spy_uplink), typeof(datum_spy_bounty_handler),
            typeof(datum_spy_bounty_objective_item_random_easy), typeof(datum_spy_bounty_objective_item_random_medium), typeof(datum_spy_bounty_objective_item_random_hard),
            typeof(datum_spy_bounty_machine_random_easy), typeof(datum_spy_bounty_machine_random_medium), typeof(datum_spy_bounty_machine_random_hard),
            typeof(datum_spy_bounty_machine_random_hard_ai_sat_teleporter), typeof(datum_spy_bounty_machine_engineering_emitter),
            typeof(datum_spy_bounty_targets_person_some_item_id), typeof(datum_spy_bounty_targets_person_some_item_pda),
            typeof(datum_spy_bounty_targets_person_some_item_heirloom), typeof(datum_spy_bounty_targets_person_some_item_limb_or_organ),
            typeof(datum_spy_bounty_some_bot_beepsky), typeof(datum_spy_bounty_some_bot_ofitser), typeof(datum_spy_bounty_some_bot_armsky),
            typeof(datum_spy_bounty_some_bot_pingsky), typeof(datum_spy_bounty_some_bot_scrubs),
            typeof(obj_item_gun_ballistic_shotgun_automatic_dual_tube), typeof(obj_item_gun_ballistic_shotgun_automatic_dual_tube_bounty),
            typeof(obj_item_gun_ballistic_shotgun_automatic_dual_tube_deadly), typeof(datum_dynamic_ruleset_roundstart_spies),
        })
            Assert.False(Attribute.IsDefined(type, typeof(DmInertAttribute), inherit: false), type.Name + " is inert");
    }

    [Fact]
    public void A_new_spy_gets_an_uplink_in_their_pen_the_objectives_and_the_bounty_handler()
    {
        var r = new AudioRoom(9, 9, seed: 19510);
        var spy = r.Join(3, Y, "Spy");
        var pen = r.In(() => Dm.@new<obj_item_pen>(spy.loc));
        r.In(() => Waiting.NoSleep(spy.put_in_hands(pen)));
        var datum = r.In(() => Waiting.NoSleep(spy.mind.add_antag_datum(typeof(datum_antagonist_spy))) as datum_antagonist_spy);
        r.Step(2);

        var uplink = r.In(() => pen.GetComponent(typeof(datum_component_spy_uplink)) as datum_component_spy_uplink);
        Assert.NotNull(uplink);
        Assert.Same(uplink, r.In(() => datum.uplink_weakref.resolve()));
        Assert.Equal("a pen", r.In(() => datum.uplink_location as string));
        int objectives = r.In(() => (int)Dm.num(datum.objectives.len));
        Assert.InRange(objectives, 2, 6);
        // one to three custom missions, then an escape, martyr, hijack or exile one
        Assert.IsType<datum_objective_custom>(r.In(() => datum.objectives[1]));
        Assert.True(r.In(() => Dm.truthy(IS_SPY(spy))));
        // the static handler rolled its first pool and waits for the next refresh
        var handler = r.In(() => datum_component_spy_uplink.handler);
        Assert.NotNull(handler);
        Assert.Equal(1f, r.In(() => handler.num_refreshes));
        Assert.True(r.In(() => Dm.num(timeleft(handler.refresh_timer))) > 0);
        Assert.NotEmpty(r.Sounds.Of(spy, "sound/music/antag/spy.ogg"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Without_a_host_the_spy_gets_the_backup_action_and_makes_an_uplink_of_a_held_pen()
    {
        var r = new AudioRoom(9, 9, seed: 19511);
        var spy = r.Join(3, Y, "Spy");
        var datum = r.In(() => Waiting.NoSleep(spy.mind.add_antag_datum(typeof(datum_antagonist_spy))) as datum_antagonist_spy);
        r.Step(2);
        Assert.Equal(0f, r.In(() => datum.uplink_created));
        var action = r.In(() => Dm.each_cast<datum_action>(spy.actions).OfType<datum_action_backup_uplink>().SingleOrDefault());
        Assert.NotNull(action);

        // a held thing that is no PDA, pen or radio will not do
        var crowbar = r.In(() => Dm.@new<obj_item_crowbar>(spy.loc));
        r.In(() => Waiting.NoSleep(spy.put_in_hands(crowbar)));
        AsUsr(r, spy, () => Waiting.NoSleep(action.Trigger(spy)));
        Assert.Null(r.In(() => crowbar.GetComponent(typeof(datum_component_spy_uplink))));
        Assert.False(r.In(() => QDELETED(action)));

        var pen = r.In(() => Dm.@new<obj_item_pen>(spy.loc));
        r.In(() => Waiting.NoSleep(spy.dropItemToGround(crowbar)));
        r.In(() => Waiting.NoSleep(spy.put_in_hands(pen)));
        AsUsr(r, spy, () => Waiting.NoSleep(action.Trigger(spy)));
        Assert.NotNull(r.In(() => pen.GetComponent(typeof(datum_component_spy_uplink))));
        Assert.Equal(1f, r.In(() => datum.uplink_created));
        Assert.True(r.In(() => QDELETED(action)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_reward_pools_hold_the_spy_entries_by_cost()
    {
        var r = new AudioRoom(9, 9, seed: 19512);
        var handler = r.In(() => Waiting.NoSleep(Dm.new_async<datum_spy_bounty_handler>()));
        DmList Pool(string difficulty) => r.In(() => handler.possible_uplink_items[difficulty] as DmList);
        datum_uplink_item Entry(Type type) => r.In(() => SStraitor.uplink_items_by_type[type] as datum_uplink_item);

        // 1 TC: easy only; 12 TC (the cycler shotgun): medium; the katana costs a double-bladed sword's 13: medium and hard
        Assert.True(r.In(() => Dm.@in(Entry(typeof(datum_uplink_item_spy_unique_megaphone)), Pool(SPY_DIFFICULTY_EASY))));
        Assert.False(r.In(() => Dm.@in(Entry(typeof(datum_uplink_item_spy_unique_megaphone)), Pool(SPY_DIFFICULTY_MEDIUM))));
        Assert.True(r.In(() => Dm.@in(Entry(typeof(datum_uplink_item_spy_unique_cycler_shotgun)), Pool(SPY_DIFFICULTY_MEDIUM))));
        Assert.False(r.In(() => Dm.@in(Entry(typeof(datum_uplink_item_spy_unique_cycler_shotgun)), Pool(SPY_DIFFICULTY_HARD))));
        Assert.True(r.In(() => Dm.@in(Entry(typeof(datum_uplink_item_spy_unique_katana)), Pool(SPY_DIFFICULTY_HARD))));
        // the shotgun's ammo stays in the pool (acquiring a shotgun is not difficult); a traitor's own entry is never a reward
        Assert.True(r.In(() => Dm.@in(Entry(typeof(datum_uplink_item_spy_unique_shotgun_ammo)), Pool(SPY_DIFFICULTY_EASY))));
        Assert.All(new[] { SPY_DIFFICULTY_EASY, SPY_DIFFICULTY_MEDIUM, SPY_DIFFICULTY_HARD }, difficulty =>
            Assert.All(r.In(() => Dm.each_cast<datum_uplink_item>(Pool(difficulty)).ToList()), item =>
                Assert.True(Dm.truthy(Dm.bitand(item.purchasable_from, UPLINK_SPY)), item.GetType().Name)));
        // the first refresh gives no hard bounty: the handler converts them to medium ones
        Assert.Equal(1f, r.In(() => handler.num_refreshes));
        Assert.Equal(0, r.In(() => (int)Dm.num((handler.bounties[SPY_DIFFICULTY_HARD] as DmList).len)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_bounty_target_scanned_with_the_uplink_is_taken_and_the_reward_given()
    {
        var r = new AudioRoom(9, 9, seed: 19513);
        var spy = r.Join(3, Y, "Spy");
        var pen = r.In(() => Dm.@new<obj_item_pen>(spy.loc));
        r.In(() => Waiting.NoSleep(spy.put_in_hands(pen)));
        var datum = r.In(() => Waiting.NoSleep(spy.mind.add_antag_datum(typeof(datum_antagonist_spy))) as datum_antagonist_spy);
        r.Step(2);
        var handler = r.In(() => datum_component_spy_uplink.handler);

        // a steal bounty for the bike horn on the next tile, rewarding a megaphone
        var bounty = r.In(() =>
        {
            var made = Waiting.NoSleep(Dm.new_async<datum_spy_bounty_objective_item_random_easy>(handler));
            made.desired_item = Dm.@new<datum_objective_item>();
            made.name = "Bike Horn Theft";
            made.help = "Steal a silly bike horn! Honk!.";
            made.initalized = TRUE;
            made.reward_item = SStraitor.uplink_items_by_type[typeof(datum_uplink_item_spy_unique_megaphone)] as datum_uplink_item;
            Dm.append_at(handler.bounties, SPY_DIFFICULTY_EASY, made);
            return made;
        });
        var horn = r.In(() => Dm.@new<obj_item_bikehorn>(locate(4, Y, 1)));

        // the uplink's window lists it
        var data = r.In(() => Waiting.NoSleep((pen.GetComponent(typeof(datum_component_spy_uplink)) as datum_component_spy_uplink).ui_data(spy)) as DmList);
        Assert.Contains(r.In(() => Dm.each_cast<DmList>(data["bounties"] as DmList).Select(b => b["name"] as string).ToList()), n => n == "Bike Horn Theft");

        // right-clicking the horn with the uplink starts the scan: a hologram of the horn and a holoray from the spy
        object result = r.In(() => pen._SendSignal(COMSIG_ITEM_INTERACTING_WITH_ATOM_SECONDARY, Dm.list(pen, spy, horn, null)));
        Assert.Equal(COMPONENT_CANCEL_ATTACK_CHAIN, Dm.num(result));
        r.Step(5);
        Assert.NotNull(r.In(() => Dm.locate_type(typeof(obj_effect_scan_effect), locate(4, Y, 1))));
        Assert.NotNull(r.In(() => Dm.locate_type(typeof(obj_effect_scan_effect_cone), locate(3, Y, 1))));
        Assert.NotEmpty(r.Sounds.Of(spy, "sound/items/pshoom/pshoom.ogg"));
        Assert.Equal(0f, r.In(() => bounty.claimed));

        // two seconds later the horn is taken and the megaphone is in the spy's hands
        r.Step(Second * 3);
        Assert.Equal(1f, r.In(() => bounty.claimed));
        Assert.Equal(1f, r.In(() => datum.bounties_claimed));
        Assert.Equal(new object[] { "Megaphone" }, r.In(() => Dm.each(datum.all_loot).ToArray()));
        Assert.NotNull(r.In(() => Dm.each_cast<obj_item>(spy.held_items).OfType<obj_item_megaphone>().FirstOrDefault()));
        Assert.True(r.In(() => QDELETED(horn) || horn.loc == null));
        Assert.Null(r.In(() => Dm.locate_type(typeof(obj_effect_scan_effect), locate(4, Y, 1))));
        Assert.NotEmpty(r.Sounds.Of(spy, "sound/machines/wewewew.ogg"));
        Assert.True(r.In(() => Dm.truthy(handler.claimed_bounties_from_last_pool[typeof(obj_item_bikehorn)])));

        // a claimed bounty is not claimed twice
        var horn2 = r.In(() => Dm.@new<obj_item_bikehorn>(locate(4, Y, 1)));
        r.In(() => pen._SendSignal(COMSIG_ITEM_INTERACTING_WITH_ATOM_SECONDARY, Dm.list(pen, spy, horn2, null)));
        r.Step(Second * 3);
        Assert.False(r.In(() => QDELETED(horn2)));
        Assert.Equal(1f, r.In(() => datum.bounties_claimed));

        // the round-end report counts it and names the reward (the random objectives are dropped first: the exile one asks the
        // station's z-level traits, which this room has none of)
        r.In(() => { datum.objectives = Dm.list(); return true; });
        string report = r.In(() => datum.roundend_report() as string);
        Assert.Contains("They completed <b>1</b> bounties.", report);
        Assert.Contains("They received the following rewards: Megaphone", report);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_spies_ruleset_makes_a_spy_with_tgs_weights()
    {
        var r = new AudioRoom(9, 9, seed: 19514);
        var spy = r.Join(3, Y, "Spy");
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_roundstart_spies>(SSdynamic.get_config()));
        Assert.Equal(10f, r.In(() => Dm.num(ruleset.min_pop)));
        Assert.Equal(ROLE_SPY, r.In(() => ruleset.pref_flag as string));
        r.In(() => Waiting.NoSleep(ruleset.assign_role(spy.mind)));
        r.Step(2);
        Assert.True(r.In(() => Dm.truthy(IS_SPY(spy))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_cycler_shotgun_switches_its_tubes_and_pumps()
    {
        var r = new AudioRoom(9, 9, seed: 19515);
        var user = r.Join(3, Y, "Gunner");
        var gun = r.In(() => Dm.@new<obj_item_gun_ballistic_shotgun_automatic_dual_tube_deadly>(user.loc));
        r.In(() => Waiting.NoSleep(user.put_in_hands(gun)));
        Assert.IsType<obj_item_ammo_box_magazine_internal_shot_tube_buckshot>(r.In(() => gun.magazine));
        Assert.IsType<obj_item_ammo_box_magazine_internal_shot_tube_slug>(r.In(() => gun.alternate_magazine));

        // a round is chambered: use in hand switches to tube B
        Assert.NotNull(r.In(() => gun.chambered));
        r.In(() => Waiting.NoSleep(gun.attack_self(user)));
        Assert.IsType<obj_item_ammo_box_magazine_internal_shot_tube_slug>(r.In(() => gun.magazine));
        Assert.Equal(1f, r.In(() => gun.toggled));
        r.In(() => Waiting.NoSleep(gun.attack_self(user)));
        Assert.IsType<obj_item_ammo_box_magazine_internal_shot_tube_buckshot>(r.In(() => gun.magazine));
        Assert.Equal(0f, r.In(() => gun.toggled));
        r.AssertNoRuntimes();
    }
}
