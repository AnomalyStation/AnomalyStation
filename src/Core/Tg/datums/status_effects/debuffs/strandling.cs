// Translated from tgstation (snapshot 1d99bd7f): code/datums/status_effects/debuffs/strandling.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Durathread strangling: a strand around the neck that stops the breath until it is cut or pulled off.
// tg: code/datums/status_effects/debuffs/strandling.dm:5
public partial class datum_status_effect_strandling : datum_status_effect
{
    // tg: code/datums/status_effects/debuffs/strandling.dm:2  #define STRANGLING_TOOL_MULTIPLIER 0.4
    private const float STRANGLING_TOOL_MULTIPLIER = 0.4f;

    // tg: code/datums/status_effects/debuffs/strandling.dm:12
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        RegisterSignal(owner, COMSIG_CARBON_PRE_BREATHE, nameof(on_breathe));
        RegisterSignal(owner, COMSIG_ATOM_TOOL_ACT(TOOL_WIRECUTTER), nameof(on_cut));
        RegisterSignal(owner, COMSIG_CARBON_PRE_MISC_HELP, nameof(on_self_check));
        return TRUE;
    }

    // tg: code/datums/status_effects/debuffs/strandling.dm:18
    public override async DmTask<object> on_remove()
    {
        UnregisterSignal(owner, Dm.list(COMSIG_CARBON_PRE_BREATHE, COMSIG_ATOM_TOOL_ACT(TOOL_WIRECUTTER), COMSIG_CARBON_PRE_MISC_HELP));
        return null;
    }

    // tg: code/datums/status_effects/debuffs/strandling.dm:21
    public override object get_examine_text(mob examiner = null)
    {
        return span_warning(I18n.T("[] seem[] to be being choked by some durathread strands. You may be able to <b>cut</b> them off.", owner.p_They(), owner.p_s()));
    }

    /// Causes losebreath whenever we're trying to breathe
    // tg: code/datums/status_effects/debuffs/strandling.dm:25
    [SignalHandler]
    public virtual void on_breathe(mob_living source = null)
    {
        if (source.get_organ_slot(ORGAN_SLOT_BREATHING_TUBE) != null)
            return;

        source.losebreath++;
    }

    /// Allows wirecutters to remove the effect (from others / themself)
    // tg: code/datums/status_effects/debuffs/strandling.dm:34
    [SignalHandler]
    public virtual object on_cut(mob_living source = null, mob user = null, obj_item tool = null)
    {
        if (Dm.truthy(DOING_INTERACTION(user, REF(this))))
            return null;

        Waiting.Detach(try_remove_effect(user, tool));
        return ITEM_INTERACT_BLOCKING;
    }

    /// Allows someone to remove the effect by hand
    // tg: code/datums/status_effects/debuffs/strandling.dm:44
    [SignalHandler]
    public virtual object on_self_check(mob_living_carbon source = null, mob_living helper = null)
    {
        if (Dm.truthy(DOING_INTERACTION(helper, REF(this))))
            return null;

        Waiting.Detach(try_remove_effect(helper));
        return COMPONENT_BLOCK_MISC_HELP;
    }

    /// Attempts a do_after to remove the effect and stop the strangling, with or without a tool.
    // tg: code/datums/status_effects/debuffs/strandling.dm:59
    public virtual async DmTask<object> try_remove_effect(mob user = null, obj_item tool = null)
    {
        if (Dm.truthy(user.incapacitated) || HAS_TRAIT(user, TRAIT_HANDS_BLOCKED))
            return null;

        object whose = owner == user ? owner.p_their() : Dm.text("[]'s", owner);
        object whose_to_user = owner == user ? "your" : Dm.text("[]'s", owner);
        user.visible_message(
            span_notice(I18n.T("[] attempts to [] the strand from around [] neck...", user, tool != null ? "cut" : "remove", whose)),
            span_notice(I18n.T("You attempt to [] the strand from around [] neck...", tool != null ? "cut" : "remove", whose_to_user)));

        // Play a sound if we have a tool
        tool?.play_tool_sound(owner);

        // Now try to remove the effect with a doafter. If we have a tool, we'll even remove it 60% faster.
        if (!Dm.truthy(await do_after(user, time_to_remove * (tool != null ? STRANGLING_TOOL_MULTIPLIER : 1), owner, interaction_key: REF(this))))
        {
            to_chat(user, span_warning(I18n.T("You fail to [] the strand from around [] neck!", tool != null ? "cut" : "remove", whose_to_user)));
            return FALSE;
        }

        // Play another sound after we're done
        tool?.play_tool_sound(owner);

        user.visible_message(
            span_notice(I18n.T("[] successfully [] the strand from around [] neck.", user, tool != null ? "cut" : "remove", whose)),
            span_notice(I18n.T("You successfully [] the strand from around [] neck.", tool != null ? "cut" : "remove", whose_to_user)));
        qdel(this);
        return TRUE;
    }
}

// tg: code/datums/status_effects/debuffs/strandling.dm:86
public partial class atom_movable_screen_alert_status_effect_strandling : atom_movable_screen_alert_status_effect
{
    // tg: code/datums/status_effects/debuffs/strandling.dm:93
    public override async DmTask<object> Click(object location = null, object control = null, object @params = null)
    {
        object dot = await base.Click(location, control, @params);
        if (!Dm.truthy(dot))
            return dot;

        if (!isliving(owner))
            return dot;

        if (attached_effect is not datum_status_effect_strandling strangle_effect)
            return dot;

        await strangle_effect.try_remove_effect(owner);
        return dot;
    }
}
