// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/cult_other.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

public static partial class GlobalProcs
{
    ///Returns whether the given mob is convertable to the blood cult
    // tg: code/modules/antagonists/cult/cult_other.dm:15
    public static object is_convertable_to_cult(mob_living target = null, datum_team_cult specific_cult = null)
    {
        if (target == null)
            return FALSE;
        if (target.mind == null)
            return FALSE;

        // tg disables the client check under TESTING; GET_CLIENT also sees a mock client (a dummy player of the tests)
        if (!Dm.truthy(GET_CLIENT(target)))
            return FALSE;

        if (ishuman(target) && Dm.truthy(target.mind.holy_role))
            return FALSE;
        if (specific_cult != null && Dm.truthy(specific_cult.is_sacrifice_target(target.mind)))
            return FALSE;
        var master = target.mind.enslaved_to?.resolve() as mob_living;
        if (master != null && !Dm.truthy(IS_CULTIST(master)))
            return FALSE;
        if (IS_HERETIC_OR_MONSTER(target))
            return FALSE;
        if (HAS_MIND_TRAIT(target, TRAIT_UNCONVERTABLE) || issilicon(target) || isbot(target) || isdrone(target))
            return FALSE; //can't convert machines, shielded, or braindead
        return TRUE;
    }
}

// tg: code/modules/antagonists/cult/cult_other.dm:1
public partial class datum_outfit_cultist : datum_outfit
{
    // tg: code/modules/antagonists/cult/cult_other.dm:9
    public override async DmTask post_equip(mob_living_carbon_human equipped = null, float? visuals_only = null)
    {
        await equipped.set_eye_color(BLOODCULT_EYE);
        await equipped.update_eyes();
    }
}
