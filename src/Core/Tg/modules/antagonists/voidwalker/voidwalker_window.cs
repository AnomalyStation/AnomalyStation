// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/voidwalker/voidwalker_window.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the void-smeared window a voidwalker turns a wall into, with its purple tint and dark goop particles. The var
// block and the particles are generated.

// tg: code/modules/antagonists/voidwalker/voidwalker_window.dm:1
public partial class obj_structure_window_fulltile_voidwalker : obj_structure_window_fulltile
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_window.dm:8
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        spooky_particles = Dm.@new<obj_effect_abstract_particle_holder>(this, typeof(particles_void_window));
        Waiting.NoSleep(add_atom_colour("#642a949d", FIXED_COLOUR_PRIORITY));
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_window.dm:13
    public override object Destroy(float? force = null)
    {
        object dot = base.Destroy(force);
        QDEL_NULL(ref spooky_particles);
        return dot;
    }
}
