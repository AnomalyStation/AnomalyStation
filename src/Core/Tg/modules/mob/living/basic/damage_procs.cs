// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/damage_procs.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/damage_procs.dm:2
public partial class mob_living_basic : mob_living
{
    // tg: code/modules/mob/living/basic/damage_procs.dm:2
    public override async DmTask<object> on_damage_loss(object amount = null, object updating_health = null, object forced = null, object damage_type = null, object difference = null)
    {
        object transfered_loss = null; //In the case of transfered loss, return the delta of old bruteloss and new bruteloss instead
        if (!Dm.eq(damage_type, BRUTE) && !Dm.eq(damage_type, STAMINA))
            transfered_loss = simple_transfer_to_brute_loss(amount);
        object dot = await base.on_damage_loss(amount, updating_health, forced, damage_type, difference);
        return Dm.truthy(transfered_loss) ? transfered_loss : dot;
    }

    // tg: code/modules/mob/living/basic/damage_procs.dm:10
    public override async DmTask on_damage_loss_changed(object amount = null, object updating_health = null, object forced = null, object damage_type = null)
    {
        await base.on_damage_loss_changed(amount, updating_health, forced, damage_type);

        if (!Dm.eq(damage_type, STAMINA) || Dm.lt(amount, 0) || stat == DEAD || stamina_crit_threshold == BASIC_MOB_NO_STAMCRIT || staminaloss <= 0)
            return;

        if (100 / (max_stamina / staminaloss) >= stamina_crit_threshold)
            await apply_status_effect(typeof(datum_status_effect_incapacitating_stamcrit));
    }

    // tg: code/modules/mob/living/basic/damage_procs.dm:20
    public override void timed_stamina_reset()
    {
        if (stamina_recovery == 0)
            base.timed_stamina_reset();
    }
}
