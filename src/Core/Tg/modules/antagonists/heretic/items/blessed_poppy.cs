// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/blessed_poppy.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/blessed_poppy.dm:1
public partial class obj_item_food_grown_flower_poppy_blessed : obj_item_food_grown_flower_poppy
{
    // tg: code/modules/antagonists/heretic/items/blessed_poppy.dm:113  #define LIMB_CATEGORY_POPPY "poppy"
    private const string LIMB_CATEGORY_POPPY = "poppy";

    // tg: code/modules/antagonists/heretic/items/blessed_poppy.dm:13
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        RegisterSignal(this, COMSIG_ITEM_APPLIED_TO_LIMB, nameof(applied_to_limb));
        color = COLOR_PINK;
        Dm.animate(this, Dm.named("color", COLOR_YELLOW), Dm.named("loop", -1), Dm.named("time", 10 * SECONDS));
        Dm.animate(Dm.named("color", COLOR_PINK), Dm.named("loop", -1), Dm.named("time", 10 * SECONDS));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/blessed_poppy.dm:20
    public override object Destroy(float? force = null)
    {
        STOP_PROCESSING(SSobj, this);
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/items/blessed_poppy.dm:24
    [DmParams("user", "slot", "initial")]
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (Dm.truthy(Dm.bitand(slot, slot_flags)))
        {
            ADD_TRAIT(user, TRAIT_NOCRITDAMAGE, REF(this));
            START_PROCESSING(SSobj, this);
        }
    }

    // tg: code/modules/antagonists/heretic/items/blessed_poppy.dm:30
    [DmParams("user", "silent")]
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        REMOVE_TRAIT(user, TRAIT_NOCRITDAMAGE, REF(this));
        STOP_PROCESSING(SSobj, this);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/blessed_poppy.dm:35
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (isliving(loc))
        {
            Waiting.Detach(heal_crit(Dm.num(seconds_per_tick)));
            return null;
        }

        if (loc is obj_item_bodypart)
        {
            Waiting.Detach(heal_limb(Dm.num(seconds_per_tick)));
            return null;
        }

