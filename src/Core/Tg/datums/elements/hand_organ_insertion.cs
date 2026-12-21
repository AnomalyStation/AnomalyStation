// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/hand_organ_insertion.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: lets a carbon push an organ into its own body by hand (right-clicking itself with the organ). The var block is generated.

// tg: code/datums/elements/hand_organ_insertion.dm:2
public partial class datum_element_hand_organ_insertion : datum_element
{
    // tg: code/datums/elements/hand_organ_insertion.dm:7
    [DmParams("target", "insertion_time")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object insertion_time = Dm.arg(__extra, 0) ?? (5 * SECONDS);
        object dot = await base.Attach(target, __extra);
        if (!iscarbon(target))
            return ELEMENT_INCOMPATIBLE;

        this.insertion_time = Dm.num(insertion_time);

        RegisterSignal(target, COMSIG_USER_ITEM_INTERACTION_SECONDARY, nameof(on_item_interaction_secondary));
        return dot;
    }

    // tg: code/datums/elements/hand_organ_insertion.dm:17
    public override object Detach(datum source = null, params object[] __extra)
    {
        object dot = base.Detach(source, __extra);
        UnregisterSignal(source, COMSIG_USER_ITEM_INTERACTION_SECONDARY);
        return dot;
    }

    // tg: code/datums/elements/hand_organ_insertion.dm:23
    [SignalHandler]
    public virtual object on_item_interaction_secondary(mob_living_carbon parent = null, atom target = null, obj_item tool = null, DmList modifiers = null)
    {
        if (target != parent)
            return FALSE;
        if (!(tool is obj_item_organ))
            return FALSE;

        Waiting.Detach(attempt_to_insert_organ(parent, (obj_item_organ)tool));
        return TRUE;
    }

    // tg: code/datums/elements/hand_organ_insertion.dm:33
    public virtual async DmTask attempt_to_insert_organ(mob_living_carbon user = null, obj_item_organ organ = null)
    {
        if (!Dm.truthy(can_insert_organ(user, organ, true)))
            return;

        object zone_name = user.parse_zone_with_bodypart(organ.zone);

        user.visible_message(
            message: span_danger(I18n.T("\\The [] begin[] inserting \\the [] into [] []!", user, user.p_s(), organ, user.p_their(), zone_name)),
            self_message: span_danger(I18n.T("You begin inserting \\the [] into your []!", organ, zone_name)),
            blind_message: span_hear(I18n.T("You hear squelching!")));

        user.balloon_alert(user, I18n.T("inserting..."));

        playsound(user, Dm.resource("sound/items/handling/surgery/organ2.ogg"), 80, TRUE, ignore_walls: FALSE);

        if (!Dm.truthy(await do_after(user, insertion_time, extra_checks: Dm.@new<datum_callback>(this, nameof(can_insert_organ), user, organ))))
        {
            user.balloon_alert(user, I18n.T("interrupted!"));
            return;
        }

        zone_name = user.parse_zone_with_bodypart(organ.zone);

        user.visible_message(
            message: span_danger(I18n.T("\\The [] insert[] \\the [] into [] []!", user, user.p_s(), organ, user.p_their(), zone_name)),
            self_message: span_danger(I18n.T("You insert \\the [] into your []!", organ, zone_name)),
            blind_message: span_hear(I18n.T("You hear a loud, final squelch!")));

        user.balloon_alert(user, I18n.T("inserted!"));

        playsound(user, Dm.resource("sound/items/handling/surgery/organ1.ogg"), 80, TRUE, ignore_walls: FALSE);
        await user.temporarilyRemoveItemFromInventory(organ, TRUE);
        await organ.pre_surgical_insertion(user, user, organ.zone);
        await organ.Insert(user);
        organ.on_surgical_insertion(user, user.get_bodypart((deprecise_zone(organ.zone) as string)) as obj_item_bodypart);
    }

    // tg: code/datums/elements/hand_organ_insertion.dm:60
    public virtual object can_insert_organ(mob_living_carbon user = null, obj_item_organ organ = null, bool feedback = false)
    {
        if (user.get_bodypart((deprecise_zone(organ.zone) as string)) == null)
        {
            user.balloon_alert(user, I18n.T("you don't have a []!", parse_zone(organ.zone)));
            return FALSE;
        }

        obj_item_organ existing_organ = user.get_organ_slot(organ.slot) as obj_item_organ;
        if (existing_organ != null)
        {
            user.balloon_alert(user, I18n.T("your [] [] in the way!", existing_organ, existing_organ.p_are()));
            return FALSE;
        }

        if (!Dm.truthy(organ.useable))
        {
            user.balloon_alert(user, I18n.T("unusable!"));
            return FALSE;
        }
        return TRUE;
    }
}
