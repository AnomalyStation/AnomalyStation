// Translated from tgstation (snapshot 1d99bd7f): code/__DEFINES/lighting.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// PARTIAL: only the emissive colour matrices (the function-like macros and their cached globals) translated; the file's
// plain #defines are generated (Defines).

public static partial class GlobalProcs
{
    // tg: code/__DEFINES/lighting.dm:88  #define _EMISSIVE_COLOR(val) list(0,0,0,0, 0,0,0,0, 0,0,0,0, 0,0,0,1, val,0,0,0)
    public static DmList _EMISSIVE_COLOR(float val) => Dm.list(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, val, 0, 0, 0);

    // tg: code/__DEFINES/lighting.dm:89  #define _EMISSIVE_COLOR_NO_BLOOM(val) list(0,0,0,0, 0,0,0,0, 0,0,0,0, 0,0,0,1, 0,val,0,0)
    public static DmList _EMISSIVE_COLOR_NO_BLOOM(float val) => Dm.list(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, val, 0, 0);

    // tg: code/__DEFINES/lighting.dm:90  #define _SPECULAR_COLOR(val) list(0,0,0,0, 0,0,0,0, 0,0,0,0, 0,0,0,1, 0,0,val,0)
    public static DmList _SPECULAR_COLOR(float val) => Dm.list(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, val, 0);

    // tg: code/__DEFINES/lighting.dm:114  #define _EM_BLOCK_COLOR(val) list(0,0,0,0, 0,0,0,0, 0,0,0,0, 0,0,0,val, 0,0,0,0)
    public static DmList _EM_BLOCK_COLOR(float val) => Dm.list(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, val, 0, 0, 0, 0);
}

public partial class datum_controller_global_vars
{
    /// A globally cached version of [EMISSIVE_COLOR] for quick access.
    // tg: code/__DEFINES/lighting.dm:96  GLOBAL_LIST_INIT(emissive_color, EMISSIVE_COLOR)
    public DmList emissive_color;
    // tg: code/__DEFINES/lighting.dm:97  GLOBAL_LIST_INIT(emissive_color_no_bloom, EMISSIVE_COLOR_NO_BLOOM)
    public DmList emissive_color_no_bloom;
    // tg: code/__DEFINES/lighting.dm:98  GLOBAL_LIST_INIT(specular_color, SPECULAR_COLOR)
    public DmList specular_color;
    /// A globally cached version of [EM_BLOCK_COLOR] for quick access.
    // tg: code/__DEFINES/lighting.dm:118  GLOBAL_LIST_INIT(em_block_color, EM_BLOCK_COLOR)
    public DmList em_block_color;
    /// A globally cached version of [EM_MASK_MATRIX] for quick access.
    // tg: code/__DEFINES/lighting.dm:126  GLOBAL_LIST_INIT(em_mask_matrix, EM_MASK_MATRIX)
    public DmList em_mask_matrix;

    // tg: code/__DEFINES/lighting.dm:96  (GLOBAL_MANAGED(emissive_color, EMISSIVE_COLOR), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalemissive_color()
    {
        emissive_color = _EMISSIVE_COLOR(1);
        Dm.append(ref gvars_datum_init_order, "emissive_color");
    }

    // tg: code/__DEFINES/lighting.dm:97
    public virtual void InitGlobalemissive_color_no_bloom()
    {
        emissive_color_no_bloom = _EMISSIVE_COLOR_NO_BLOOM(1);
        Dm.append(ref gvars_datum_init_order, "emissive_color_no_bloom");
    }

    // tg: code/__DEFINES/lighting.dm:98
    public virtual void InitGlobalspecular_color()
    {
        specular_color = _SPECULAR_COLOR(1);
        Dm.append(ref gvars_datum_init_order, "specular_color");
    }

    // tg: code/__DEFINES/lighting.dm:118
    public virtual void InitGlobalem_block_color()
    {
        em_block_color = _EM_BLOCK_COLOR(1);
        Dm.append(ref gvars_datum_init_order, "em_block_color");
    }

    // tg: code/__DEFINES/lighting.dm:126  #define EM_MASK_MATRIX list(0,0,0,1/3, 0,0,0,1/3, 0,0,0,1/3, 0,0,0,0, 1,1,1,0)
    public virtual void InitGlobalem_mask_matrix()
    {
        em_mask_matrix = Dm.list(0, 0, 0, Dm.div(1, 3), 0, 0, 0, Dm.div(1, 3), 0, 0, 0, Dm.div(1, 3), 0, 0, 0, 0, 1, 1, 1, 0);
        Dm.append(ref gvars_datum_init_order, "em_mask_matrix");
    }
}