        stack_trace(Dm.text("[] processing in a non-living or non-bodypart mob", type), "code/modules/antagonists/heretic/items/blessed_poppy.dm", 44);
        return PROCESS_KILL;
    }

    // tg: code/modules/antagonists/heretic/items/blessed_poppy.dm:47
    public virtual async DmTask heal_crit(float seconds_per_tick)
    {
        var wearer = (mob_living)loc;
        if (wearer.stat == STABLE || wearer.stat == DEAD)
            return;

        await wearer.adjust_brute_loss(-0.5f * seconds_per_tick, updating_health: FALSE);
        await wearer.adjust_fire_loss(-0.5f * seconds_per_tick, updating_health: FALSE);
        await wearer.adjust_tox_loss(-0.25f * seconds_per_tick, updating_health: FALSE, forced: TRUE);
        await wearer.adjust_oxy_loss(-0.25f * seconds_per_tick, updating_health: FALSE);
        await wearer.updatehealth();
        if (wearer.stat == STABLE)
        {
            save_count += 1;
            if (prob(25 * save_count))
            {
                to_chat(wearer, span_mansus(I18n.T("[] withers away.", this)));
                await burn__proc();
            }
        }
        else if (SPT_PROB(33, seconds_per_tick))
        {
            Dm.@new<obj_effect_temp_visual_heal>(get_turf(this), pick(COLOR_PINK, COLOR_YELLOW));
            if (prob(20))
                wearer.visible_message(span_mansus(I18n.T("The petals of []'s [] glow faintly.", wearer, name)));
        }
    }

    // tg: code/modules/antagonists/heretic/items/blessed_poppy.dm:68
    public virtual async DmTask heal_limb(float seconds_per_tick)
    {
        var limb = (obj_item_bodypart)loc;
        if (Dm.length(limb.wounds) == 0)
        {
            to_chat(limb.owner, span_mansus(I18n.T("[] withers away.", this)));
            await burn__proc();
            return;
        }

        bool healed = false;
        foreach (datum_wound wound in Dm.each<datum_wound>(limb.wounds))
        {
            if (Dm.num(wound.blood_flow) > 0)
            {
                await wound.adjust_blood_flow(-0.2f * seconds_per_tick);
                healed = true;
            }

            if (wound is datum_wound_blunt_bone broken_bone)
            {
                broken_bone.regen_ticks_current = Dm.num(broken_bone.regen_ticks_current) + 2.5f * seconds_per_tick;
                broken_bone.processes = TRUE; // to auto-healing
                broken_bone.healing = TRUE;
                healed = true;
            }

            if (wound is datum_wound_burn_flesh burned_flesh)
            {
                burned_flesh.flesh_healing += 0.5f * seconds_per_tick;
                burned_flesh.sanitization += 0.2f * seconds_per_tick;
                healed = true;
            }
        }

        if (healed && SPT_PROB(33, seconds_per_tick))
        {
            Dm.@new<obj_effect_temp_visual_heal>(get_turf(this), pick(COLOR_PINK, COLOR_YELLOW));
            if (prob(20))
                limb.owner.visible_message(span_mansus(I18n.T("The petals of [] on []'s [] glow faintly.", this, limb.owner, limb.plaintext_zone)));
        }
    }

    // tg: code/modules/antagonists/heretic/items/blessed_poppy.dm:101
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (interacting_with is not mob_living_carbon carbon_target)
            return NONE;

        var target_limb = carbon_target.get_bodypart(user.zone_selected) as obj_item_bodypart;
        if (target_limb == null)
        {
            carbon_target.balloon_alert(user, I18n.T("no limb there!"));
            return ITEM_INTERACT_BLOCKING;
        }

        if (Dm.length(target_limb.wounds) == 0)
        {
            carbon_target.balloon_alert(user, I18n.T("no wounds to heal!"));
            return ITEM_INTERACT_BLOCKING;
        }

        if (Dm.truthy(LAZYACCESS(target_limb.applied_items, LIMB_CATEGORY_POPPY)))
        {
            carbon_target.balloon_alert(user, I18n.T("already healing!"));
            return ITEM_INTERACT_BLOCKING;
        }

        bool self = carbon_target == user;
        user.visible_message(
            span_notice(self
                ? I18n.T("[] lays [] over [] own [].", user, this, user.p_their(), target_limb.plaintext_zone)
                : I18n.T("[] lays [] over []'s [].", user, this, carbon_target, target_limb.plaintext_zone)),
            span_notice(self
                ? I18n.T("You lay [] over your [].", this, target_limb.plaintext_zone)
                : I18n.T("You lay [] over []'s [].", this, carbon_target, target_limb.plaintext_zone)),
            visible_message_flags: ALWAYS_SHOW_SELF_MESSAGE,
            vision_distance: 5);
        if (!Dm.truthy(await do_after(user, 2 * SECONDS, carbon_target)))
            return ITEM_INTERACT_BLOCKING;

        user.visible_message(
            span_mansus(self
                ? I18n.T("[] lays [] over [] own []. The petals begin to glow, as vines begin to wrap the limb.", user, this, user.p_their(), target_limb.plaintext_zone)
                : I18n.T("[] lays [] over []'s []. The petals begin to glow, as vines begin to wrap the limb.", user, this, carbon_target, target_limb.plaintext_zone)),
            span_mansus(self
                ? I18n.T("You lay [] over your []. The petals begin to glow, as vines begin to wrap the limb.", this, target_limb.plaintext_zone)
                : I18n.T("You lay [] over []'s []. The petals begin to glow, as vines begin to wrap the limb.", this, carbon_target, target_limb.plaintext_zone)),
            visible_message_flags: ALWAYS_SHOW_SELF_MESSAGE,
            vision_distance: 5);
        await target_limb.apply_item(this, LIMB_CATEGORY_POPPY);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/heretic/items/blessed_poppy.dm:137
    [SignalHandler]
    public virtual void applied_to_limb(mob_living user = null, obj_item_bodypart limb = null)
    {
        START_PROCESSING(SSobj, this);
    }
}
