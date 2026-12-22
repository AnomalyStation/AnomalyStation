// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/unfathomable_curio.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Item for the knock/moon heretic sidepath: blocks damage, is a belt with storage, and hurts a non-heretic who examines it.
// tg: code/modules/antagonists/heretic/items/unfathomable_curio.dm:4
public partial class obj_item_storage_belt_unfathomable_curio : obj_item_storage_belt
{
    // tg: code/modules/antagonists/heretic/items/unfathomable_curio.dm:20
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(
            typeof(datum_component_shielded),
            Dm.named("max_charges", max_charges),
            Dm.named("recharge_start_delay", recharge_start_delay),
            Dm.named("charge_increment_delay", charge_increment_delay),
            Dm.named("charge_recovery", charge_recovery),
            Dm.named("shield_icon", heretic_shield_icon),
            Dm.named("run_hit_callback", Dm.@new<datum_callback>(this, nameof(shield_damaged)))));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/unfathomable_curio.dm:27
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (((int)Dm.num(slot) & (int)slot_flags) == 0)
            return;

        RegisterSignal(user, COMSIG_LIVING_CHECK_BLOCK, nameof(shield_reaction));

        if (!IS_HERETIC(user))
            to_chat(user, span_warning(I18n.T("The curio wraps around you, and you feel the beating of something dark inside it...")));
    }

    // tg: code/modules/antagonists/heretic/items/unfathomable_curio.dm:37
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        UnregisterSignal(user, COMSIG_LIVING_CHECK_BLOCK);
        return dot;
    }

    // The curio only blocks while worn on the belt slot.
    // tg: code/modules/antagonists/heretic/items/unfathomable_curio.dm:42
    [SignalHandler]
    public virtual object shield_reaction(mob_living_carbon_human owner = null, atom_movable hitby = null, float? damage = null, string attack_text = null, float? attack_type = null, float? armour_penetration = null, string damage_type = null)
    {
        damage ??= 0;
        attack_text ??= "the attack";
        attack_type ??= MELEE_ATTACK;

        if (Dm.truthy(Waiting.NoSleep(hit_reaction(owner, hitby, attack_text, 0, damage, attack_type))) && owner.belt == this)
            return SUCCESSFUL_BLOCK;
        return NONE;
    }

    // tg: code/modules/antagonists/heretic/items/unfathomable_curio.dm:57
    public virtual void shield_damaged(mob_living_carbon wearer = null, string attack_text = null, object new_current_charges = null)
    {
        DmList brain_traumas = Dm.list(
            typeof(datum_brain_trauma_severe_mute),
            typeof(datum_brain_trauma_severe_paralysis),
            typeof(datum_brain_trauma_severe_monophobia));
        wearer.visible_message(span_danger(I18n.T("[]'s veil makes [] miss, but the force behind the blow causes it to disperse!", wearer, attack_text)));
        if (IS_HERETIC(wearer))
            return;

        to_chat(wearer, span_warning(I18n.T("Laughter echoes in your mind....")));
        Waiting.NoSleep(wearer.adjust_organ_loss(ORGAN_SLOT_BRAIN, 40));
        Waiting.NoSleep(wearer.dropItemToGround(this, TRUE));
        Waiting.NoSleep(wearer.gain_trauma((Type)pick(brain_traumas), TRAUMA_RESILIENCE_MAGIC));
    }

    // tg: code/modules/antagonists/heretic/items/unfathomable_curio.dm:72
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (IS_HERETIC(user))
            return dot;

        var carbon = (mob_living_carbon)user;
        await carbon.adjust_organ_loss(ORGAN_SLOT_BRAIN, 10, 160);
        await carbon.adjust_temp_blindness(5 * SECONDS);
        Dm.append(ref dot, span_notice(I18n.T("It. It looked. IT WRAPS ITSELF AROUND ME.")));
        return dot;
    }
}
