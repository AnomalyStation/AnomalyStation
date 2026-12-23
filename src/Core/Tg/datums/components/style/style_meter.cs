// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/style/style_meter.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_components_style_style_meter;

namespace Anomaly.Core.Tg;

// The style meter attachment: put it on glasses, wear them, and the wearer gets the style component (the two screen objects are
// data only).
// tg: code/datums/components/style/style_meter.dm:2
public partial class obj_item_style_meter : obj_item
{
    // tg: code/datums/components/style/style_meter.dm:20
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        meter_appearance = (mutable_appearance)mutable_appearance(icon, icon_state);
        return dot;
    }

    // tg: code/datums/components/style/style_meter.dm:24
    public override object Destroy(float? force = null)
    {
        if (loc is obj_item_clothing_glasses glasses)
            clean_up(glasses);
        return base.Destroy(force);
    }

    // tg: code/datums/components/style/style_meter.dm:29
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_feel_like_a_multitool_could_be)));
        return dot;
    }

    // tg: code/datums/components/style/style_meter.dm:33
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        await DmTask.CompletedTask;
        if (interacting_with is not obj_item_clothing_glasses glasses)
            return NONE;

        await forceMove(glasses);
        glasses.add_overlay(meter_appearance);
        RegisterSignal(glasses, COMSIG_ITEM_EQUIPPED, nameof(check_wearing));
        RegisterSignal(glasses, COMSIG_ITEM_DROPPED, nameof(on_drop));
        RegisterSignal(glasses, COMSIG_ATOM_EXAMINE, nameof(on_examine));
        RegisterSignal(glasses, COMSIG_CLICK_ALT, nameof(on_click_alt));
        RegisterSignal(glasses, COMSIG_ATOM_TOOL_ACT(TOOL_MULTITOOL), nameof(redirect_multitool));
        user.balloon_alert(user, I18n.T(Tx.style_meter_attached));
        playsound(this, Dm.resource("sound/machines/click.ogg"), 30, TRUE);

        if (glasses.loc is mob_living_carbon_human human_wearer && human_wearer.glasses == glasses)
            start_meter(human_wearer);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/datums/components/style/style_meter.dm:58
    public override async DmTask<object> Moved(atom old_loc = null, object movement_dir = null, object forced = null, DmList old_locs = null, float? momentum_change = null)
    {
        object dot = await base.Moved(old_loc, movement_dir, forced, old_locs, momentum_change);
        if (old_loc is obj_item_clothing_glasses)
            clean_up(old_loc as atom_movable);
        return dot;
    }

    /// Check if the glasses that this meter is linked with are being worn
    // tg: code/datums/components/style/style_meter.dm:66
    [SignalHandler]
    public virtual void check_wearing(datum source = null, mob equipper = null, object slot = null)
    {
        if (((int)Dm.num(slot) & ITEM_SLOT_EYES) == 0)
        {
            QDEL_NULL(ref style_meter);
            return;
        }

        start_meter((mob_living_carbon_human)equipper);
    }

    /// Signal proc for when the meter-holding glasses are dropped/unequipped
    // tg: code/datums/components/style/style_meter.dm:78
    [SignalHandler]
    public virtual void on_drop(datum source = null, mob user = null)
    {
        QDEL_NULL(ref style_meter);
    }

    // tg: code/datums/components/style/style_meter.dm:88
    [SignalHandler]
    public virtual void on_examine(datum source = null, mob user = null, DmList examine_list = null)
    {
        Dm.append(ref examine_list, span_notice(I18n.T(Tx.you_feel_like_a_multitool_could_be)));
        Dm.append(ref examine_list, span_notice(I18n.T(Tx.alt_click_to_remove_the_style_meter)));
    }

    /// Signal proc to remove from glasses
    // tg: code/datums/components/style/style_meter.dm:96
    [SignalHandler]
    public virtual object on_click_alt(datum source = null, mob user = null)
    {
        if (loc is not obj_item_clothing_glasses glasses || !Dm.truthy(Waiting.NoSleep(user.can_perform_action((atom_movable)source))))
            return CLICK_ACTION_BLOCKING;

        clean_up(glasses);
        Waiting.Detach(forceMove(get_turf(this)));
        Waiting.Detach(user.put_in_hands(this));
        return CLICK_ACTION_SUCCESS;
    }

    // tg: code/datums/components/style/style_meter.dm:107
    public override async DmTask<object> multitool_act(mob_living user = null, obj_item tool = null)
    {
        await DmTask.CompletedTask;
        return toggle_hack(user);
    }

    /// The body of multitool_act, shared with the signal that redirects the glasses' multitooling here
    public virtual object toggle_hack(mob_living user)
    {
        multitooled = Dm.truthy(multitooled) ? FALSE : TRUE;
        user.balloon_alert(user, Dm.truthy(multitooled) ? I18n.T(Tx.meter_hacked) : I18n.T(Tx.meter_unhacked));
        if (style_meter != null)
            style_meter.multitooled = multitooled;
        return ITEM_INTERACT_SUCCESS;
    }

    /// Redirect multitooling on our glasses to our style meter
    // tg: code/datums/components/style/style_meter.dm:114
    [SignalHandler]
    public virtual object redirect_multitool(datum source = null, mob_living user = null, obj_item tool = null)
    {
        return toggle_hack(user);
    }

    /// Unregister signals and just generally clean up ourselves after being removed from glasses
    // tg: code/datums/components/style/style_meter.dm:120
    public virtual void clean_up(atom_movable old_location = null)
    {
        old_location.cut_overlay(meter_appearance);
        UnregisterSignal(old_location, Dm.list(COMSIG_ITEM_EQUIPPED, COMSIG_ITEM_DROPPED, COMSIG_ATOM_EXAMINE, COMSIG_CLICK_ALT));
        UnregisterSignal(old_location, COMSIG_ATOM_TOOL_ACT(TOOL_MULTITOOL));
        QDEL_NULL(ref style_meter);
    }

    /// Create the style meter component, attach it to our wearer, register other things onto the component.
    // tg: code/datums/components/style/style_meter.dm:129
    public virtual void start_meter(mob_living_carbon_human human_wearer = null)
    {
        style_meter = Waiting.NoSleep(human_wearer.AddComponent(typeof(datum_component_style), multitooled, stored_permanent_multiplier)) as datum_component_style;
        RegisterSignal(SSdcs, COMSIG_GLOB_MOB_DEATH, nameof(on_death));
        RegisterSignal(human_wearer, COMSIG_LIVING_ON_VENT_WIN, nameof(on_vent_win));
    }

    /// On a successful vent tap, adjust permanent multiplier, scaling with vent value.
    // tg: code/datums/components/style/style_meter.dm:135
    [SignalHandler]
    public virtual void on_vent_win(datum source = null, obj_structure_ore_vent vent = null)
    {
        float vent_value = Dm.num(vent.boulder_size) / BOULDER_SIZE_MEDIUM;
        adjust_permanent_multiplier(ACTION_MULTIPLIER_PER_VENT_VALUE * vent_value);
    }

    /// When something dies, if it's a megafauna, adjust our permanent multiplier.
    // tg: code/datums/components/style/style_meter.dm:142
    [SignalHandler]
    public virtual void on_death(datum source = null, mob_living died = null, object gibbed = null)
    {
        if (style_meter == null)
            return;
        // With an active style meter we're on someone's face: use them to check if the dead megafauna could be credited to them
        var mob_parent = (mob)style_meter.parent;
        if (Dm.truthy(mob_parent.faction_check_atom(died)) || !ismining(died) || died.z != mob_parent.z || !Dm.@in(died, view(mob_parent.client?.view, get_turf(mob_parent))))
            return;

        if (ismegafauna(died))
            adjust_permanent_multiplier(ACTION_MULTIPLIER_MAJOR_KILL);
    }

    /// Adjust the stored permanent multiplier. If we have an active style meter, update that style meter too.
    // tg: code/datums/components/style/style_meter.dm:155
    public virtual void adjust_permanent_multiplier(float modifier = 0)
    {
        stored_permanent_multiplier += modifier;
        style_meter?.adjust_permanent_multiplier(modifier);
    }
}
