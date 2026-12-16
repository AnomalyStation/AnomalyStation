// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/status_effects/buffs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The mawed crucible's three brews (buffs.dm:1-142) and Wave of Desperation's last resort (buffs.dm:365-383). The protective
// blades, the caretaker's refuge and the moon's hiding wait for their paths. 
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// CRUCIBLE SOUL
// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:5
public partial class datum_status_effect_crucible_soul : datum_status_effect
{
    ///Stores the location where the mob drank the potion, used to teleport the drinker back to the spot after expiration
    public turf location; // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:11

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:5
    public datum_status_effect_crucible_soul()
    {
        id = "Blessing of Crucible Soul";
        status_type = STATUS_EFFECT_REFRESH;
        duration = 40 * SECONDS;
        alert_type = typeof(atom_movable_screen_alert_status_effect_crucible_soul);
        show_duration = TRUE;
    }

    private const int crucible_soul_passes = PASSCLOSEDTURF | PASSGLASS | PASSGRILLE | PASSMACHINE | PASSSTRUCTURE | PASSTABLE | PASSMOB | PASSDOORS | PASSVEHICLE;

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:13
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        to_chat(owner, span_notice(I18n.T("You phase through reality, nothing is out of bounds!")));
        owner.alpha = 180;
        owner.pass_flags = Dm.bitor(owner.pass_flags, crucible_soul_passes);
        location = get_turf(owner);
        var cancel_button = Dm.@new<datum_action_cancel_crucible_soul>(this);
        await cancel_button.Grant(owner);
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:22
    public override async DmTask<object> on_remove()
    {
        to_chat(owner, span_notice(I18n.T("You regain your physicality, returning you to your original location...")));
        owner.alpha = Dm.initial(owner, (mob_living p) => p.alpha);
        owner.pass_flags = Dm.bitand(owner.pass_flags, ~crucible_soul_passes);
        await owner.forceMove(location);
        await owner.apply_status_effect(typeof(datum_status_effect_crucible_soul_cooldown));
        location = null;
        return null;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:30
    public override object get_examine_text(mob examiner = null)
        => span_notice(I18n.T("[] []n't seem to be all here.", owner.p_They(), owner.p_do()));
}

// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:33
public partial class datum_action_cancel_crucible_soul : datum_action
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:39
    public override async DmTask<object> Trigger(mob clicker = null, object trigger_flags = null, params object[] __extra)
    {
        object dot = await base.Trigger(clicker, trigger_flags, __extra);
        if (!Dm.truthy(dot))
            return dot;
        var active_effect = ((mob_living)owner).has_status_effect(typeof(datum_status_effect_crucible_soul)) as datum;
        target = active_effect;
        qdel(target);
        return dot;
    }
}

// DUSK AND DAWN
// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:56
public partial class datum_status_effect_duskndawn : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:63
    public override DmTask<object> on_apply(params object[] __extra)
    {
        ADD_TRAIT(owner, TRAIT_XRAY_VISION, TRAIT_STATUS_EFFECT(id));
        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:67
    public override DmTask<object> on_remove()
    {
        REMOVE_TRAIT(owner, TRAIT_XRAY_VISION, TRAIT_STATUS_EFFECT(id));
        return DmTask<object>.FromResult(null);
    }
}

// WOUNDED SOLDIER
// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:71
public partial class datum_status_effect_marshal : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:79
    public override DmTask<object> on_apply(params object[] __extra)
    {
        owner.add_movespeed_mod_immunities(id, typeof(datum_movespeed_modifier_damage_slowdown));
        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:83
    public override async DmTask<object> on_remove()
    {
        owner.remove_movespeed_mod_immunities(id, typeof(datum_movespeed_modifier_damage_slowdown));
        if (owner is not mob_living_carbon drinker)
            return null;
        foreach (obj_item_bodypart potentially_wounded in Dm.each<obj_item_bodypart>(drinker.get_bodyparts()))
        {
            foreach (datum_wound found_wound in Dm.each<datum_wound>(potentially_wounded.wounds))
                await found_wound.remove_wound();
        }
        if (Dm.length(drinker.get_missing_limbs()) > 0)
        {
            await drinker.regenerate_limbs();
            to_chat(drinker, span_hypnophrase(I18n.T("The mansus has given you new limbs.")));
        }
        playsound(drinker, Dm.resource("sound/effects/chemistry/ahaha.ogg"), 50, TRUE, extrarange: SILENCED_SOUND_EXTRARANGE, frequency: 0.5f);
        return null;
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:98
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        if (owner is not mob_living_carbon carbie)
            return null;
        float seconds = Dm.num(seconds_between_ticks);

        await carbie.adjust_brute_loss(-0.5f * seconds, updating_health: FALSE);
        await carbie.adjust_fire_loss(-0.5f * seconds, updating_health: FALSE);
        foreach (obj_item_bodypart part in Dm.each<obj_item_bodypart>(carbie.get_bodyparts()))
        {
            foreach (datum_wound wound in Dm.each<datum_wound>(part.wounds))
            {
                float heal_amt = 0;

                switch (Dm.num(wound.severity))
                {
                    case WOUND_SEVERITY_MODERATE:
                        heal_amt = 1;
                        break;
                    case WOUND_SEVERITY_SEVERE:
                        heal_amt = 3;
                        break;
                    case WOUND_SEVERITY_CRITICAL:
                        heal_amt = 6;
                        break;
                }
                var pregen_data = (datum_wound_pregen_data)GLOB.all_wound_pregen_data[wound.type];
                if (Dm.truthy(pregen_data.wounding_types_valid(WOUND_BURN)))
                {
                    await carbie.adjust_fire_loss(-heal_amt);
                }
                else
                {
                    await carbie.adjust_brute_loss(-heal_amt);
                    carbie.adjust_blood_volume(heal_amt * 3, maximum: BLOOD_VOLUME_NORMAL);
                }
            }
        }
        return null;
    }
}

// Last Resort
// tg: code/modules/antagonists/heretic/status_effects/buffs.dm:365
public partial class datum_status_effect_heretic_lastresort : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:377
    public override DmTask<object> on_apply(params object[] __extra)
    {
        ADD_TRAIT(owner, TRAIT_IGNORESLOWDOWN, TRAIT_STATUS_EFFECT(id));
        to_chat(owner, span_userdanger(I18n.T("You won't give up that easily!")));
        return DmTask<object>.FromResult(TRUE);
    }

    // tg: code/modules/antagonists/heretic/status_effects/buffs.dm:382
    public override DmTask<object> on_remove()
    {
        REMOVE_TRAIT(owner, TRAIT_IGNORESLOWDOWN, TRAIT_STATUS_EFFECT(id));
        return DmTask<object>.FromResult(null);
    }
}
