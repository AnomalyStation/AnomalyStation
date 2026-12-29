// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/nightwatcher_rebirth.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/nightwatcher_rebirth.dm:1
public partial class datum_action_cooldown_spell_aoe_fiery_rebirth : datum_action_cooldown_spell_aoe
{
    // tg: code/modules/antagonists/heretic/magic/nightwatcher_rebirth.dm:21
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        object dot = await base.before_cast(cast_on);
        if (Dm.truthy(Dm.bitand(dot, SPELL_CANCEL_CAST)))
            return dot;

        return SPELL_NO_IMMEDIATE_COOLDOWN;
    }

    // tg: code/modules/antagonists/heretic/magic/nightwatcher_rebirth.dm:28
    public override async DmTask<object> cast(atom cast_on = null)
    {
        ((mob_living_carbon_human)cast_on).extinguish_mob();
        return await base.cast(cast_on);
    }

    // tg: code/modules/antagonists/heretic/magic/nightwatcher_rebirth.dm:32
    public override DmList get_things_to_cast_on(atom center = null)
    {
        victims_counter = 0;
        DmList things = Dm.list();
        foreach (mob_living_carbon nearby_mob in Dm.each<mob_living_carbon>(range_through_floors(aoe_radius, center)))
        {
            if (nearby_mob == owner || nearby_mob == center)
                continue;
            if (IS_HERETIC_OR_MONSTER(nearby_mob))
                continue;
            if (Dm.eq(nearby_mob.stat, DEAD) || !Dm.truthy(nearby_mob.on_fire))
                continue;

            Dm.append(things, nearby_mob);
            victims_counter = Dm.num(victims_counter) + 1;
        }

        return things;
    }

    // tg: code/modules/antagonists/heretic/magic/nightwatcher_rebirth.dm:48
    public override async DmTask cast_on_thing_in_aoe(atom victim_atom = null, atom caster_atom = null)
    {
        var victim = (mob_living_carbon)victim_atom;
        var caster = (mob_living_carbon_human)caster_atom;
        Dm.@new<obj_effect_temp_visual_eldritch_smoke>(get_turf(victim));
        victim.Beam(caster, icon_state: "r_beam", time: 2 * SECONDS);

        //This is essentially a death mark, use this to finish your opponent quicker.
        if (CAN_SUCCUMB(victim))
        {
            victim.investigate_log("has been executed by fiery rebirth.", INVESTIGATE_DEATHS);
            await victim.death();
        }
        await victim.apply_damage(20, BURN);
        victim.extinguish_mob();

        // Heal the caster for every victim damaged
        float need_mob_update = 0;
        need_mob_update += Dm.num(await caster.adjust_brute_loss(-10, updating_health: FALSE));
        need_mob_update += Dm.num(await caster.adjust_fire_loss(-10, updating_health: FALSE));
        need_mob_update += Dm.num(await caster.adjust_tox_loss(-10, updating_health: FALSE, forced: TRUE));
        need_mob_update += Dm.num(await caster.adjust_oxy_loss(-10, updating_health: FALSE));
        need_mob_update += Dm.num(await caster.adjust_stamina_loss(-10, updating_stamina: FALSE));
        if (need_mob_update != 0)
            await caster.updatehealth();
    }

    // tg: code/modules/antagonists/heretic/magic/nightwatcher_rebirth.dm:69
    public override async DmTask after_cast(atom cast_on = null)
    {
        await base.after_cast(cast_on);
        if (!Dm.truthy(victims_counter))
        {
            StartCooldown(cooldown_time);
            return;
        }
        float new_cooldown = Dm.num(cooldown_time) - Dm.num(victims_counter) * 10 * SECONDS;
        StartCooldown(max(9 * SECONDS, new_cooldown)); // Hard capped so an ascended heretic doesn't get to freely spam
    }
}
