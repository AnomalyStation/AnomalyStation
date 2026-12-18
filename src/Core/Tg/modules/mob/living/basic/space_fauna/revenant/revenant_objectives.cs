// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/revenant/revenant_objectives.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the revenant's two objectives, the essence it must absorb and a random fluff goal.

// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_objectives.dm:1
public partial class datum_objective_revenant : datum_objective
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_objectives.dm:3
    public override async DmTask New(params object[] __extra)
    {
        target_amount = rand(350, 600);
        explanation_text = I18n.T("Absorb [] points of essence from humans.", target_amount);
        await base.New(__extra);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_objectives.dm:8
    public override object check_completion()
    {
        if (!isrevenant(owner.current))
            return FALSE;
        mob_living_basic_revenant owner_mob = owner.current as mob_living_basic_revenant;
        if (QDELETED(owner_mob) || owner_mob.stat == DEAD)
            return FALSE;
        float essence_stolen = owner_mob.essence_accumulated;
        return Dm.num(essence_stolen >= target_amount);
    }
}

// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_objectives.dm:17
public partial class datum_objective_revenant_fluff : datum_objective
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_objectives.dm:19
    public override async DmTask New(params object[] __extra)
    {
        DmList explanation_texts = Dm.list(
            I18n.T("Assist and exacerbate existing threats at critical moments."),
            I18n.T("Cause as much chaos and anger as you can without being killed."),
            I18n.T("Damage and render as much of the station rusted and unusable as possible."),
            I18n.T("Disable and cause malfunctions in as many machines as possible."),
            I18n.T("Ensure that any holy weapons are rendered unusable."),
            I18n.T("Heed and obey the requests of the dead, provided that carrying them out wouldn't be too inconvenient or self-destructive."),
            I18n.T("Impersonate or be worshipped as a God."),
            I18n.T("Make the crew as miserable as possible."),
            I18n.T("Prevent the use of energy weapons where possible."));
        if (Dm.truthy(SSjob?.assigned_captain))
            Dm.append(explanation_texts, I18n.T("Make the captain as miserable as possible."));
        datum_job_clown clown_job = SSjob?.get_job(JOB_CLOWN) as datum_job_clown;
        if (Dm.truthy(clown_job?.current_positions))
            Dm.append(explanation_texts, I18n.T("Make the clown as miserable as possible."));
        explanation_text = Dm.str(pick(explanation_texts));
        await base.New(__extra);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_objectives.dm:39
    public override object check_completion()
    {
        return TRUE;
    }
}
