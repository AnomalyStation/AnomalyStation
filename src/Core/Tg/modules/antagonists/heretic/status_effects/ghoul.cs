// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/status_effects/ghoul.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The ghoul status the Shattered Ritual (and the flesh path's ghouls) put on a corpse: a revived husk that serves its master.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_status_effects_ghoul;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/status_effects/ghoul.dm:1
public partial class datum_status_effect_ghoul : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/status_effects/ghoul.dm:17
    public override object Destroy(float? force = null)
    {
        master_mind = null;
        on_made_callback = null;
        on_lost_callback = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/status_effects/ghoul.dm:23
    [DmParams("new_owner", "new_max_health", "master_mind", "on_made_callback", "on_lost_callback")]
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        new_max_health = Dm.arg(__extra, 0);
        master_mind = Dm.arg(__extra, 1) as datum_mind;
        on_made_callback = Dm.arg(__extra, 2) as datum_callback;
        on_lost_callback = Dm.arg(__extra, 3) as datum_callback;

        object dot = await base.on_creation(new_owner, __extra);

        // tg reads linked_alert unguarded; it is null when on_apply refused a non-human owner
        if (linked_alert == null)
            return dot;
        if (master_mind != null)
            linked_alert.desc = Dm.add(linked_alert.desc, I18n.Kept(Tx.you_are_an_eldritch_monster_reanimated_t, master_mind)) as string;
        if (Dm.isnum(new_max_health))
        {
            if (Dm.num(new_max_health) > Dm.initial(new_owner, (mob_living p) => p.maxHealth))
                linked_alert.desc = Dm.add(linked_alert.desc, I18n.T(Tx.you_are_stronger_in_this_form)) as string;
            else
                linked_alert.desc = Dm.add(linked_alert.desc, I18n.T(Tx.you_are_more_fragile_in_this_form)) as string;
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/status_effects/ghoul.dm:46
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (!ishuman(owner))
            return FALSE;

        var human_target = (mob_living_carbon_human)owner;

        RegisterSignal(human_target, COMSIG_LIVING_DEATH, nameof(remove_ghoul_status));
        await human_target.revive(ADMIN_HEAL_ALL); // Have to do an admin heal here, otherwise they'll likely just die due to missing organs or limbs

        if (Dm.truthy(new_max_health))
        {
            if (Dm.num(new_max_health) < human_target.maxHealth)
            {
                stamina_mod_applied = Dm.num(new_max_health) / human_target.maxHealth;
                MODIFY_PHYSIOLOGY(human_target, STAMINA, stamina_mod_applied);
            }
            human_target.setMaxHealth(new_max_health);
            human_target.health = Dm.num(new_max_health);
        }

        if (on_made_callback != null)
            await on_made_callback.Invoke(human_target);
        ADD_TRAIT(human_target, TRAIT_FAKEDEATH, TRAIT_STATUS_EFFECT(id));
        ADD_TRAIT(human_target, TRAIT_HERETIC_SUMMON, TRAIT_STATUS_EFFECT(id));
        human_target.become_husk(TRAIT_STATUS_EFFECT(id));
        human_target.add_faction(FACTION_HERETIC);
        await human_target.apply_status_effect(typeof(datum_status_effect_desensitized), TRAIT_STATUS_EFFECT(id), DESENSITIZED_THRESHOLD * 0.2f);

        if (human_target.mind != null)
        {
            var heretic_monster = await human_target.mind.add_antag_datum(typeof(datum_antagonist_heretic_monster)) as datum_antagonist_heretic_monster;
            await heretic_monster.set_owner(master_mind);
            await human_target.mind.remove_antag_datum(typeof(datum_antagonist_cult));
        }

        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/status_effects/ghoul.dm:76
    public override async DmTask<object> on_remove()
    {
        remove_ghoul_status();
        return await base.on_remove();
    }

    /// Removes the ghoul effects from our owner and returns them to normal.
    // tg: code/modules/antagonists/heretic/status_effects/ghoul.dm:81
    [SignalHandler]
    public virtual void remove_ghoul_status(datum source = null)
    {
        if (!ishuman(owner))
            return;
        var human_target = (mob_living_carbon_human)owner;

        if (Dm.truthy(new_max_health))
        {
            if (Dm.isnum(stamina_mod_applied))
                MODIFY_PHYSIOLOGY(human_target, STAMINA, 1 / Dm.num(stamina_mod_applied));
            human_target.setMaxHealth(Dm.initial(human_target, (mob_living p) => p.maxHealth));
        }

        if (on_lost_callback != null)
            Waiting.NoSleep(on_lost_callback.Invoke(human_target));
        REMOVE_TRAIT(human_target, TRAIT_FAKEDEATH, TRAIT_STATUS_EFFECT(id));
        REMOVE_TRAIT(human_target, TRAIT_HERETIC_SUMMON, TRAIT_STATUS_EFFECT(id));
        Waiting.NoSleep(human_target.cure_husk(TRAIT_STATUS_EFFECT(id)));
        human_target.remove_faction(FACTION_HERETIC);
        human_target.remove_status_effect(typeof(datum_status_effect_desensitized), TRAIT_STATUS_EFFECT(id));
        if (human_target.mind != null)
            Waiting.NoSleep(human_target.mind.remove_antag_datum(typeof(datum_antagonist_heretic_monster)));

        UnregisterSignal(human_target, COMSIG_LIVING_DEATH);
        if (!QDELETED(this))
            qdel(this);
    }
}
