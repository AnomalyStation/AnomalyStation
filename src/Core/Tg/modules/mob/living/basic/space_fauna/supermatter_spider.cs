// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/supermatter_spider.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_supermatter_spider;

namespace Anomaly.Core.Tg;

// A nasty little robotic bug that dusts people on attack. The overcharged variant is data only, as is the AI controller.
// tg: code/modules/mob/living/basic/space_fauna/supermatter_spider.dm:3
public partial class mob_living_basic_supermatter_spider : mob_living_basic
{
    // tg: code/modules/mob/living/basic/space_fauna/supermatter_spider.dm:42
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_WEB_SURFER, INNATE_TRAIT);
        Waiting.NoSleep(AddComponent(typeof(datum_component_swarming)));

        Waiting.NoSleep(AddElement(typeof(datum_element_ai_retaliate)));
        Waiting.NoSleep(AddElement(typeof(datum_element_footstep), FOOTSTEP_MOB_CLAW));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/supermatter_spider.dm:51
    public override async DmTask<object> early_melee_attack(atom target = null, DmList modifiers = null, float? ignore_cooldown = null)
    {
        object dot = await base.early_melee_attack(target, modifiers, ignore_cooldown);
        if (Dm.truthy(dot))
            return dot;

        if (target is mob_living victim)
        {
            victim.investigate_log(Dm.text("has been dusted by [].", this), INVESTIGATE_DEATHS);
            dust_feedback(target);
            await victim.dust();
            if (Dm.truthy(single_use))
                await death();
            return BASIC_MOB_END_ATTACK_CHAIN_COOLDOWN;
        }

        if (target is not turf)
        {
            dust_feedback(target);
            qdel(target);
            if (Dm.truthy(single_use))
                await death();
            return BASIC_MOB_END_ATTACK_CHAIN_COOLDOWN;
        }
        return dot;
    }

    /// Plays the supermatter dusting sound and sends a visible message.
    // tg: code/modules/mob/living/basic/space_fauna/supermatter_spider.dm:73
    public virtual void dust_feedback(atom target = null)
    {
        playsound(get_turf(this), Dm.resource("sound/effects/supermatter.ogg"), 10, TRUE);
        visible_message(span_danger(I18n.T(Tx.knocks_into_turning_to_dust_in_a, this, target, target.p_them())));
    }
}
