// Translated from tgstation (snapshot 1d99bd7f): code/game/turfs/closed/wall/material_walls.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_turfs_closed_wall_material_walls;

namespace Anomaly.Core.Tg;

// The whole file: the material wall breaks into the sheets of its materials and names them in its description. The var block
// is generated.

// tg: code/game/turfs/closed/wall/material_walls.dm:1
public partial class turf_closed_wall_material : turf_closed_wall
{
    // tg: code/game/turfs/closed/wall/material_walls.dm:14
    public override async DmTask<object> break_wall()
    {
        foreach (object i in Dm.each(custom_materials))
        {
            datum_material M = (datum_material)i;
            Dm.@new(M.sheet_type, this, FLOOR(Dm.num(custom_materials[M]) / SHEET_MATERIAL_AMOUNT, 1));
        }
        await DmTask.CompletedTask;
        return Dm.@new(girder_type, this);
    }

    // tg: code/game/turfs/closed/wall/material_walls.dm:20
    public override async DmTask devastate_wall()
    {
        foreach (object i in Dm.each(custom_materials))
        {
            datum_material M = (datum_material)i;
            Dm.@new(M.sheet_type, this, FLOOR(Dm.num(custom_materials[M]) / SHEET_MATERIAL_AMOUNT, 1));
        }
        await DmTask.CompletedTask;
    }

    // tg: code/game/turfs/closed/wall/material_walls.dm:25
    public override async DmTask finalize_material_effects(DmList materials = null)
    {
        await base.finalize_material_effects(materials);
        desc = I18n.Kept(Tx.a_huge_chunk_of_used_to_separate, get_material_english_list(materials));
    }
}
