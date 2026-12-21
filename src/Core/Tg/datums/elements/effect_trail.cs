// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/effect_trail.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the trail and the cosmic field trails of the heretic's Path of Cosmos.

/// An element used for making a trail of effects appear behind a movable atom when it moves.
// tg: code/datums/elements/effect_trail.dm:6
public partial class datum_element_effect_trail : datum_element
{
    // tg: code/datums/elements/effect_trail.dm:12
    [DmParams("target", "chosen_effect")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (!ismovable(target))
            return ELEMENT_INCOMPATIBLE;
        RegisterSignal(target, COMSIG_MOVABLE_MOVED, nameof(generate_effect));
        this.chosen_effect = Dm.arg(__extra, 0) as Type ?? typeof(obj_effect_forcefield_cosmic_field);
        return dot;
    }

    // tg: code/datums/elements/effect_trail.dm:19
    public override object Detach(datum source = null, params object[] __extra)
    {
        UnregisterSignal(source, COMSIG_MOVABLE_MOVED);
        return base.Detach(source, __extra);
    }

    /// Generates an effect
    // tg: code/datums/elements/effect_trail.dm:24
    [SignalHandler]
    public virtual void generate_effect(atom_movable target_object = null)
    {
        if (get_turf(target_object) is not turf_open open_turf)
            return;
        Dm.@new(chosen_effect, open_turf);
    }
}

/// If we are a cosmic heretic, this will return the appropriate effect trail based on our passive level. returns the default trail otherwise
// tg: code/datums/elements/effect_trail.dm:32
public static partial class GlobalProcs
{
    public static Type cosmic_trail_based_on_passive(mob_living source = null)
    {
        if (isstargazer(source))
            return typeof(datum_element_effect_trail_cosmic_field_antiprojectile);
        var cosmic_passive = source.has_status_effect(typeof(datum_status_effect_heretic_passive_cosmic)) as datum_status_effect_heretic_passive_cosmic;
        if (cosmic_passive == null)
            return typeof(datum_element_effect_trail_cosmic_field);
        if (Dm.eq(cosmic_passive.passive_level, 3))
            return typeof(datum_element_effect_trail_cosmic_field_antiprojectile);
        if (Dm.eq(cosmic_passive.passive_level, 2))
            return typeof(datum_element_effect_trail_cosmic_field_antiexplosion);
        return typeof(datum_element_effect_trail);
    }
}

// tg: code/datums/elements/effect_trail.dm:45  Cosmic field subtype which applies any upgrades
public partial class datum_element_effect_trail_cosmic_field : datum_element_effect_trail
{
    // tg: code/datums/elements/effect_trail.dm:49
    [DmParams("target", "chosen_effect")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (!ispath(chosen_effect, typeof(obj_effect_forcefield_cosmic_field)))
            stack_trace("Tried to attach a cosmic_field effect trail with a non-cosmic field as the chosen effect", "code/datums/elements/effect_trail.dm", 52);
        return dot;
    }

    // tg: code/datums/elements/effect_trail.dm:54
    [SignalHandler]
    public override void generate_effect(atom_movable target_object = null)
    {
        if (get_turf(target_object) is not turf_open open_turf)
            return;
        var new_field = Dm.@new(chosen_effect, open_turf) as obj_effect_forcefield_cosmic_field;
        if (Dm.truthy(prevents_explosions))
            new_field.prevents_explosions();
        if (Dm.truthy(slows_projectiles))
            new_field.slows_projectiles__proc();
    }
}
