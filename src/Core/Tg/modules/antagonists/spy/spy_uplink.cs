// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/spy/spy_uplink.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the spy uplink, a component on the spy's PDA, pen or headset: used in hand it opens the SpyUplink window (the
// bounties, their rewards and the time to the next refresh); right-clicked on a bounty's target it scans it (a hologram of the
// target and a blue holoray cone from the spy) and, after the bounty's time, takes it and gives the reward. The scan effects'
// var blocks are generated (D111).

/**
 * ## Spy uplink
 *
 * Applied to items similar to traitor uplinks.
 *
 * Used for spies to complete bounties.
 */
// tg: code/modules/antagonists/spy/spy_uplink.dm:8
public partial class datum_component_spy_uplink : datum_component
{
    /// The handler which manages all bounties across all spies.
    // tg: code/modules/antagonists/spy/spy_uplink.dm:12  var/static/datum/spy_bounty_handler/handler
    public static ref datum_spy_bounty_handler handler => ref TgState.Current.datum_component_spy_uplink__handler;

    // tg: code/modules/antagonists/spy/spy_uplink.dm:14
    [DmParams("spy")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        datum_antagonist_spy spy = Dm.arg(__extra, 0) as datum_antagonist_spy;
        if (!isitem(parent))
            return COMPONENT_INCOMPATIBLE;

        spy_ref = WEAKREF(spy) as datum_weakref;

        if (handler == null)
        {
            datum_spy_bounty_handler made = await Dm.new_async<datum_spy_bounty_handler>();
            handler = made;
        }
        return null;
    }

    // tg: code/modules/antagonists/spy/spy_uplink.dm:23
    public override async DmTask RegisterWithParent()
    {
        RegisterSignal(parent, COMSIG_ATOM_EXAMINE, nameof(on_examine));
        RegisterSignal(parent, COMSIG_ITEM_ATTACK_SELF, nameof(on_attack_self));
        RegisterSignal(parent, COMSIG_ITEM_INTERACTING_WITH_ATOM_SECONDARY, nameof(on_item_atom_interaction));
        RegisterSignal(parent, COMSIG_TABLET_CHECK_DETONATE, nameof(block_pda_bombs));
    }

