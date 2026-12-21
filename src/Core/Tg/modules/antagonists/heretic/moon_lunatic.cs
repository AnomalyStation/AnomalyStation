// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/moon_lunatic.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// A type of antagonist created by the moon ascension
// tg: code/modules/antagonists/heretic/moon_lunatic.dm:2
public partial class datum_antagonist_lunatic : datum_antagonist
{
    // tg: code/modules/antagonists/heretic/moon_lunatic.dm:22
    public override async DmTask on_gain()
    {
        owner.current.log_message("has become a Lunatic!", LOG_ATTACK, color: "red");
        // Masters gain an objective before so we dont want duplicates
        await base.on_gain();
        foreach (object objective in Dm.each(objectives))
        {
            if (objective is datum_objective_lunatic)
                return; // tg runs the parent a second time here; it is run once
        }
        var loony = Dm.@new<datum_objective_lunatic>();
        Dm.append(objectives, loony);
        lunatic_obj = loony;
        moon_track = Dm.@new<datum_action_cooldown_lunatic_track>(owner);
        mad_touch = Dm.@new<datum_action_cooldown_spell_touch_mansus_grasp>(owner);
        await mad_touch.Grant(owner.current);
        await moon_track.Grant(owner.current);
    }

    // tg: code/modules/antagonists/heretic/moon_lunatic.dm:43 (the second definition in tg wins: it logs; the granted actions are also removed)
    public override async DmTask on_removal()
    {
        owner?.current?.log_message("lost their Lunatic status!", LOG_ATTACK, color: "red");
        qdel(moon_track);
        moon_track = null;
        qdel(mad_touch);
        mad_touch = null;
        await base.on_removal();
    }

    /// Runs when the moon heretic creates us, used to give the lunatic a master
    // tg: code/modules/antagonists/heretic/moon_lunatic.dm:52
    public virtual void set_master(datum_mind heretic_master = null, mob_living_carbon_human heretic_body = null)
    {
        ascended_heretic = heretic_master;
        ascended_body = heretic_body;

        lunatic_obj.master = heretic_master;
        lunatic_obj.update_explanation_text();

        to_chat(owner, span_boldnotice(I18n.T("Ruin the lie, save the truth through obeying [] the ringleader!", heretic_master)));
    }

    // tg: code/modules/antagonists/heretic/moon_lunatic.dm:60
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        mob_living our_mob = mob_override ?? owner.current as mob_living;
        await handle_clown_mutation(our_mob, I18n.T("Ancient knowledge from the moon has allowed you to overcome your clownish nature, allowing you to wield weapons without harming yourself."));
        our_mob.add_faction(FACTION_HERETIC);
        add_team_hud(our_mob, typeof(datum_antagonist_lunatic));
        ADD_TRAIT(our_mob, TRAIT_MADNESS_IMMUNE, REF(this));
        return null;
    }

    // tg: code/modules/antagonists/heretic/moon_lunatic.dm:68
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        mob_living our_mob = mob_override ?? owner.current as mob_living;
        await handle_clown_mutation(our_mob, removing: FALSE);
        our_mob.remove_faction(FACTION_HERETIC);
        REMOVE_TRAIT(our_mob, TRAIT_MADNESS_IMMUNE, REF(this));
    }
}

// tg: code/modules/antagonists/heretic/moon_lunatic.dm:76
public partial class datum_objective_lunatic : datum_objective
{
    // tg: code/modules/antagonists/heretic/moon_lunatic.dm:82
    public override void update_explanation_text()
    {
        base.update_explanation_text();
        if (Dm.truthy(is_master))
        {
            explanation_text = I18n.T("Lead your lunatics to further your own goals!");
            return;
        }
        explanation_text = I18n.T("Assist your ringleader [], do not harm fellow lunatics", master);
    }
}

// Lunatic master
// tg: code/modules/antagonists/heretic/moon_lunatic.dm:90
public partial class datum_antagonist_lunatic_master : datum_antagonist_lunatic
{
    // tg: code/modules/antagonists/heretic/moon_lunatic.dm:94
    public override async DmTask on_gain()
    {
        var loony = Dm.@new<datum_objective_lunatic>();
        Dm.append(objectives, loony);
        loony.is_master = TRUE;
        loony.update_explanation_text();
        await base.on_gain();
    }

    // tg: code/modules/antagonists/heretic/moon_lunatic.dm:100
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        mob_living our_mob = mob_override ?? owner.current as mob_living;
        add_team_hud(our_mob, typeof(datum_antagonist_lunatic));
        await DmTask.CompletedTask;
        return null;
    }

    // tg: code/modules/antagonists/heretic/moon_lunatic.dm:104
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        await DmTask.CompletedTask;
    }
}
