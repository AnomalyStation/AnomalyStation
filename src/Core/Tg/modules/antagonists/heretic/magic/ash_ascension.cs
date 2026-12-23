// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/ash_ascension.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_ash_ascension;

namespace Anomaly.Core.Tg;

/// Creates a constant Ring of Fire around the caster for a set duration of time, which follows them.
// tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:2
public partial class datum_action_cooldown_spell_fire_sworn : datum_action_cooldown_spell
{
    // tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:22
    public override async DmTask Remove(mob remove_from = null)
    {
        ((mob_living)remove_from).remove_status_effect(typeof(datum_status_effect_fire_ring));
        await base.Remove(remove_from);
    }

    // tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:26
    public override DmTask<object> is_valid_target(atom cast_on = null) => DmTask<object>.FromResult(isliving(cast_on) ? TRUE : FALSE);

    // tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:29
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        await ((mob_living)cast_on).apply_status_effect(typeof(datum_status_effect_fire_ring), duration, fire_radius);
        return dot;
    }
}

/// Simple status effect for adding a ring of fire around a mob.
// tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:33
public partial class datum_status_effect_fire_ring : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:42
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        duration = Dm.num(Dm.arg(__extra, 0) ?? 1 * MINUTES);
        ring_radius = Dm.num(Dm.arg(__extra, 1) ?? 1);
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:47
    public override async DmTask<object> tick(object seconds_between_ticks = null)
    {
        float seconds = Dm.num(seconds_between_ticks);
        if (QDELETED(owner) || Dm.eq(owner.stat, DEAD))
        {
            qdel(this);
            return null;
        }

        if (!isturf(owner.loc))
            return null;

        foreach (turf nearby_turf in Dm.each<turf>(RANGE_TURFS(1, owner)))
        {
            var flame_tile = Dm.locate<obj_effect_hotspot>(nearby_turf.contents) ?? Dm.@new<obj_effect_hotspot>(nearby_turf);
            flame_tile.alpha = 125;
            nearby_turf.hotspot_expose(750, 25 * seconds, 1);
            foreach (mob_living fried_living in Dm.each<mob_living>(nearby_turf.contents))
            {
                if (fried_living == owner)
                    continue;
                await fried_living.apply_damage(2.5f * seconds, BURN);
            }
        }
        return null;
    }
}

/// Creates one, large, expanding ring of fire around the caster, which does not follow them.
// tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:70
public partial class datum_action_cooldown_spell_fire_cascade : datum_action_cooldown_spell
{
    // tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:82
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        Waiting.Detach(fire_cascade(get_turf(cast_on), flame_radius));
        return dot;
    }

    /// Spreads a huge wave of fire in a radius around us, staggered between levels
    // tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:87
    public virtual async DmTask fire_cascade(atom centre = null, float flame_radius = 1)
    {
        for (int i = 0; i <= flame_radius; i++)
        {
            foreach (turf nearby_turf in Dm.each<turf>(spiral_range_turfs(i + 1, centre)))
            {
                var flame_tile = Dm.locate<obj_effect_hotspot>(nearby_turf.contents) ?? Dm.@new<obj_effect_hotspot>(nearby_turf);
                flame_tile.alpha = 125;
                nearby_turf.hotspot_expose(750, 50, 1);
                foreach (mob_living fried_living in Dm.each<mob_living>(nearby_turf.contents))
                {
                    if (fried_living == owner)
                        continue;
                    await fried_living.apply_damage(5, BURN);
                }
            }

            await stoplag(0.3f * SECONDS);
        }
    }
}

// Currently unused - releases streams of fire around the caster.
// tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:116
public partial class datum_action_cooldown_spell_pointed_ash_beams : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:122
    public override DmTask<object> is_valid_target(atom cast_on = null) => DmTask<object>.FromResult(TRUE);

    // tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:125
    public override async DmTask<object> cast(atom target = null)
    {
        object dot = await base.cast(target);
        foreach (float offset in new float[] { -25, -10, 0, 10, 25 })
            Waiting.Detach(fire_line(owner, line_target(offset, flame_line_length, target, owner)));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:131
    public virtual DmList line_target(float offset, float range, atom at, atom user)
    {
        turf user_loc = get_turf(user);
        if (at == null)
            return null;
        float angle = ATAN2(at.x - user_loc.x, at.y - user_loc.y) + offset;
        turf T = get_turf(user);
        for (int i = 1; i <= range; i++)
        {
            turf check = locate(user_loc.x + cos(angle) * i, user_loc.y + sin(angle) * i, user_loc.z);
            if (check == null)
                break;
            T = check;
        }
        return Dm.sub(get_line(user_loc, T), user_loc) as DmList;
    }

    // tg: code/modules/antagonists/heretic/magic/ash_ascension.dm:144
    public virtual async DmTask fire_line(atom source = null, DmList turfs = null)
    {
        DmList hit_list = Dm.list();
        foreach (turf T in Dm.each<turf>(turfs))
        {
            if (isclosedturf(T))
                break;

            foreach (mob_living L in Dm.each<mob_living>(T.contents))
            {
                if (Dm.truthy(L.can_block_magic()))
                {
                    L.visible_message(span_danger(I18n.T(Tx.the_spell_bounces_off_of, L)), span_danger(I18n.T(Tx.the_spell_bounces_off_of_you)));
                    continue;
                }
                if (Dm.@in(L, hit_list) || L == source)
                    continue;
                Dm.append(hit_list, L);
                await L.adjust_fire_loss(20);
                to_chat(L, span_userdanger(I18n.T(Tx.youre_hit_by_s_eldritch_flames, source)));
            }

            Dm.@new<obj_effect_hotspot>(T);
            T.hotspot_expose(700, 50, 1);
            // deals damage to mechs
            foreach (obj_vehicle_sealed_mecha M in Dm.each<obj_vehicle_sealed_mecha>(T.contents))
            {
                if (Dm.@in(M, hit_list))
                    continue;
                Dm.append(hit_list, M);
                await M.take_damage(45, BURN, MELEE, 1);
            }
            await sleep(0.15f * SECONDS);
        }
    }
}
