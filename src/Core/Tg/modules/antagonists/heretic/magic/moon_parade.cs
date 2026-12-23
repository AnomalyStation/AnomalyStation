// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/moon_parade.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_moon_parade;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/moon_parade.dm:23
public partial class obj_projectile_moon_parade : obj_projectile
{
    // tg: code/modules/antagonists/heretic/magic/moon_parade.dm:38
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        soundloop = Dm.@new<datum_looping_sound_moon_parade>(this, TRUE);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/moon_parade.dm:42
    public override async DmTask<object> prehit_pierce(atom A = null)
    {
        if (!isliving(firer) || !isliving(A))
            return await base.prehit_pierce(A);

        var caster = (mob_living)firer;
        var victim = (mob_living)A;

        if (caster == victim)
            return PROJECTILE_PIERCE_PHASE;

        if (caster.mind == null)
            return PROJECTILE_PIERCE_HIT;

        var monster = victim.mind?.has_antag_datum(typeof(datum_antagonist_heretic_monster)) as datum_antagonist_heretic_monster;
        if (monster?.master == caster.mind)
            return PROJECTILE_PIERCE_PHASE;

        var lunatic = victim.mind?.has_antag_datum(typeof(datum_antagonist_lunatic)) as datum_antagonist_lunatic;
        if (lunatic?.ascended_heretic == caster.mind)
            return PROJECTILE_PIERCE_PHASE;

        // Anti-magic destroys the projectile for consistency and counterplay
        if (Dm.truthy(victim.can_block_magic(MAGIC_RESISTANCE_MOON)))
        {
            visible_message(span_warning(I18n.T(Tx.the_parade_hits_and_a_sudden_wave, victim)));
            return PROJECTILE_DELETE_WITHOUT_HITTING;
        }

        return await base.prehit_pierce(A);
    }

    // tg: code/modules/antagonists/heretic/magic/moon_parade.dm:68
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        object dot = await base.on_hit(target, blocked, pierce_hit);
        if (Dm.eq(dot, BULLET_ACT_BLOCK) || !isliving(target))
            return dot;

        var victim = (mob_living)target;

        if (!was_hit_already(victim))
        {
            await victim.apply_status_effect(typeof(datum_status_effect_moon_parade), this);
            Dm.append(mobs_hit, WEAKREF(victim));
        }

        await victim.add_mood_event("Moon Insanity", typeof(datum_mood_event_moon_insanity));
        await victim.cause_hallucination(typeof(datum_hallucination_delusion_preset_moon), name);
        await victim.mob_mood.adjust_sanity(-20);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/moon_parade.dm:83
    public virtual bool was_hit_already(mob_living victim = null)
    {
        foreach (datum_weakref reference in Dm.each_cast<datum_weakref>(mobs_hit))
        {
            if (reference.resolve() == victim)
                return true;
        }
        return false;
    }

    // tg: code/modules/antagonists/heretic/magic/moon_parade.dm:90
    public override object Destroy(float? force = null)
    {
        mobs_hit.Cut();
        soundloop.stop();
        return base.Destroy(force);
    }
}