    // tg: code/modules/antagonists/spy/spy_uplink.dm:29
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        UnregisterSignal(parent, Dm.list(
            COMSIG_ATOM_EXAMINE,
            COMSIG_ITEM_ATTACK_SELF,
            COMSIG_ITEM_INTERACTING_WITH_ATOM_SECONDARY,
            COMSIG_TABLET_CHECK_DETONATE));
    }

    /// Checks that the passed mob is the owner of this uplink.
    // tg: code/modules/antagonists/spy/spy_uplink.dm:38
    public virtual object is_our_spy(mob whoever = null)
    {
        datum_antagonist_spy spy_datum = spy_ref?.resolve() as datum_antagonist_spy;
        return Dm.eq(spy_datum?.owner.current, whoever) ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/spy/spy_uplink.dm:42
    [SignalHandler]
    public virtual void on_examine(datum source = null, mob user = null, DmList examine_list = null)
    {
        if (!Dm.truthy(is_our_spy(user)))
            return;
        Dm.append(ref examine_list, span_notice(I18n.T("You recognize this as your <i>spy uplink</i>.")));
        Dm.append(ref examine_list, span_notice(I18n.T("- [] to view your bounty list.", EXAMINE_HINT(I18n.T("Use it in hand")))));
        Dm.append(ref examine_list, span_notice(I18n.T("- [] with it on a bounty target to claim it.", EXAMINE_HINT(I18n.T("Right click")))));
    }

    // tg: code/modules/antagonists/spy/spy_uplink.dm:51
    [SignalHandler]
    public virtual object block_pda_bombs(datum source = null)
    {
        return COMPONENT_TABLET_NO_DETONATE;
    }

    // tg: code/modules/antagonists/spy/spy_uplink.dm:56
    [SignalHandler]
    public virtual object on_attack_self(datum source = null, mob user = null)
    {
        if (Dm.truthy(IS_SPY(user)))
            Waiting.Detach(ui_interact(user)); // INVOKE_ASYNC(src, TYPE_PROC_REF(/datum, ui_interact), user)
        return NONE;
    }

    // tg: code/modules/antagonists/spy/spy_uplink.dm:63
    [SignalHandler]
    public virtual object on_item_atom_interaction(datum source = null, mob_living user = null, atom target = null, DmList modifiers = null)
    {
        if (!ismovable(target))
            return NONE;
        if (!Dm.truthy(IS_SPY(user)))
            return NONE;
        if (HAS_TRAIT(target, TRAIT_COMBAT_MODE_SKIP_INTERACTION) && Dm.truthy(user.combat_mode)) // SHOULD_SKIP_INTERACTION (__DEFINES/tools.dm:62), inline
            return NONE;
        if (!Dm.truthy(try_steal(target as atom_movable, user)))
            return NONE;
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    /// Checks if the passed atom is something that can be stolen according to one of the active bounties.
    /// If so, starts the stealing process.
    // tg: code/modules/antagonists/spy/spy_uplink.dm:78
    public virtual object try_steal(atom_movable stealing = null, mob_living spy = null)
    {
        foreach (datum_spy_bounty bounty in Dm.each_cast<datum_spy_bounty>(handler.get_all_bounties()))
        {
            if (!Dm.truthy(bounty.can_claim(spy)))
                continue;
            if (!Dm.truthy(bounty.is_stealable(stealing)))
                continue;
            if (Dm.truthy(bounty.claimed))
            {
                stealing.balloon_alert(spy, I18n.T("bounty already claimed!"));
                return TRUE;
            }
            if (Dm.truthy(DOING_INTERACTION(spy, REF(this))))
            {
                spy.balloon_alert(spy, I18n.T("already scanning!")); // Only shown if they're trying to scan two valid targets
                return TRUE;
            }
            stealing.SEND_SIGNAL(COMSIG_MOVABLE_SPY_STEALING, Dm.list(stealing, spy, bounty));
            Waiting.Detach(start_stealing(stealing, spy, bounty)); // INVOKE_ASYNC
            return TRUE;
        }

        return FALSE;
    }

    /// Wraps the stealing process in a scanning effect.
    // tg: code/modules/antagonists/spy/spy_uplink.dm:97
    public virtual async DmTask<object> start_stealing(atom_movable stealing = null, mob_living spy = null, datum_spy_bounty bounty = null)
    {
        object dot = null;
        if (!isturf(stealing.loc) && stealing.loc != spy)
        {
            to_chat(spy, span_warning(I18n.T("Your uplink blinks red: [] cannot be extracted from there.", stealing)));
            return FALSE;
        }

        log_combat(spy, stealing, "started stealing", parent, "(spy bounty)");
        playsound(stealing, Dm.resource("sound/items/pshoom/pshoom.ogg"), 33, vary: TRUE, extrarange: SILENCED_SOUND_EXTRARANGE, frequency: 0.33f, ignore_walls: FALSE);

        obj_effect_scan_effect active_scan_effect = Dm.@new<obj_effect_scan_effect>(stealing.loc);
        active_scan_effect.appearance = stealing.appearance;
        active_scan_effect.dir = stealing.dir;
        active_scan_effect.makeHologram();
        SET_PLANE_EXPLICIT(active_scan_effect, Dm.num(stealing.plane), stealing);
        active_scan_effect.layer = Dm.num(stealing.layer) + 0.1f;

        obj_effect_scan_effect_cone active_scan_cone = null;
        if (isturf(stealing.loc) && isturf(spy.loc)) // Cone doesn't make sense if its being held or something
        {
            active_scan_cone = Dm.@new<obj_effect_scan_effect_cone>(spy.loc);
            float angle = round(Dm.num(get_angle(spy, stealing)), 10);
            if (angle > 180 && angle < 360)
                active_scan_cone.pixel_w -= 16;
            else if (angle < 180 && angle > 0)
                active_scan_cone.pixel_w += 16;
            if (angle > 90 && angle < 270)
                active_scan_cone.pixel_z -= 16;
            else if (angle < 90 || angle > 270)
                active_scan_cone.pixel_z += 16;
            active_scan_cone.transform = Dm.@new<matrix>(active_scan_cone.transform).Turn(angle);
            active_scan_cone.alpha = 0;
            animate(active_scan_cone, Dm.named("time", 0.5f * SECONDS), Dm.named("alpha", Dm.initial(active_scan_cone, (obj_effect_scan_effect_cone p) => p.alpha)));
        }

        dot = await steal_process(stealing, spy, bounty);
        qdel(active_scan_effect);
        qdel(active_scan_cone);
        return dot;
    }

    /// Attempts to steal the passed atom in accordance with the passed bounty.
    /// If successful, proceeds to complete the bounty.
    // tg: code/modules/antagonists/spy/spy_uplink.dm:135
    public virtual async DmTask<object> steal_process(atom_movable stealing = null, mob_living spy = null, datum_spy_bounty bounty = null)
    {
        spy.visible_message(
            span_warning(I18n.T("[] starts scanning [] with a strange device...", spy, stealing)),
            span_notice(I18n.T("You start scanning [], preparing it for extraction.", stealing)));

        if (!Dm.truthy(await do_after(spy, bounty.theft_time, stealing, interaction_key: REF(this), cog_icon: null)))
            return FALSE;
        if (Dm.truthy(bounty.claimed))
        {
            to_chat(spy, span_warning(I18n.T("Your uplink blinks red: The bounty for [] has been claimed by another spy!", stealing)));
            return FALSE;
        }
        if (Dm.truthy(spy.is_holding(stealing as obj_item)) && !Dm.truthy(await spy.dropItemToGround(stealing as obj_item)))
        {
            to_chat(spy, span_warning(I18n.T("Your uplink blinks red: [] seems stuck to your hand!", stealing)));
            return FALSE;
        }

        object bounty_key = bounty.get_dupe_protection_key(stealing);
        // record that we've claimed this type of bounty
        Dm.append_at(handler.all_claimed_bounty_types, bounty_key, 1);
        handler.claimed_bounties_from_last_pool[bounty_key] = TRUE;
        // clear up the bounty itself
        await bounty.clean_up_stolen_item(stealing, spy);
        bounty.claimed = TRUE;
        // adds child items to the bounty pool, ie ammo for a newly acquired gun
        foreach (object child_item_type in Dm.each(bounty.reward_item.relevant_child_items))
            handler.try_add_to_loot_pool(SStraitor.uplink_items_by_type[child_item_type] as datum_uplink_item);
        // and finally, spawn the reward
        atom_movable reward = await bounty.reward_item.spawn_item_for_generic_use(spy) as atom_movable;
        if (isitem(reward))
            await spy.put_in_hands(reward as obj_item);

        to_chat(spy, span_notice(I18n.T("Bounty complete! You have been rewarded with \\a [].[]", reward,
            reward.loc == spy ? "" : I18n.T(" <i>Find it at your feet.</i>"))));

        playsound(parent as atom, Dm.resource("sound/machines/wewewew.ogg"), 50, TRUE, SHORT_RANGE_SOUND_EXTRARANGE);

        log_combat(spy, stealing, "stole", parent, "(spy bounty)");
        log_spy(Dm.text("[] completed the bounty [] of difficulty [] by stealing [] for \\a [].", key_name(spy), bounty.name, bounty.difficulty, stealing, reward));
        SSblackbox.record_feedback("nested tally", "spy_bounty", 1, Dm.list(Dm.text("[]", stealing.GetType()), Dm.text("[]", bounty.GetType()), Dm.text("[]", bounty.difficulty), Dm.text("[]", bounty.reward_item.GetType())));

        datum_antagonist_spy spy_datum = spy_ref?.resolve() as datum_antagonist_spy;
        if (spy_datum != null)
        {
            // "When" TGUI roundend is finished, a list of all bounties complete and their rewards should be put in a collapsible,
            // otherwise it's just too much information to display cleanly. (That's why we're only displaying number and rewards)
            spy_datum.bounties_claimed += 1;
            Dm.append(ref spy_datum.all_loot, bounty.reward_item.name);
        }

        return TRUE;
    }

    // tg: code/modules/antagonists/spy/spy_uplink.dm:183
    public override async DmTask<object> ui_interact(mob user = null, datum_tgui ui = null, params object[] __extra)
    {
        ui = await SStgui.try_update_ui(user, this, ui) as datum_tgui;
        if (ui == null)
        {
            ui = Dm.@new<datum_tgui>(user, this, "SpyUplink");
            await ui.open();
        }
        return null;
    }

    // tg: code/modules/antagonists/spy/spy_uplink.dm:189
    public override async DmTask<object> ui_data(mob user = null)
    {
        DmList data = Dm.list();

        data["bounties"] = Dm.list();
        foreach (datum_spy_bounty bounty in Dm.each_cast<datum_spy_bounty>(handler.get_all_bounties()))
        {
            DmList bounties = data["bounties"] as DmList;
            UNTYPED_LIST_ADD(ref bounties, bounty.to_ui_data(user));
        }
        data["time_left"] = timeleft(handler.refresh_timer);

        return data;
    }

    // tg: code/modules/antagonists/spy/spy_uplink.dm:199
    public override async DmTask<object> ui_status(mob user = null, datum_ui_state state = null)
    {
        if (isobserver(user) && user.client?.holder != null)
            return UI_UPDATE;
        return await base.ui_status(user, state);
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/spy/spy_uplink.dm:12  /datum/component/spy_uplink's var/static/datum/spy_bounty_handler/handler
    internal datum_spy_bounty_handler datum_component_spy_uplink__handler;
}
