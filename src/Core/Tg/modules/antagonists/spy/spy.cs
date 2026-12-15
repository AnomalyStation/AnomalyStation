// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/spy/spy.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the spy, a roundstart antagonist who steals the bounties of a spy uplink hidden in their PDA, pen or headset
// (spy_uplink.cs) for Syndicate gear; their random objectives (custom missions from spy_objective.json, sometimes a protect or
// jailbreak one, an escape, martyr, hijack or exile one); the backup action that makes an uplink of a held PDA, pen or radio
// when none could be given; the admin commands; the round-end report and the preferences' preview. The var blocks are generated
// (D111).

// tg: code/modules/antagonists/spy/spy.dm:1
public partial class datum_antagonist_spy : datum_antagonist
{
    // tg: code/modules/antagonists/spy/spy.dm:27
    public override async DmTask on_gain()
    {
        if (!Dm.truthy(uplink_created))
            await auto_create_spy_uplink(owner.current as mob_living_carbon);
        if (Dm.truthy(spawn_with_objectives))
            await give_random_objectives();
        await base.on_gain();
        Dm.output_to(owner.current, Dm.sound("sound/music/antag/spy.ogg")); // SEND_SOUND (DIRECT_OUTPUT, rules 12)
    }

    // tg: code/modules/antagonists/spy/spy.dm:35
    public override async DmTask<object> ui_static_data(mob user = null)
    {
        DmList data = await base.ui_static_data(user) as DmList;
        data["uplink_location"] = uplink_location;
        return data;
    }

    // tg: code/modules/antagonists/spy/spy.dm:40
    public override object get_admin_commands()
    {
        DmList dot = base.get_admin_commands() as DmList;
        // I wanted to put this in check-antagonists but it's less conducive to that
        dot["See All Bounties (For all spies)"] = Dm.@new<datum_callback>(this, nameof(see_bounties));
        dot["Refresh Bounties (For all spies)"] = Dm.@new<datum_callback>(this, nameof(refresh_bounties));
        dot["Give Spy Uplink"] = Dm.@new<datum_callback>(this, nameof(admin_create_spy_uplink));
        dot["Bounty Handler VV"] = Dm.@new<datum_callback>(this, nameof(bounty_handler_vv));
        return dot;
    }

    // tg: code/modules/antagonists/spy/spy.dm:48
    public virtual async DmTask see_bounties()
    {
        if (!Dm.truthy(check_rights(Dm.bitor(R_ADMIN, R_DEBUG))))
            return;

        datum_component_spy_uplink uplink = uplink_weakref?.resolve() as datum_component_spy_uplink;
        if (uplink == null)
        {
            await tgui_alert(usr, I18n.T("No spy uplink!"), I18n.T("Mission Failed"));
            return;
        }

        await uplink.ui_interact(usr);
    }

    // tg: code/modules/antagonists/spy/spy.dm:59
    public virtual async DmTask refresh_bounties()
    {
        if (!Dm.truthy(check_rights(Dm.bitor(R_ADMIN, R_DEBUG))))
            return;

        datum_component_spy_uplink uplink = uplink_weakref?.resolve() as datum_component_spy_uplink;
        if (uplink == null)
        {
            await tgui_alert(usr, I18n.T("No spy uplink!"), I18n.T("Mission Failed"));
            return;
        }

        await datum_component_spy_uplink.handler.force_refresh();
        await tgui_alert(usr, I18n.T("Bounties refreshed."), I18n.T("Mission Success"));
    }

    // tg: code/modules/antagonists/spy/spy.dm:71
    public virtual async DmTask admin_create_spy_uplink()
    {
        if (!Dm.truthy(check_rights(Dm.bitor(R_ADMIN, R_DEBUG))))
            return;

        if (!Dm.truthy(await auto_create_spy_uplink(owner.current as mob_living_carbon, give_backup: FALSE)))
            await tgui_alert(usr, I18n.T("Failed to give [] a spy uplink - likely don't have a valid item to host it.", owner.current), I18n.T("Mission Failed"));
    }

