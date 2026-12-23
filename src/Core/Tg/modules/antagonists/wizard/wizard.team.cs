// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/wizard/wizard.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_wizard_wizard_team;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/wizard/wizard.dm:4
public partial class datum_antagonist_wizard : datum_antagonist
{
    public virtual void create_wiz_team()
    {
        wiz_team = Dm.@new<datum_team_wizard>(owner);
        wiz_team.name = Dm.text("[] team", owner.current.real_name);
        wiz_team.master_wizard = this;
    }
}

// tg: code/modules/antagonists/wizard/wizard.dm:113
public partial class datum_team_wizard : datum_team
{
    //Wizard with apprentices report
    // tg: code/modules/antagonists/wizard/wizard.dm:450
    public override object roundend_report()
    {
        DmList parts = Dm.list();

        Dm.append(parts, span_header(I18n.T(Tx.wizards_witches_of_team_were, master_wizard.owner.name)));
        Dm.append(parts, master_wizard.roundend_report());
        Dm.append(parts, " ");
        Dm.append(parts, span_header(I18n.T(Tx.apprentices_and_minions_were, master_wizard.owner.name)));
        DmList others = members.Copy();
        others.Remove(master_wizard.owner);
        Dm.append(parts, printplayerlist(others));

        return Dm.text("<div class='panel redborder'>[]</div>", parts.Join("<br>"));
    }
}
