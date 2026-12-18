// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/spiders/spiders.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/spiders/spiders.dm:1
public partial class datum_antagonist_spider : datum_antagonist
{
    // tg: code/modules/antagonists/spiders/spiders.dm:11
    [DmParams("directive")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        this.directive = Dm.arg(__extra, 0);
    }

    // tg: code/modules/antagonists/spiders/spiders.dm:15
    public override async DmTask on_gain()
    {
        await forge_objectives(directive);
        await base.on_gain();
    }

    // tg: code/modules/antagonists/spiders/spiders.dm:19
    public override async DmTask greet()
    {
        await base.greet();
        await owner.announce_objectives();
    }
}

// tg: code/modules/antagonists/spiders/spiders.dm:23
public partial class datum_objective_spider : datum_objective
{
    // tg: code/modules/antagonists/spiders/spiders.dm:26
    [DmParams("directive")]
    public override async DmTask New(params object[] __extra)
    {
        object directive = Dm.arg(__extra, 0);
        await base.New(__extra);
        if (Dm.truthy(directive))
            explanation_text = I18n.T("Your queen has given you a directive! Follow it at all costs: []", directive);
    }

    // tg: code/modules/antagonists/spiders/spiders.dm:31
    public override object check_completion()
    {
        return Dm.truthy(owner.current) && owner.current.stat != DEAD ? TRUE : FALSE;
    }
}

// tg: code/modules/antagonists/spiders/spiders.dm:1
public partial class datum_antagonist_spider : datum_antagonist
{
    // tg: code/modules/antagonists/spiders/spiders.dm:34
    public override async DmTask forge_objectives(params object[] __extra)
    {
        datum_objective_spider objective = Dm.@new<datum_objective_spider>(directive);
        objective.owner = owner;
        Dm.append(ref objectives, objective);
    }
}

/// Subtype for flesh spiders who don't have a queen
// tg: code/modules/antagonists/spiders/spiders.dm:40
public partial class datum_antagonist_spider_flesh : datum_antagonist_spider
{
    // tg: code/modules/antagonists/spiders/spiders.dm:43
    public override async DmTask forge_objectives(params object[] __extra)
    {
        datum_objective_custom destroy = Dm.@new<datum_objective_custom>();
        destroy.owner = owner;
        destroy.explanation_text = I18n.T("Wreak havoc and consume living flesh.");
        Dm.append(ref objectives, destroy);

        datum_objective_survive dont_die = Dm.@new<datum_objective_survive>();
        dont_die.owner = owner;
        Dm.append(ref objectives, dont_die);
    }

    // tg: code/modules/antagonists/spiders/spiders.dm:53
    public override async DmTask greet()
    {
        await base.greet();
        to_chat(owner, span_boldwarning(I18n.T("An abomination of flesh set upon the station by changelings, you are aggressive to all living beings outside of your species and know no loyalties... even to your creator. <br>Your malleable flesh quickly regenerates if you can avoid taking damage for a few seconds.")));
    }
}
