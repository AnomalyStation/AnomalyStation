// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/projectile_instance_drop.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: a projectile that carries an atom and drops it where it lands (the ballista's spears). The var block is generated
// (D111).

/// Similar to the projectile drop element but holds an instance of an atom instead
// tg: code/datums/components/projectile_instance_drop.dm:2
public partial class datum_component_projectile_instance_drop : datum_component
{
    // tg: code/datums/components/projectile_instance_drop.dm:6
    [DmParams("dropped_atom")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        var dropped_atom = Dm.arg<atom_movable>(__extra, 0);
        if (!isprojectile(parent))
            return COMPONENT_INCOMPATIBLE;
        if (dropped_atom == null)
        {
            stack_trace(Dm.text("[] created with no atom to drop.", type), "code/datums/components/projectile_instance_drop.dm", 10);
            return COMPONENT_INCOMPATIBLE;
        }
        this.dropped_atom = dropped_atom;
        return null;
    }

    // tg: code/datums/components/projectile_instance_drop.dm:14
    public override async DmTask RegisterWithParent()
    {
        await dropped_atom.forceMove(parent as atom);
        RegisterSignal(parent, COMSIG_PROJECTILE_RANGE_OUT, nameof(drop_item));
        RegisterSignal(parent, COMSIG_PROJECTILE_SELF_ON_HIT, nameof(on_projectile_hit));
        RegisterSignals(dropped_atom, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_QDELETING), nameof(on_instance_left));
    }

    // tg: code/datums/components/projectile_instance_drop.dm:20
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        UnregisterSignal(parent, Dm.list(COMSIG_PROJECTILE_RANGE_OUT, COMSIG_PROJECTILE_SELF_ON_HIT));
        if (dropped_atom != null)
        {
            UnregisterSignal(dropped_atom, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_QDELETING));
            QDEL_NULL(ref dropped_atom); // If it left our atom's contents then this is a null reference, if it didn't then it's fucked I guess
        }
    }

    // tg: code/datums/components/projectile_instance_drop.dm:26
    public override object Destroy(float? force = null)
    {
        dropped_atom = null;
        return base.Destroy(force);
    }

    /// When we hit something check if we should hit the floor
    // tg: code/datums/components/projectile_instance_drop.dm:31
    public virtual void on_projectile_hit(obj_projectile source = null, atom_movable firer = null, atom target = null, object angle = null, object hit_limb_zone = null, object blocked = null, object pierce_hit = null, params object[] __extra)
    {
        if (Dm.num(blocked) < 100 && !Dm.truthy(pierce_hit))
            drop_item(source);
    }

    /// Drop item to ground
    // tg: code/datums/components/projectile_instance_drop.dm:37
    public virtual void drop_item(obj_projectile source = null, params object[] __extra)
    {
        var drop_turf = source.drop_location() as turf;
        atom_movable dropping = dropped_atom;
        Waiting.NoSleep(dropping.forceMove(drop_turf));
        if (dropping is obj_item item_dropped)
            item_dropped.do_drop_animation(drop_turf);
    }

    /// If our projectile exits our contents then remove the component
    // tg: code/datums/components/projectile_instance_drop.dm:47
    public virtual void on_instance_left(params object[] __extra)
    {
        dropped_atom = null;
        qdel(this);
    }
}
