// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/wizard/slaughter_antag.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_wizard_slaughter_antag;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/wizard/slaughter_antag.dm:1
public partial class datum_antagonist_slaughter : datum_antagonist
{
    public override async DmTask on_gain()
    {
        await forge_objectives();
        await base.on_gain();
    }

    public override async DmTask greet()
    {
        await base.greet();
        await owner.announce_objectives();
        to_chat(owner, span_warning(I18n.T(Tx.you_have_a_powerful_alt_attack_that)));
    }

    public override DmTask forge_objectives(params object[] __extra)
    {
        if (summoner != null)
        {
            var target = Dm.@new<datum_objective_assassinate>();
            target.owner = owner;
            target.target = summoner;
            target.explanation_text = I18n.Kept(Tx.the_one_who_summoned_you, objective_verb, summoner.name);
            objectives.Add(target);
        }
        var everyone = Dm.@new<datum_objective>();
        everyone.owner = owner;
        everyone.no_failure = TRUE;
        everyone.explanation_text = summoner != null ? I18n.T(Tx.everyone_else_while_youre_at_it, objective_verb) : I18n.T(Tx.everyone, objective_verb);
        objectives.Add(everyone);
        return DmTask.CompletedTask;
    }

    public override DmTask<object> ui_static_data(mob user = null) => DmTask<object>.FromResult(
        Dm.list(Dm.kv("fluff", fluff), Dm.kv("objectives", get_objectives()), Dm.kv("explain_attack", TRUE)));

    // tg: code/modules/antagonists/wizard/slaughter_antag.dm:45
    public override object roundend_report()
    {
        DmList report = Dm.list();

        if (owner == null)
            throw Dm.CRASH("Antagonist datum without owner", "code/modules/antagonists/wizard/slaughter_antag.dm", 49);

        Dm.append(report, printplayer(owner));

        if (Dm.truthy(objectives.len))
            Dm.append(report, printobjectives(objectives));

        if (consume_count > 0)
            Dm.append(report, span_greentext(I18n.T(Tx.the_consumed_a_total_of_bodies, name, consume_count)));
        else
            Dm.append(report, span_redtext(I18n.T(Tx.the_did_not_consume_anyone_shame, name)));

        if (owner.current == null || Dm.eq(owner.current.stat, DEAD)) //demons delete on death but if someone makes like a subtype that doesnt we also check for stat
            Dm.append(report, I18n.T(Tx.the_was_vanquished, name));
        else
            Dm.append(report, I18n.T(Tx.the_survived, name));

        return report.Join("<br>");
    }
}
