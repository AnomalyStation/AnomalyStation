// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/actions/spit_blood.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the worm's spit action (a corrosive projectile for health, a burst for adults, and melting restraints, closets and
// cocoons from inside a host). The var blocks, the projectile and the three sizes are generated.

// tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:1
public partial class datum_action_cooldown_mob_cooldown_blood_worm_spit : datum_action_cooldown_mob_cooldown_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:17
    [DmParams("Target", "original")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        RegisterSignal(target, COMSIG_LIVING_HEALTH_UPDATE, nameof(update_status_on_signal));
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:21
    public override object Destroy(float? force = null)
    {
        UnregisterSignal(target, COMSIG_LIVING_HEALTH_UPDATE);
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:25
    public override async DmTask<object> set_click_ability(mob on_who = null)
    {
        object dot = await base.set_click_ability(on_who);
        string right_click_message = ishuman(owner) ? I18n.T(", right-click to melt restraints") : (burst_projectile_type != null ? I18n.T(", right-click for a burst") : "");
        to_chat(owner, span_notice(I18n.T("You fill your [] with blood. <b>Left-click to spit corrosive blood[]!</b>", ishuman(owner) ? "mouth" : "maw", right_click_message)));
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:30
    public override async DmTask<object> unset_click_ability(mob on_who = null, float? refund_cooldown = null)
    {
        object dot = await base.unset_click_ability(on_who, refund_cooldown);
        to_chat(owner, span_notice(I18n.T("You empty your [] of blood.", ishuman(owner) ? "mouth" : "maw")));
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:34
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (!ishuman(owner) && !(owner is mob_living_basic_blood_worm))
            return FALSE;

        mob_living_basic_blood_worm worm = target as mob_living_basic_blood_worm;

        if (Dm.truthy(worm.host?.is_mouth_covered()))
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T("mouth is covered!"));
            return FALSE;
        }
        if (worm.get_worm_health() - health_cost < minimum_health)
        {
            if (Dm.truthy(feedback))
                owner.balloon_alert(owner, I18n.T("out of blood!"));
            return FALSE;
        }

        return await base.IsAvailable(feedback);
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:49
    public override async DmTask<object> InterceptClickOn(mob_living clicker = null, object @params = null, atom target = null)
    {
        object dot = await base.InterceptClickOn(clicker, @params, target);
        if (!Dm.truthy(dot))
        {
            await unset_click_ability(owner, refund_cooldown: FALSE);
            return FALSE;
        }

        DmList modifiers = params2list(@params);

        // Don't block examines, grabs, etc.
        if (Dm.truthy(modifiers[SHIFT_CLICK]) || Dm.truthy(modifiers[ALT_CLICK]) || Dm.truthy(modifiers[CTRL_CLICK]))
            return FALSE;

        owner.face_atom(target);

        mob_living_basic_blood_worm worm = this.target as mob_living_basic_blood_worm;

        if (Dm.truthy(modifiers[RIGHT_CLICK]) && worm.host != null)
            await melt_restraints();
        else if (Dm.truthy(modifiers[RIGHT_CLICK]) && burst_projectile_type != null)
            await fire_burst(clicker, modifiers, target);
        else
            await fire_normal(clicker, modifiers, target);

        if (!Dm.truthy(await IsAvailable(feedback: 0)))
            await unset_click_ability(owner, refund_cooldown: FALSE);

        return TRUE; // Intercepts the attack chain.
    }

    // Has to return true, as otherwise the parent proc of InterceptClickOn will return false, canceling the firing of the projectile.
    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:77
    public override async DmTask<object> Activate(atom target = null) => TRUE;

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:80
    public virtual async DmTask fire_normal(mob_living clicker = null, object modifiers = null, atom target = null)
    {
        if (target == owner)
            return;

        owner.visible_message(
            message: span_danger(I18n.T("\\The [] spit[] corrosive blood!", owner, owner.p_s())),
            self_message: span_danger(I18n.T("You spit corrosive blood!")),
            blind_message: span_hear(I18n.T("You hear spitting.")));

        await spit(target, modifiers, projectile_type);

        playsound(owner, SFX_ALIEN_SPIT_ACID, 25, TRUE);

        owner.changeNext_move(CLICK_CD_RANGE);
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:96
    public virtual async DmTask fire_burst(mob_living clicker = null, object modifiers = null, atom target = null)
    {
        if (target == owner)
            return;

        mob_living_basic_blood_worm worm = this.target as mob_living_basic_blood_worm;
        if (worm.get_worm_health() - health_cost * burst_count < minimum_health)
        {
            owner.balloon_alert(owner, I18n.T("out of blood!"));
            return;
        }

        owner.visible_message(
            message: span_danger(I18n.T("\\The [] spit[] a burst of corrosive blood!", owner, owner.p_s())),
            self_message: span_danger(I18n.T("You spit a burst of corrosive blood!")),
            blind_message: span_hear(I18n.T("You hear spitting.")));

        await spit(target, modifiers, burst_projectile_type, count: burst_count, spread: 10);

        playsound(owner, SFX_ALIEN_SPIT_ACID, 40, TRUE);
        playsound(owner, Dm.resource("sound/mobs/non-humanoids/bileworm/bileworm_spit.ogg"), 40, TRUE);

        owner.changeNext_move(CLICK_CD_RANGE);
        StartCooldown(10 * SECONDS);
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:118
    public virtual async DmTask spit(object target = null, object modifiers = null, Type projectile_type = null, float count = 1, float spread = 0)
    {
        for (int i = 1; i <= count; i++)
        {
            obj_projectile_blood_worm_spit spit = Dm.@new(projectile_type, owner.loc) as obj_projectile_blood_worm_spit;

            spit.firer = owner;
            spit.fired_from = owner;
            await spit.aim_projectile(target as atom, owner, modifiers as DmList, deviation: count == 1 ? 0 : lerp(-spread, spread, (i - 1) / (count - 1)));
            await spit.fire();
        }

        await owner.newtonian_move(get_angle(target as atom, owner), instant: 1, drift_force: count);

        mob_living_basic_blood_worm worm = this.target as mob_living_basic_blood_worm;

        worm.adjust_worm_health(-health_cost * count);
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:133
    public virtual async DmTask melt_restraints()
    {
        mob_living_carbon_human host = owner as mob_living_carbon_human;

        bool melted_something = false;
        bool something_to_melt = false;

        if (Dm.truthy(host.handcuffed))
        {
            something_to_melt = true;
            melted_something |= melt_restraints_in_slot(host, ITEM_SLOT_HANDCUFFED);
        }
        if (Dm.truthy(host.legcuffed))
        {
            something_to_melt = true;
            melted_something |= melt_restraints_in_slot(host, ITEM_SLOT_LEGCUFFED);
        }
        if (Dm.truthy(host.wear_suit?.breakouttime))
        {
            something_to_melt = true;
            melted_something |= melt_restraints_in_slot(host, ITEM_SLOT_OCLOTHING);
        }
        if (Dm.eq((host.get_item_by_slot(ITEM_SLOT_FEET) as obj_item_clothing_shoes)?.tied, SHOES_KNOTTED))
        {
            something_to_melt = true;
            melted_something |= melt_restraints_in_slot(host, ITEM_SLOT_FEET);
        }
        if (host.loc is obj_structure_closet)
        {
            something_to_melt = true;
            melted_something |= melt_closet(host, host.loc as obj_structure_closet);
        }
        if (host.loc is obj_structure_spider_cocoon)
        {
            something_to_melt = true;
            melted_something |= melt_cocoon(host, host.loc as obj_structure_spider_cocoon);
        }

        if (melted_something)
        {
            playsound(host, SFX_SIZZLE, 80, TRUE, ignore_walls: FALSE);
            StartCooldown(20 * SECONDS);
        }
        if (!something_to_melt)
            host.balloon_alert(host, I18n.T("not restrained!"));
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:166
    public virtual bool melt_restraints_in_slot(mob_living_carbon_human host = null, object slot = null)
    {
        obj restraints = host.get_item_by_slot(slot) as obj;

        if (restraints == null)
            return false;
        if (Dm.truthy(Dm.bitand(restraints.resistance_flags, Dm.bitor(Dm.bitor(INDESTRUCTIBLE, UNACIDABLE), ACID_PROOF))))
        {
            host.balloon_alert(host, I18n.T("\\the [] [] too tough!", restraints, restraints.p_are()));
            return false;
        }

        host.visible_message(
            message: span_danger(I18n.T("\\The [] spit[] corrosive blood all over \\the []!", host, host.p_s(), restraints)),
            self_message: span_danger(I18n.T("You spit corrosive blood all over \\the []!", restraints)),
            blind_message: span_hear(I18n.T("You hear sizzling.")));

        log_combat(host, restraints, "melted", addition: "(Spit Blood)");

        _addtimer(Dm.@new<datum_callback>(this, nameof(finish_melting_restraints), restraints), 5 * SECONDS, file: "code/modules/antagonists/blood_worm/actions/spit_blood.dm", line: 183);
        return true;
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:186
    public virtual void finish_melting_restraints(obj restraints = null)
    {
        restraints.visible_message(span_danger(I18n.T("\\The [] melt[] into a pile of goopy blood!", restraints, restraints.p_s())));
        Dm.@new<obj_effect_decal_cleanable_blood_old>(get_turf(restraints));
        qdel(restraints);
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:191
    public virtual bool melt_closet(mob_living_carbon_human host = null, obj_structure_closet closet = null)
    {
        if (Dm.truthy(Dm.bitand(closet.resistance_flags, Dm.bitor(Dm.bitor(INDESTRUCTIBLE, UNACIDABLE), ACID_PROOF))))
        {
            host.balloon_alert(host, I18n.T("\\the [] [] too tough!", closet, closet.p_are()));
            return false;
        }

        closet.visible_message(
            message: span_danger(I18n.T("\\The []'s hinges overflow with corrosive blood and begin to melt!", closet)),
            blind_message: span_hear(I18n.T("You hear sizzling.")),
            ignored_mobs: host);

        to_chat(host, span_danger(I18n.T("You spit corrosive blood all over \\the []'s interior hinges!", closet)));

        log_combat(host, closet, "melted", addition: "(Spit Blood)");

        _addtimer(Dm.@new<datum_callback>(this, nameof(finish_melting_closet), closet), 5 * SECONDS, file: "code/modules/antagonists/blood_worm/actions/spit_blood.dm", line: 207);
        return true;
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:210
    public virtual void finish_melting_closet(obj_structure_closet closet = null)
    {
        closet.visible_message(span_danger(I18n.T("\\The []'s hinges melt into a pile of goopy blood!", closet)));
        Dm.@new<obj_effect_decal_cleanable_blood_old>(get_turf(closet));

        closet.welded = FALSE;
        closet.locked = FALSE;
        closet.broken = TRUE;
        Waiting.NoSleep(closet.open());
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:218
    public virtual bool melt_cocoon(mob_living_carbon_human host = null, obj_structure_spider_cocoon cocoon = null)
    {
        if (Dm.truthy(Dm.bitand(cocoon.resistance_flags, Dm.bitor(Dm.bitor(INDESTRUCTIBLE, UNACIDABLE), ACID_PROOF))))
        {
            host.balloon_alert(host, I18n.T("\\the [] [] too tough!", cocoon, cocoon.p_are()));
            return false;
        }

        cocoon.visible_message(
            message: span_danger(I18n.T("\\The []'s threads begin to fall apart!", cocoon)),
            blind_message: span_hear(I18n.T("You hear sizzling.")),
            ignored_mobs: host);

        to_chat(host, span_danger(I18n.T("You spit corrosive blood all over the inside of \\the []!", cocoon)));

        log_combat(host, cocoon, "melted", addition: "(Spit Blood)");

        _addtimer(Dm.@new<datum_callback>(this, nameof(finish_melting_cocoon), cocoon), 5 * SECONDS, file: "code/modules/antagonists/blood_worm/actions/spit_blood.dm", line: 234);
        return true;
    }

    // tg: code/modules/antagonists/blood_worm/actions/spit_blood.dm:237
    public virtual void finish_melting_cocoon(obj_structure_spider_cocoon cocoon = null)
    {
        cocoon.visible_message(span_danger(I18n.T("\\The [] melt[] into a pile of goopy blood!", cocoon, cocoon.p_s())));
        Dm.@new<obj_effect_decal_cleanable_blood_old>(get_turf(cocoon));
        qdel(cocoon);
    }
}
