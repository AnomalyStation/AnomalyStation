// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/banned_from_space.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: a voided victim stepping into space is sent back to one of the last tiles it walked. The var block is generated.

/// Following recent tomfoolery, we've decided to ban you from space.
// tg: code/datums/components/banned_from_space.dm:2
public partial class datum_component_banned_from_space : datum_component
{
    // tg: code/datums/components/banned_from_space.dm:9
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        if (!ismovable(parent))
            return COMPONENT_INCOMPATIBLE;

        RegisterSignal(parent, COMSIG_ATOM_ENTERING, nameof(check_if_space));
        return null;
    }

    // tg: code/datums/components/banned_from_space.dm:15
    [SignalHandler]
    public virtual void check_if_space(atom source = null, atom new_location = null)
    {
        if (!isturf(new_location))
            return;

        if (isspaceturf(new_location))
            Waiting.Detach(send_back(parent as atom_movable));

        else
        {
            Dm.append(ref tiles, new_location);
            if (Dm.length(tiles) > max_tile_list_size)
                tiles.Cut(1, 2);
        }
    }

    // tg: code/datums/components/banned_from_space.dm:28
    public virtual async DmTask send_back(atom_movable parent = null)
    {
        object new_turf;

        if (Dm.length(tiles) > 0)
        {
            new_turf = tiles[1];
            Dm.@new<obj_effect_temp_visual_portal_animation>(parent.loc, new_turf, parent);
        }
        else
            new_turf = get_random_station_turf();

        await parent.forceMove(new_turf as atom);
    }
}
