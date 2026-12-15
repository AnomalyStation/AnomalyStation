// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/voidwalker/sunwalkers.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the sunwalker's antagonist datum (admin-made; its info window is AntagInfoSunwalker) and its fluff objective. The
// var blocks are generated.

/// Space antagonist that murders everyone in space and nearby it using the power of loads of fire
// tg: code/modules/antagonists/voidwalker/sunwalkers.dm:2
public partial class datum_antagonist_sunwalker : datum_antagonist
{
    // tg: code/modules/antagonists/voidwalker/sunwalkers.dm:14
    public override async DmTask greet()
    {
        await base.greet();
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/voidwalker/sunwalkers.dm:18
    public override async DmTask on_gain()
    {
        await base.on_gain();

        await forge_objectives();
    }

    // tg: code/modules/antagonists/voidwalker/sunwalkers.dm:23
    public override async DmTask forge_objectives(params object[] __extra)
    {
        var objective = await Dm.new_async<datum_objective_sunwalker>();
        objective.owner = owner;
        Dm.append(ref objectives, objective);
    }
}

// tg: code/modules/antagonists/voidwalker/sunwalkers.dm:28
public partial class datum_objective_sunwalker : datum_objective
{
    // tg: code/modules/antagonists/voidwalker/sunwalkers.dm:30
    public override async DmTask New(params object[] __extra)
    {
        DmList explanation_texts = Dm.list(
            I18n.T("Teach them to fear the void. Overhwelm them with your brilliance, then impart the truth of immolation. Seek to destroy, not enlighten."));
        explanation_text = Dm.str(pick(explanation_texts));

        if (prob(5))
            explanation_text = I18n.T("Man I fucking love glass.");
        await base.New(__extra);
    }

    // tg: code/modules/antagonists/voidwalker/sunwalkers.dm:39
    public override object check_completion()
    {
        return Dm.num(owner.current.stat != DEAD);
    }
}
