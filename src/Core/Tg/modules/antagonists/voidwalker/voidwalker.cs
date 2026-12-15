// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/voidwalker/voidwalker.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the voidwalker's antagonist datum (its info window is AntagInfoVoidwalker) and its fluff objective. The var
// blocks are generated.

/// Space antagonist that harasses people near space and cursed them if they get the chance
// tg: code/modules/antagonists/voidwalker/voidwalker.dm:2
public partial class datum_antagonist_voidwalker : datum_antagonist
{
    // tg: code/modules/antagonists/voidwalker/voidwalker.dm:14
    public override async DmTask greet()
    {
        await base.greet();
        await owner.announce_objectives();
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker.dm:18
    public override async DmTask on_gain()
    {
        await base.on_gain();

        await forge_objectives();
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker.dm:23
    public override async DmTask<object> get_preview_icon()
    {
        icon icon = Dm.icon(Dm.resource("icons/mob/simple/voidwalker.dmi"), "voidwalker"); // uni_icon: the port's icons are BYOND's
        icon.Crop(5, 18, 30, 44);
        return finish_preview_icon(icon);
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker.dm:29
    public override async DmTask forge_objectives(params object[] __extra)
    {
        var objective = await Dm.new_async<datum_objective_voidwalker_objective>();
        objective.owner = owner;
        Dm.append(ref objectives, objective);
    }
}

// tg: code/modules/antagonists/voidwalker/voidwalker.dm:34
public partial class datum_objective_voidwalker_objective : datum_objective
{
    // tg: code/modules/antagonists/voidwalker/voidwalker.dm:36
    public override async DmTask New(params object[] __extra)
    {
        DmList explanation_texts = Dm.list(
            I18n.T("Show them the beauty of the void. Drag them into the cosmic abyss, then impart the truth of the void unto them. Seek to enlighten, not destroy."),
            I18n.T("They must see what you have seen. They must walk where you have walked. Bring them to the void and show them the truth. The dead cannot know what you know."),
            I18n.T("Recover what you have lost. Bring your children into the inky black and return them to your flock."));
        explanation_text = Dm.str(pick(explanation_texts));

        if (prob(5))
            explanation_text = I18n.T("Man I fucking love glass.");
        await base.New(__extra);
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker.dm:47
    public override object check_completion()
    {
        return Dm.num(owner.current != null && owner.current.stat != DEAD);
    }
}
