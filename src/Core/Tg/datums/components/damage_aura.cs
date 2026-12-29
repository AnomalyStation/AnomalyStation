// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/damage_aura.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file. The var block is generated.

/// Applies a status effect and deals damage to people in the area.
/// Will deal more damage the more people are present.
// tg: code/datums/components/damage_aura.dm:5
public partial class datum_component_damage_aura : datum_component
{
    private const float DAMAGE_EFFECT_COOLDOWN = 1 * SECONDS; // tg: code/datums/components/damage_aura.dm:1

    // tg: code/datums/components/damage_aura.dm:52
    [DmParams("range", "requires_visibility", "brute_damage", "burn_damage", "toxin_damage", "suffocation_damage", "stamina_damage", "blood_damage", "organ_damage", "simple_damage", "immune_factions", "damage_message", "message_probability", "current_owner")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        if (!isatom(parent))
            return COMPONENT_INCOMPATIBLE;

        START_PROCESSING(SSaura, this);

        this.range = Dm.num_or_null(Dm.arg(__extra, 0) ?? 5f);
        this.requires_visibility = Dm.num(Dm.arg(__extra, 1) ?? TRUE);
        this.brute_damage = Dm.num(Dm.arg(__extra, 2) ?? 0f);
        this.burn_damage = Dm.num(Dm.arg(__extra, 3) ?? 0f);
        this.toxin_damage = Dm.num(Dm.arg(__extra, 4) ?? 0f);
        this.suffocation_damage = Dm.num(Dm.arg(__extra, 5) ?? 0f);
        this.stamina_damage = Dm.num(Dm.arg(__extra, 6) ?? 0f);
        this.blood_damage = Dm.num(Dm.arg(__extra, 7) ?? 0f);
        this.organ_damage = Dm.arg(__extra, 8) as DmList;
        this.simple_damage = Dm.num(Dm.arg(__extra, 9) ?? 0f);
        this.immune_factions = Dm.arg(__extra, 10) as DmList;
        this.damage_message = Dm.arg(__extra, 11);
        this.message_probability = Dm.num(Dm.arg(__extra, 12) ?? 0f);
        this.current_owner = WEAKREF(Dm.arg(__extra, 13) as mob_living) as datum_weakref;
        await DmTask.CompletedTask;
        return null;
    }

    // tg: code/datums/components/damage_aura.dm:85
    public override object Destroy(float? force = null)
    {
        STOP_PROCESSING(SSaura, this);
        return base.Destroy(force);
    }

    /// The requirements for the mob to be effected by the damage aura.
    // tg: code/datums/components/damage_aura.dm:90
    public virtual object check_requirements(mob_living target_mob = null)
    {
        if (target_mob.stat == DEAD || Dm.truthy(target_mob.has_faction(immune_factions)))
            return TRUE;
        return FALSE;
    }

    /// What effect the damage aura has if it has an owner.
    // tg: code/datums/components/damage_aura.dm:96
    public virtual void owner_effect(mob_living owner_mob = null, float seconds_per_tick = 0)
    {
        bool need_mob_update = false;
        need_mob_update |= Dm.truthy(Waiting.NoSleep(owner_mob.adjust_stamina_loss(-20 * seconds_per_tick, updating_stamina: FALSE)));
        need_mob_update |= Dm.truthy(Waiting.NoSleep(owner_mob.adjust_brute_loss(-1 * seconds_per_tick, updating_health: FALSE)));
        need_mob_update |= Dm.truthy(Waiting.NoSleep(owner_mob.adjust_fire_loss(-1 * seconds_per_tick, updating_health: FALSE)));
        need_mob_update |= Dm.truthy(Waiting.NoSleep(owner_mob.adjust_tox_loss(-1 * seconds_per_tick, updating_health: FALSE, forced: TRUE)));
        need_mob_update |= Dm.truthy(Waiting.NoSleep(owner_mob.adjust_oxy_loss(-1 * seconds_per_tick, updating_health: FALSE)));

        owner_mob.adjust_blood_volume(2 * seconds_per_tick, maximum: BLOOD_VOLUME_NORMAL);

        if (need_mob_update)
            Waiting.NoSleep(owner_mob.updatehealth());
    }

    // tg: code/datums/components/damage_aura.dm:111
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        float spt = Dm.num(seconds_per_tick);
        bool should_show_effect = last_damage_effect_time <= world.time; // COOLDOWN_FINISHED (__DEFINES/cooldowns.dm:113), inline
        if (should_show_effect)
            last_damage_effect_time = world.time + DAMAGE_EFFECT_COOLDOWN; // COOLDOWN_START, inline

        DmList to_damage = Dm.list();
        if (Dm.truthy(requires_visibility))
        {
            foreach (mob_living candidate in Dm.each<mob_living>(view(range, parent)))
                Dm.append(ref to_damage, candidate);
        }
        else
        {
            foreach (mob_living candidate in Dm.each<mob_living>(Builtins.range_through_floors(range, parent)))
                Dm.append(ref to_damage, candidate);
        }

        foreach (mob_living candidate in Dm.each<mob_living>(to_damage))
        {
            var owner = current_owner?.resolve() as mob_living;
            if (owner != null && owner == candidate)
            {
                owner_effect(owner, spt);
                continue;
            }
            if (Dm.truthy(check_requirements(candidate)))
                continue;
            if (Dm.num(candidate.health) < Dm.num(candidate.maxHealth))
                Dm.@new<obj_effect_temp_visual_cosmic_gem>(get_turf(candidate));

            if (damage_message != null && prob(message_probability))
                to_chat(candidate, damage_message);

            if (iscarbon(candidate) || issilicon(candidate) || isbasicmob(candidate))
            {
                Waiting.NoSleep(candidate.adjust_brute_loss(brute_damage * spt, updating_health: FALSE));
                Waiting.NoSleep(candidate.adjust_fire_loss(burn_damage * spt, updating_health: FALSE));
            }

            if (iscarbon(candidate))
            {
                Waiting.NoSleep(candidate.adjust_tox_loss(toxin_damage * spt, updating_health: FALSE));
                Waiting.NoSleep(candidate.adjust_oxy_loss(suffocation_damage * spt, updating_health: FALSE));
                Waiting.NoSleep(candidate.adjust_stamina_loss(stamina_damage * spt, updating_stamina: FALSE));

                foreach (object organ in Dm.each(organ_damage))
                    Waiting.NoSleep(candidate.adjust_organ_loss(organ, Dm.num(organ_damage[organ]) * spt));
            }

            if (isanimal_or_basicmob(candidate))
                Waiting.NoSleep(candidate.adjust_brute_loss(simple_damage * spt, updating_health: FALSE));

            candidate.adjust_blood_volume(blood_damage * spt, minimum: BLOOD_VOLUME_SURVIVE);

            Waiting.NoSleep(candidate.updatehealth());
        }
        return null;
    }
}