    // tg: code/modules/antagonists/spy/spy.dm:78
    public virtual async DmTask bounty_handler_vv()
    {
        if (!Dm.truthy(check_rights(Dm.bitor(R_ADMIN, R_DEBUG))))
            return;

        datum_component_spy_uplink uplink = uplink_weakref?.resolve() as datum_component_spy_uplink;
        if (uplink == null)
        {
            await tgui_alert(usr, I18n.T("No spy uplink!"), I18n.T("Mission Failed"));
            return;
        }

        if (usr?.client != null)
            await usr.client.debug_variables(datum_component_spy_uplink.handler);
    }

    // tg: code/modules/antagonists/spy/spy.dm:89
    public virtual async DmTask<object> auto_create_spy_uplink(mob_living_carbon spy = null, float? give_backup = null)
    {
        give_backup ??= TRUE;
        if (!iscarbon(spy))
            return FALSE;

        object spy_uplink_loc = spy.client?.prefs?.read_preference(typeof(datum_preference_choiced_uplink_location));
        if (spy_uplink_loc == null || Dm.eq(spy_uplink_loc, UPLINK_IMPLANT))
            spy_uplink_loc = pick(UPLINK_PEN, UPLINK_PDA);

        obj_item spy_uplink = spy.get_uplink_location(spy_uplink_loc as string) as obj_item;
        if (spy_uplink == null || !Dm.truthy(await create_spy_uplink(spy, spy_uplink)))
        {
            if (Dm.truthy(give_backup))
            {
                datum_action_backup_uplink backup = await Dm.new_async<datum_action_backup_uplink>(this);
                await backup.Grant(spy);
                to_chat(spy, span_boldnotice(I18n.T("You were unable to be supplied with an uplink, so you have been given the ability to create one yourself.")));
            }
            return FALSE;
        }

        return TRUE;
    }

    // tg: code/modules/antagonists/spy/spy.dm:107
    public virtual async DmTask<object> create_spy_uplink(mob_living_carbon spy = null, obj_item spy_uplink = null)
    {
        datum_component_spy_uplink uplink = await spy_uplink.AddComponent(typeof(datum_component_spy_uplink), this) as datum_component_spy_uplink;
        if (uplink == null)
            return FALSE;

        uplink_weakref = WEAKREF(uplink) as datum_weakref;
        uplink_created = TRUE;

        if (spy_uplink is obj_item_modular_computer_pda)
            uplink_location = I18n.T("your PDA");

        else if (spy_uplink is obj_item_pen)
        {
            if (spy_uplink.loc is obj_item_modular_computer_pda)
                uplink_location = I18n.T("your PDA's pen");
            else
                uplink_location = I18n.T("a pen");
        }

        else if (spy_uplink is obj_item_radio)
            uplink_location = I18n.T("your radio headset");

        return TRUE;
    }

    // tg: code/modules/antagonists/spy/spy.dm:129
    public virtual async DmTask give_random_objectives()
    {
        float missions = rand(1, 3);
        for (float i = 1; i <= missions; i++)
        {
            datum_objective_custom your_mission = Dm.@new<datum_objective_custom>();
            your_mission.owner = owner;
            your_mission.explanation_text = Dm.str(pick_list_replacements(SPY_OBJECTIVE_FILE, "objective_body"));
            Dm.append(ref objectives, your_mission);
        }

        if ((Dm.num(objectives.len) < 3) && prob(25))
        {
            switch (rand(1, 4))
            {
                case 1:
                {
                    datum_objective_protect save_the_person = Dm.@new<datum_objective_protect>();
                    save_the_person.owner = owner;
                    await save_the_person.find_target();
                    save_the_person.no_failure = TRUE;
                    Dm.append(ref objectives, save_the_person);
                    break;
                }
                case 2:
                {
                    datum_objective_protect_nonhuman save_the_entity = Dm.@new<datum_objective_protect_nonhuman>();
                    save_the_entity.owner = owner;
                    await save_the_entity.find_target();
                    save_the_entity.no_failure = TRUE;
                    Dm.append(ref objectives, save_the_entity);
                    break;
                }
                case 3:
                {
                    datum_objective_jailbreak save_the_jailbird = Dm.@new<datum_objective_jailbreak>();
                    save_the_jailbird.owner = owner;
                    await save_the_jailbird.find_target();
                    save_the_jailbird.no_failure = TRUE;
                    Dm.append(ref objectives, save_the_jailbird);
                    break;
                }
                case 4:
                {
                    datum_objective_jailbreak_detain cage_the_jailbird = Dm.@new<datum_objective_jailbreak_detain>();
                    cage_the_jailbird.owner = owner;
                    await cage_the_jailbird.find_target();
                    cage_the_jailbird.no_failure = TRUE;
                    Dm.append(ref objectives, cage_the_jailbird);
                    break;
                }
            }
        }

        if (prob(10))
        {
            datum_objective_martyr leave_no_trace = Dm.@new<datum_objective_martyr>();
            leave_no_trace.owner = owner;
            Dm.append(ref objectives, leave_no_trace);
        }

        else if (prob(3)) //3% chance on 90% chance
        {
            datum_objective_hijack steal_the_shuttle = Dm.@new<datum_objective_hijack>();
            steal_the_shuttle.owner = owner;
            Dm.append(ref objectives, steal_the_shuttle);
        }

        else if (prob(10)) //10% chance on 87.3% chance
        {
            datum_objective_exile hit_the_bricks = Dm.@new<datum_objective_exile>();
            hit_the_bricks.owner = owner;
            Dm.append(ref objectives, hit_the_bricks);
        }

        else
        {
            datum_objective_escape gtfo = Dm.@new<datum_objective_escape>();
            gtfo.owner = owner;
            Dm.append(ref objectives, gtfo);
        }
    }

