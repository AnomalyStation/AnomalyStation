// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/revenant/revenant_objectives.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_revenant_revenant_objectives;

namespace Anomaly.Core.Tg;

// The whole file: the revenant's two objectives, the essence it must absorb and a random fluff goal.

// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_objectives.dm:1
public partial class datum_objective_revenant : datum_objective
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_objectives.dm:3
    public override async DmTask New(params object[] __extra)
    {
        target_amount = rand(350, 600);
        explanation_text = I18n.Kept(Tx.absorb_points_of_essence_from_humans, target_amount);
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
            I18n.T(Tx.assist_and_exacerbate_existing_threats_a),
            I18n.T(Tx.cause_as_much_chaos_and_anger_as),
            I18n.T(Tx.damage_and_render_as_much_of_the),
            I18n.T(Tx.disable_and_cause_malfunctions_in_as_man),
            I18n.T(Tx.ensure_that_any_holy_weapons_are_rendere),
            I18n.T(Tx.heed_and_obey_the_requests_of_the),
            I18n.T(Tx.impersonate_or_be_worshipped_as_a_god),
            I18n.T(Tx.make_the_crew_as_miserable_as_possible),
            I18n.T(Tx.prevent_the_use_of_energy_weapons_where));
        if (Dm.truthy(SSjob?.assigned_captain))
            Dm.append(explanation_texts, I18n.T(Tx.make_the_captain_as_miserable_as_possibl));
        datum_job_clown clown_job = SSjob?.get_job(JOB_CLOWN) as datum_job_clown;
        if (Dm.truthy(clown_job?.current_positions))
            Dm.append(explanation_texts, I18n.T(Tx.make_the_clown_as_miserable_as_possible));
        explanation_text = Dm.str(pick(explanation_texts));
        await base.New(__extra);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_objectives.dm:39
    public override object check_completion()
    {
        return TRUE;
    }
}
