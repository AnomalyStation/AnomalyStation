// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/wizard/imp_antag.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * ## Imps
 *
 * Imps used to be summoned by a devil ascending to their final form, but now they're just
 * kinda sitting in limbo... Well, whatever! They're kinda cool anyways!
 * Nothing in tg gives this datum (an admin may, by the datum's path).
 */
// tg: code/modules/antagonists/wizard/imp_antag.dm:8
public partial class datum_antagonist_imp : datum_antagonist
{
    // tg: code/modules/antagonists/wizard/imp_antag.dm:15
    public override async DmTask on_gain()
    {
        await base.on_gain();
        give_objectives();
    }

    // tg: code/modules/antagonists/wizard/imp_antag.dm:19
    public virtual void give_objectives()
    {
        var newobjective = Dm.@new<datum_objective>();
        newobjective.explanation_text = I18n.T("Try to get a promotion to a higher devilish rank.");
        newobjective.owner = owner;
        objectives.Add(newobjective);
    }

    // tg: code/modules/antagonists/wizard/imp_antag.dm:25
    public override DmTask<object> ui_static_data(mob user = null) => DmTask<object>.FromResult(
        Dm.list(
            Dm.kv("fluff", I18n.T("You're an Imp, a lesser being of congealed sin summoned to serve the hierarchy of hell.")),
            Dm.kv("objectives", get_objectives())));
}