    // tg: code/modules/antagonists/spy/spy.dm:180
    public override object antag_panel_data()
    {
        return Dm.text("Bounties Claimed: []", bounties_claimed);
    }

    // tg: code/modules/antagonists/spy/spy.dm:183
    public override object roundend_report()
    {
        DmList report = Dm.list();
        Dm.append(ref report, printplayer(owner));
        Dm.append(ref report, I18n.T(" - They completed <b>[]</b> bounties.", bounties_claimed));
        if (bounties_claimed > 0)
            Dm.append(ref report, I18n.T(" - They received the following rewards: []", english_list(all_loot)));
        Dm.append(ref report, printobjectives(objectives));
        return report.Join("<br>");
    }

    // tg: code/modules/antagonists/spy/spy.dm:192
    public override async DmTask<object> get_preview_icon()
    {
        mob_living_carbon_human_dummy_consistent dummy = Dm.@new<mob_living_carbon_human_dummy_consistent>();
        dummy.set_haircolor(COLOR_SILVER, update: FALSE);
        dummy.set_hairstyle("CIA", update: FALSE);
        dummy.update_hair();
        object dummy_icon = await render_preview_outfit(preview_outfit, dummy);
        qdel(dummy);
        return finish_preview_icon(dummy_icon);
    }
}

// tg: code/modules/antagonists/spy/spy.dm:216
public partial class datum_action_backup_uplink : datum_action
{
    // tg: code/modules/antagonists/spy/spy.dm:224
    [DmParams("Target")]
    public override async DmTask New(params object[] __extra)
    {
        object Target = Dm.arg(__extra, 0);
        await base.New(__extra);
        if (Target is not datum_antagonist_spy)
        {
            stack_trace(Dm.text("[] created on invalid target []", GetType(), Target ?? "null"), "code/modules/antagonists/spy/spy.dm", 227);
            qdel(this);
        }
    }

    // tg: code/modules/antagonists/spy/spy.dm:230
    public override async DmTask<object> Trigger(mob clicker = null, object trigger_flags = null, params object[] __extra)
    {
        object dot = await base.Trigger(clicker, trigger_flags, __extra);
        if (!Dm.truthy(dot))
            return dot;

        mob_living spy = usr as mob_living;
        obj_item held_thing = spy.get_active_held_item() as obj_item;
        if (held_thing == null)
        {
            spy.balloon_alert(spy, I18n.T("you need to hold something!"));
            return dot;
        }

        if (!Dm.truthy(is_type_in_list(held_thing, valid_types)))
        {
            held_thing.balloon_alert(spy, I18n.T("invalid item!"));
            return dot;
        }

        datum_antagonist_spy spy_datum = target as datum_antagonist_spy;
        await spy_datum.create_spy_uplink(spy as mob_living_carbon, held_thing);
        held_thing.balloon_alert(spy, I18n.T("uplink created"));

        qdel(this);
        return dot;
    }
}
