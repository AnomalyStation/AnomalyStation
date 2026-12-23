// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/wizard/wizard.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_wizard_wizard_minion;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/wizard/wizard.dm:32
public partial class datum_antagonist_wizard_minion : datum_antagonist
{
    public override DmTask create_team(datum_team team = null)
    {
        if (team != null)
        {
            if (team is not datum_team_wizard)
                stack_trace(Dm.text("Wrong team type passed to [] initialization.", GetType()), "code/modules/antagonists/wizard/wizard.dm", 45);
            wiz_team = team as datum_team_wizard;
        }
        return DmTask.CompletedTask;
    }

    public override DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        var subject = mob_override ?? owner.current as mob_living;
        subject.add_faction(ROLE_WIZARD);
        add_team_hud(subject);
        return DmTask<object>.FromResult(null);
    }

    public override DmTask remove_innate_effects(mob_living mob_override = null)
    {
        var subject = mob_override ?? owner.current as mob_living;
        subject.remove_faction(ROLE_WIZARD);
        return DmTask.CompletedTask;
    }

    public override async DmTask on_gain()
    {
        create_objectives();
        await base.on_gain();
        owner.add_traits(Dm.list(TRAIT_MAGICALLY_GIFTED, TRAIT_SEE_BLESSED_TILES), REF(this));
        foreach (var hud in Dm.each<datum_atom_hud_alternate_appearance_basic_blessed_aware>(GLOB.active_alternate_appearances))
            hud.check_hud(owner.current);
    }

    public override DmTask on_removal()
    {
        owner.remove_traits(Dm.list(TRAIT_MAGICALLY_GIFTED, TRAIT_SEE_BLESSED_TILES), REF(this));
        return base.on_removal();
    }

    // tg: code/modules/antagonists/wizard/wizard.dm:68
    public virtual void create_objectives()
    {
        if (wiz_team == null)
            return;
        var custom_objective = Dm.@new<datum_objective_custom>();
        custom_objective.owner = owner;
        custom_objective.name = I18n.Kept(Tx.serve, wiz_team.master_wizard?.owner);
        custom_objective.explanation_text = I18n.Kept(Tx.serve, wiz_team.master_wizard?.owner);
        objectives.Add(custom_objective);
    }

    public override object get_team() => wiz_team;
}
