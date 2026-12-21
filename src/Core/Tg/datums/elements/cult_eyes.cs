// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/cult_eyes.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Applies and removes the glowing cult eyes
// tg: code/datums/elements/cult_eyes.dm:6
public partial class datum_element_cult_eyes : datum_element
{
    // tg: code/datums/elements/cult_eyes.dm:8
    [DmParams("target", "initial_delay")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object initial_delay = Dm.arg(__extra, 0) ?? 20 * SECONDS;
        object dot = await base.Attach(target, __extra);
        if (target is not mob_living)
            return ELEMENT_INCOMPATIBLE;

        // Register signals for mob transformation to prevent premature halo removal
        RegisterSignals(target, Dm.list(COMSIG_CHANGELING_TRANSFORM, COMSIG_MONKEY_HUMANIZE, COMSIG_HUMAN_MONKEYIZE), nameof(set_eyes));
        _addtimer(Dm.@new<datum_callback>(this, nameof(set_eyes), target), Dm.num(initial_delay), file: "code/datums/elements/cult_eyes.dm", line: 15);
        return dot;
    }

    /// Changes the eye color, and adds the glowing eye trait to the mob.
    // tg: code/datums/elements/cult_eyes.dm:21
    public virtual void set_eyes(mob_living target = null)
    {
        if (!Dm.truthy(IS_CULTIST(target)))
        {
            target.RemoveElement(typeof(datum_element_cult_eyes));
            return;
        }

        ADD_TRAIT(target, TRAIT_UNNATURAL_RED_GLOWY_EYES, CULT_TRAIT);
        if (!ishuman(target))
            return;
        var human_parent = (mob_living_carbon_human)target;
        Waiting.NoSleep(human_parent.add_eye_color(BLOODCULT_EYE, EYE_COLOR_CULT_PRIORITY));
        Waiting.NoSleep(human_parent.update_eyes());
    }

    /// Removes the eye color, and trait from the mob
    // tg: code/datums/elements/cult_eyes.dm:37
    public override object Detach(datum source = null, params object[] __extra)
    {
        var target = (mob_living)source;
        REMOVE_TRAIT(target, TRAIT_UNNATURAL_RED_GLOWY_EYES, CULT_TRAIT);
        if (ishuman(target))
        {
            var human_parent = (mob_living_carbon_human)target;
            Waiting.NoSleep(human_parent.remove_eye_color(EYE_COLOR_CULT_PRIORITY));
            Waiting.NoSleep(human_parent.update_eyes());
        }
        UnregisterSignal(target, Dm.list(COMSIG_CHANGELING_TRANSFORM, COMSIG_HUMAN_MONKEYIZE, COMSIG_MONKEY_HUMANIZE));
        return base.Detach(source, __extra);
    }
}
