// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/flesh_ascension.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/flesh_ascension.dm:1
public partial class datum_action_cooldown_spell_shapeshift_shed_human_form : datum_action_cooldown_spell_shapeshift
{
    // tg: code/modules/antagonists/heretic/magic/flesh_ascension.dm:25
    public override async DmTask<object> do_shapeshift(mob_living caster = null)
    {
        // When we transform into the worm, everyone nearby gets freaked out
        foreach (mob_living_carbon_human nearby_human in Dm.each<mob_living_carbon_human>(view(scare_radius, caster)))
        {
            if (IS_HERETIC_OR_MONSTER(nearby_human) || nearby_human == caster)
                continue;

            // 25% chance to cause a trauma
            if (prob(25))
            {
                var traumas = Dm.list();
                Dm.append(ref traumas, subtypesof(typeof(datum_brain_trauma_mild)));
                Dm.append(ref traumas, subtypesof(typeof(datum_brain_trauma_severe)));
                await nearby_human.gain_trauma(pick(traumas), TRAUMA_RESILIENCE_LOBOTOMY);
            }
            // And a negative moodlet
            await nearby_human.add_mood_event("gates_of_mansus", typeof(datum_mood_event_gates_of_mansus));
        }

        return await base.do_shapeshift(caster);
    }

    // tg: code/modules/antagonists/heretic/magic/flesh_ascension.dm:36
    public override object do_unshapeshift(mob_living caster = null)
    {
        if (caster is mob_living_basic_heretic_summon_armsy armsy)
            segment_length = armsy.get_length() - 1; // Don't count the head

        return base.do_unshapeshift(caster);
    }

    // tg: code/modules/antagonists/heretic/magic/flesh_ascension.dm:42
    public override object create_shapeshift_mob(atom loc = null)
    {
        return Dm.@new(shapeshift_type, loc, TRUE, segment_length);
    }
}
