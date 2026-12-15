// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_map.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Some various defines used in the heretic sacrifice map. The var blocks (the landmarks' paths, the very dim lights, the gates'
// names and sounds) are generated.

public partial class datum_controller_global_vars
{
    /// A global assoc list of all landmarks that denote a heretic sacrifice location. [string heretic path] = [landmark].
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_map.dm:4  GLOBAL_LIST_EMPTY(heretic_sacrifice_landmarks)
    public DmList heretic_sacrifice_landmarks;

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_map.dm:4  (GLOBAL_MANAGED(heretic_sacrifice_landmarks, list()), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalheretic_sacrifice_landmarks()
    {
        heretic_sacrifice_landmarks = Dm.list();
        Dm.append(ref gvars_datum_init_order, "heretic_sacrifice_landmarks");
    }
}

/// Lardmarks meant to designate where heretic sacrifices are sent.
// tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_map.dm:7
public partial class obj_effect_landmark_heretic : obj_effect_landmark
{
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_map.dm:13
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        GLOB.heretic_sacrifice_landmarks[for_heretic_path] = this;
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_map.dm:17
    public override object Destroy(float? force = null)
    {
        GLOB.heretic_sacrifice_landmarks[for_heretic_path] = null;
        return base.Destroy(force);
    }
}

// Rooms for where heretic sacrifices send people.
// tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_map.dm:63
public partial class area_centcom_heretic_sacrifice : area_centcom
{
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_map.dm:71
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        if (!Dm.truthy(ambientsounds))
            ambientsounds = Dm.add(GLOB.ambience_assoc[ambience_index], Dm.resource("sound/ambience/misc/ambiatm1.ogg")) as DmList;
        return base.Initialize(mapload, __extra);
    }
}
