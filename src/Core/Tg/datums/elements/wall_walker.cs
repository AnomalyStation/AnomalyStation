// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/wall_walker.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// This element will allow the mob it's attached to to pass through a specified type of wall, and drag anything through it.
// tg: code/datums/elements/wall_walker.dm:2
public partial class datum_element_wall_walker : datum_element
{
    // tg: code/datums/elements/wall_walker.dm:11
    [DmParams("target", "wall_type", "or_trait")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (!isliving(target))
            return ELEMENT_INCOMPATIBLE;

        wall_type = Dm.arg(__extra, 0) as Type ?? typeof(turf_closed_wall);
        or_trait = Dm.arg(__extra, 1);
        RegisterSignal(target, COMSIG_LIVING_WALL_BUMP, nameof(try_pass_wall));
        RegisterSignal(target, COMSIG_LIVING_WALL_EXITED, nameof(exit_wall));
        return dot;
    }

    // tg: code/datums/elements/wall_walker.dm:24
    public override object Detach(datum source = null, params object[] __extra)
    {
        UnregisterSignal(source, Dm.list(COMSIG_LIVING_WALL_BUMP, COMSIG_LIVING_WALL_EXITED));
        return base.Detach(source, __extra);
    }

    /// If the wall is of the proper type, pass into it and keep hold on whatever you're pulling
    // tg: code/datums/elements/wall_walker.dm:29
    [SignalHandler]
    public virtual void try_pass_wall(mob_living passing_mob = null, turf_closed bumped_wall = null)
    {
        if (wall_type != null && !wall_type.IsInstanceOfType(bumped_wall))
            return;

        if (Dm.truthy(or_trait) && !HAS_TRAIT(bumped_wall, or_trait))
            return;

        atom_movable stored_pulling = passing_mob.pulling;
        if (stored_pulling != null) //force whatever you're pulling to come with you
        {
            Waiting.NoSleep(stored_pulling.setDir(get_dir(stored_pulling.loc, passing_mob.loc)));
            Waiting.NoSleep(stored_pulling.forceMove(passing_mob.loc));
        }
        Waiting.NoSleep(passing_mob.forceMove(bumped_wall));

        if (stored_pulling != null) //don't drop them because we went into a wall
            Waiting.NoSleep(passing_mob.start_pulling(stored_pulling, supress_message: TRUE));
    }

    /// If the wall is of the proper type, pull whatever you're pulling into it
    // tg: code/datums/elements/wall_walker.dm:46
    [SignalHandler]
    public virtual void exit_wall(mob_living passing_mob = null, turf_closed exited_wall = null)
    {
        if (wall_type == null || !wall_type.IsInstanceOfType(exited_wall))
            return;

        atom_movable stored_pulling = passing_mob.pulling;
        if (stored_pulling == null)
            return;

        Waiting.NoSleep(stored_pulling.setDir(get_dir(stored_pulling.loc, passing_mob.loc)));
        Waiting.NoSleep(stored_pulling.forceMove(exited_wall));
        Waiting.NoSleep(passing_mob.start_pulling(stored_pulling, supress_message: TRUE));
    }
}
