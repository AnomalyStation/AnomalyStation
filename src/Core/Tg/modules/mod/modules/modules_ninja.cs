// Translated from tgstation (snapshot 1d99bd7f): code/modules/mod/modules/modules_ninja.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file but the gloves' drain procs: the cloaking module and its advanced version, the camera vision, the star dispenser and
// its stars, the hacker, the weapon recall, the reinforced DNA lock, the EMP pulse, the status readout, the energy net and the
// adrenaline boost. The drain procs (`ninjadrain_act` and `ninjadrain_charge` of the machines and mobs the gloves drain) are translated
// where those machines are: until then each stays the machine's live-partial stub. The var blocks are generated.

///Cloaking - Lowers the user's visibility, can be interrupted by being touched or attacked.
// tg: code/modules/mod/modules/modules_ninja.dm:4
public partial class obj_item_mod_module_stealth : obj_item_mod_module
{
    // tg: code/modules/mod/modules/modules_ninja.dm:23
    public override async DmTask on_activation(mob activator = null)
    {
        if (Dm.truthy(bumpoff))
            RegisterSignal(mod.wearer, COMSIG_LIVING_MOB_BUMP, nameof(unstealth));
        RegisterSignal(mod.wearer, COMSIG_LIVING_UNARMED_ATTACK, nameof(on_unarmed_attack));
        RegisterSignal(mod.wearer, COMSIG_ATOM_BULLET_ACT, nameof(on_bullet_act));
        RegisterSignals(mod.wearer, Dm.list(COMSIG_MOB_ITEM_ATTACK, COMSIG_ATOM_ATTACKBY, COMSIG_ATOM_ATTACK_HAND, COMSIG_ATOM_HITBY, COMSIG_ATOM_HULK_ATTACK, COMSIG_ATOM_ATTACK_PAW, COMSIG_CARBON_CUFF_ATTEMPTED), nameof(unstealth));
        animate(mod.wearer, Dm.named("alpha", stealth_alpha), Dm.named("time", 1.5f * SECONDS));
        await drain_power(use_energy_cost);
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:32
    public override async DmTask on_deactivation(mob activator = null, float? display_message = null, float? deleting = null)
    {
        display_message ??= TRUE;
        deleting ??= FALSE;
        if (Dm.truthy(bumpoff))
            UnregisterSignal(mod.wearer, COMSIG_LIVING_MOB_BUMP);
        UnregisterSignal(mod.wearer, Dm.list(COMSIG_LIVING_UNARMED_ATTACK, COMSIG_MOB_ITEM_ATTACK, COMSIG_ATOM_ATTACKBY, COMSIG_ATOM_ATTACK_HAND, COMSIG_ATOM_BULLET_ACT, COMSIG_ATOM_HITBY, COMSIG_ATOM_HULK_ATTACK, COMSIG_ATOM_ATTACK_PAW, COMSIG_CARBON_CUFF_ATTEMPTED));
        animate(mod.wearer, Dm.named("alpha", 255), Dm.named("time", 1.5f * SECONDS));
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:38
    [SignalHandler]
    public virtual void unstealth(datum source = null)
    {
        to_chat(mod.wearer, span_warning(I18n.T("[] gets discharged from contact!", this)));
        do_sparks(2, TRUE, this);
        Waiting.NoSleep(drain_power(use_energy_cost));
        Waiting.NoSleep(deactivate());
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:46
    [SignalHandler]
    public virtual void on_unarmed_attack(datum source = null, atom target = null)
    {
        if (!isliving(target))
            return;
        unstealth(source);
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:53
    [SignalHandler]
    public virtual void on_bullet_act(datum source = null, obj_projectile projectile = null)
    {
        if (!Dm.truthy(projectile.is_hostile_projectile()))
            return;
        unstealth(source);
    }
}

//Advanced Cloaking - Doesn't turf off on bump, less power drain, more stealthy.
// tg: code/modules/mod/modules/modules_ninja.dm:61
public partial class obj_item_mod_module_stealth_ninja : obj_item_mod_module_stealth
{
    // tg: code/modules/mod/modules/modules_ninja.dm:73
    public override async DmTask on_activation(mob activator = null)
    {
        await base.on_activation(activator);
        ADD_TRAIT(mod.wearer, TRAIT_SILENT_FOOTSTEPS, REF(this));
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:77
    public override async DmTask on_deactivation(mob activator = null, float? display_message = null, float? deleting = null)
    {
        display_message ??= TRUE;
        deleting ??= FALSE;
        await base.on_deactivation(activator, display_message, deleting);
        REMOVE_TRAIT(mod.wearer, TRAIT_SILENT_FOOTSTEPS, REF(this));
    }
}

///Camera Vision - Prevents flashes, blocks tracking.
// tg: code/modules/mod/modules/modules_ninja.dm:82
public partial class obj_item_mod_module_welding_camera_vision : obj_item_mod_module_welding
{
    // tg: code/modules/mod/modules/modules_ninja.dm:92
    public override async DmTask on_part_activation()
    {
        RegisterSignal(mod.wearer, COMSIG_LIVING_CAN_TRACK, nameof(can_track));
        var head_cover = head_cover_part() as obj_item_clothing;
        if (istype(head_cover, typeof(obj_item_clothing)))
        {
            //this is a screen that displays an image, so flash sensitives can use this to protect against flashes.
            head_cover.flash_protect = FLASH_PROTECTION_WELDER_HYPER_SENSITIVE;
        }
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:100
    public override async DmTask on_part_deactivation(float? deleting = null)
    {
        deleting ??= FALSE;
        if (Dm.truthy(deleting))
            return;
        var head_cover = head_cover_part() as obj_item_clothing;
        if (istype(head_cover, typeof(obj_item_clothing)))
            head_cover.flash_protect = Dm.initial(head_cover, (obj_item_clothing p) => p.flash_protect);
        UnregisterSignal(mod.wearer, COMSIG_LIVING_CAN_TRACK);
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:109
    [SignalHandler]
    public virtual object can_track(datum source = null, mob user = null)
    {
        return COMPONENT_CANT_TRACK;
    }

    // the helmet, else the mask, else the glasses (`get_part_from_slot(HEAD) || (MASK) || (EYES)`)
    private object head_cover_part()
    {
        object part = mod.get_part_from_slot(ITEM_SLOT_HEAD);
        if (!Dm.truthy(part))
            part = mod.get_part_from_slot(ITEM_SLOT_MASK);
        if (!Dm.truthy(part))
            part = mod.get_part_from_slot(ITEM_SLOT_EYES);
        return part;
    }
}

// tg: code/modules/mod/modules/modules_ninja.dm:129
public partial class obj_item_throwing_star_stamina_ninja : obj_item_throwing_star_stamina
{
    // tg: code/modules/mod/modules/modules_ninja.dm:140
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_UNCATCHABLE, INNATE_TRAIT);
        return dot;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:144
    public override async DmTask<object> on_thrown(mob_living_carbon user = null, atom target = null)
    {
        item_flags = Dm.num(Dm.bitand(item_flags, ~DROPDEL)); // Throwing = dropping = dropdel, not ideal. Remove it before that happens
        return await base.on_thrown(user, target);
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:148
    public override object throw_impact(atom hit_atom = null, datum_thrownthing throwingdatum = null, params object[] __extra)
    {
        object dot = base.throw_impact(hit_atom, throwingdatum, __extra);
        item_flags = Dm.num(Dm.bitor(item_flags, DROPDEL)); // Just in case, re-apply drop del now
        Waiting.Detach(hit_atom.emp_act(EMP_HEAVY));
        Dm.@new<obj_effect_temp_visual_emp_pulse>(get_turf(this));
        Dm.@new<obj_effect_temp_visual_emp>(get_turf(hit_atom));
        playsound(this, Dm.resource("sound/effects/empulse.ogg"), 60, TRUE, MEDIUM_RANGE_SOUND_EXTRARANGE);
        visible_message(Dm.text("[] emits an electromagnetic pulse upon impact!", this));
        if (isturf(loc)) // if we didn't embed in anything, go away
            qdel(this);
        return dot;
    }
}

// tg: code/modules/mod/modules/modules_ninja.dm:159
public partial class datum_embedding_throwing_star_stamina_energy : datum_embedding_throwing_star_stamina
{
    // tg: code/modules/mod/modules/modules_ninja.dm:162
    public override async DmTask on_successful_embed(mob_living_carbon victim = null, obj_item_bodypart target_limb = null)
    {
        emp_cd = world.time + 6 * SECONDS; // COOLDOWN_START(src, emp_cd, 6 SECONDS)
        parent.item_flags = Dm.num(Dm.bitor(parent.item_flags, DROPDEL)); // Just in case again, re-apply drop del now
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:166
    public override async DmTask<object> process_effect(object seconds_per_tick = null)
    {
        if (!(emp_cd <= world.time)) // COOLDOWN_FINISHED(src, emp_cd)
            return null;

        await owner.emp_act(EMP_LIGHT);
        emp_cd = world.time + 6 * SECONDS;
        playsound(owner, Dm.resource("sound/effects/empulse.ogg"), 30, TRUE, SHORT_RANGE_SOUND_EXTRARANGE);
        owner.show_message(Dm.text("[] flares brightly, releasing an electromagnetic pulse!", parent), MSG_VISUAL);
        Dm.@new<obj_effect_temp_visual_emp>(get_turf(owner));
        return null;
    }
}

///Hacker - This module hooks onto your right-clicks with empty hands and causes ninja actions.
// tg: code/modules/mod/modules/modules_ninja.dm:177
public partial class obj_item_mod_module_hacker : obj_item_mod_module
{
    // tg: code/modules/mod/modules/modules_ninja.dm:200
    public override async DmTask on_part_activation()
    {
        RegisterSignal(mod.wearer, COMSIG_LIVING_UNARMED_ATTACK, nameof(hack));
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:203
    public override async DmTask on_part_deactivation(float? deleting = null)
    {
        UnregisterSignal(mod.wearer, COMSIG_LIVING_UNARMED_ATTACK);
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:206
    [SignalHandler]
    public virtual object hack(mob_living_carbon_human source = null, atom target = null, object proximity = null, DmList modifiers = null)
    {
        if (!Dm.truthy(LAZYACCESS(modifiers, RIGHT_CLICK)) || !Dm.truthy(proximity))
            return NONE;
        target.add_fingerprint(mod.wearer);
        // A drain that channels (do_after) sleeps and Detach then gives null: the click it came from must not also attack, so that
        // answers COMPONENT_CANCEL_ATTACK_CHAIN, as tg's blocked caller would get once the drain ended. Drains that finish at once
        // and let the click go on return NONE, never null.
        return Waiting.Detach(target.ninjadrain_act(mod.wearer as mob_living_carbon_human, this)) ?? COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:213
    public virtual void charge_message(atom drained_atom = null, object drain_amount = null)
    {
        if (Dm.truthy(drain_amount))
            to_chat(mod.wearer, span_notice(I18n.T("Gained <B>[]</B> units of energy from [].", drain_amount, drained_atom)));
        else
            to_chat(mod.wearer, span_warning(I18n.T("[] has run dry of energy, you must find another source!", drained_atom)));
    }
}

///Weapon Recall - Teleports your katana to you, prevents gun use.
// tg: code/modules/mod/modules/modules_ninja.dm:625
public partial class obj_item_mod_module_weapon_recall : obj_item_mod_module
{
    // tg: code/modules/mod/modules/modules_ninja.dm:646
    public override async DmTask on_part_activation()
    {
        mod.wearer.add_traits(Dm.list(TRAIT_NOGUNS, TRAIT_TOSS_GUN_HARD), REF(this));
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:649
    public override async DmTask on_part_deactivation(float? deleting = null)
    {
        mod.wearer.remove_traits(Dm.list(TRAIT_NOGUNS, TRAIT_TOSS_GUN_HARD), REF(this));
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:652
    public override async DmTask<object> on_use(mob activator = null)
    {
        if (linked_weapon == null)
        {
            var weapon_to_link = mod.wearer.is_holding_item_of_type(accepted_type) as obj_item;
            if (weapon_to_link == null)
            {
                balloon_alert(mod.wearer, I18n.T("no linked weapon!"));
                return null;
            }
            set_weapon(weapon_to_link);
            balloon_alert(mod.wearer, I18n.T("[] linked", linked_weapon.name));
            return null;
        }
        if (Dm.@in(linked_weapon, mod.wearer.get_all_contents()))
        {
            balloon_alert(mod.wearer, I18n.T("already on self!"));
            return null;
        }
        float distance = get_dist(mod.wearer, linked_weapon);
        bool in_view = Dm.@in(linked_weapon, view(mod.wearer)) && !Dm.@in(linked_weapon, get_turf(mod.wearer));
        if (!in_view && !Dm.truthy(await drain_power(Dm.num(use_energy_cost) * distance)))
        {
            balloon_alert(mod.wearer, I18n.T("not enough charge!"));
            return null;
        }
        await linked_weapon.forceMove(linked_weapon.drop_location() as atom);
        if (in_view)
        {
            do_sparks(5, FALSE, linked_weapon);
            mod.wearer.visible_message(span_danger(I18n.T("[] flies towards []!", linked_weapon, mod.wearer)), span_warning(I18n.T("You hold out your hand and [] flies towards you!", linked_weapon)));
            await linked_weapon.throw_at(mod.wearer, distance + 1, linked_weapon.throw_speed, mod.wearer);
        }
        else
            await recall_weapon();
        return null;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:678
    public virtual void set_weapon(obj_item weapon = null)
    {
        linked_weapon = weapon;
        RegisterSignal(linked_weapon, COMSIG_MOVABLE_PRE_IMPACT, nameof(catch_weapon));
        RegisterSignal(linked_weapon, COMSIG_QDELETING, nameof(deleted_weapon));
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:683
    public virtual async DmTask recall_weapon(float? caught = null)
    {
        caught ??= FALSE;
        await linked_weapon.forceMove(get_turf(this));
        string alert = "";
        if (Dm.truthy(await mod.wearer.put_in_hands(linked_weapon)))
            alert = Dm.text("[] teleports to your hand", linked_weapon.name);
        else if (Dm.truthy(await mod.wearer.equip_to_slot_if_possible(linked_weapon, ITEM_SLOT_BELT, disable_warning: TRUE)))
            alert = Dm.text("[] sheathes itself in your belt", linked_weapon.name);
        else
            alert = Dm.text("[] teleports under you", linked_weapon.name);
        if (Dm.truthy(caught))
        {
            if (Dm.truthy(mod.wearer.is_holding(linked_weapon)))
                alert = Dm.text("you catch []", linked_weapon.name);
            else
                alert = Dm.text("[] lands under you", linked_weapon.name);
        }
        else
            do_sparks(5, FALSE, linked_weapon);
        if (Dm.truthy(alert))
            balloon_alert(mod.wearer, alert);
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:702
    [SignalHandler]
    public virtual object catch_weapon(obj_item source = null, atom hit_atom = null, datum_thrownthing thrownthing = null)
    {
        if (mod == null)
            return null;
        if (hit_atom != mod.wearer)
            return null;
        Waiting.Detach(recall_weapon(TRUE));
        return COMPONENT_MOVABLE_IMPACT_NEVERMIND;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:711
    [SignalHandler]
    public virtual void deleted_weapon(obj_item source = null)
    {
        linked_weapon = null;
    }
}

//Reinforced DNA Lock - Gibs if wrong DNA, emp-proof.
// tg: code/modules/mod/modules/modules_ninja.dm:717
public partial class obj_item_mod_module_dna_lock_reinforced : obj_item_mod_module_dna_lock
{
    // tg: code/modules/mod/modules/modules_ninja.dm:727
    public override object on_mod_activation(datum source = null, mob user = null)
    {
        object dot = base.on_mod_activation(source, user);
        if (!Dm.eq(dot, MOD_CANCEL_ACTIVATE) || !isliving(user) || user != mod.wearer)
            return dot;
        if (mod.ai_assistant == user)
        {
            to_chat(mod.ai_assistant, span_danger(I18n.T("<B>fATaL EERRoR</B>: 381200-*#00CODE <B>BLUE</B>\nAI INTErFERenCE DEtECted\nACTi0N DISrEGArdED")));
            return dot;
        }
        var living_user = user as mob_living;
        to_chat(living_user, span_danger(I18n.T("<B>fATaL EERRoR</B>: 382200-*#00CODE <B>RED</B>\nUNAUTHORIZED USE DETECteD\nCoMMENCING SUB-R0UTIN3 13...\nTERMInATING U-U-USER...")));
        living_user.investigate_log(Dm.text("has been gibbed by using a MODsuit equipped with []", this), INVESTIGATE_DEATHS);
        Waiting.NoSleep(living_user.gib(DROP_ALL_REMAINS));
        return dot;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:739
    public override void on_emp(datum source = null, object severity = null, object protection = null)
    {
    }
}

//EMP Pulse - In addition to normal shielding, can also launch an EMP itself.
// tg: code/modules/mod/modules/modules_ninja.dm:742
public partial class obj_item_mod_module_emp_shield_pulse : obj_item_mod_module_emp_shield
{
    // tg: code/modules/mod/modules/modules_ninja.dm:753
    public override async DmTask<object> on_use(mob activator = null)
    {
        playsound(this, Dm.resource("sound/effects/empulse.ogg"), 60, TRUE);
        await empulse(this, heavy_range: 4, light_range: 6, emp_source: this);
        await drain_power(use_energy_cost);
        return null;
    }
}

///Energy Net - Ensnares enemies in a net that prevents movement.
// tg: code/modules/mod/modules/modules_ninja.dm:781
public partial class obj_item_mod_module_energy_net : obj_item_mod_module
{
    // tg: code/modules/mod/modules/modules_ninja.dm:793
    public override async DmTask on_part_deactivation(float? deleting = null)
    {
        foreach (obj_structure_energy_net net in Dm.each<obj_structure_energy_net>(energy_nets))
            await net.atom_destruction(ENERGY);
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:797
    public override async DmTask<object> on_select_use(atom target = null)
    {
        object dot = await base.on_select_use(target);
        if (!Dm.truthy(dot))
            return dot;
        if (Dm.truthy(IS_SPACE_NINJA(mod.wearer)) && isliving(target))
            await mod.wearer.say(I18n.T("Get over here!"), forced: GetType());
        var net = Dm.@new<obj_projectile_energy_net>(mod.wearer.loc, this);
        await net.aim_projectile(target, mod.wearer);
        net.firer = mod.wearer;
        playsound(this, Dm.resource("sound/items/weapons/punchmiss.ogg"), 25, TRUE);
        Waiting.Detach(net.fire());
        await drain_power(use_energy_cost);
        return dot;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:810
    public virtual void add_net(obj_structure_energy_net net = null)
    {
        Dm.append(ref energy_nets, net);
        RegisterSignal(net, COMSIG_QDELETING, nameof(remove_net));
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:814
    [SignalHandler]
    public virtual void remove_net(obj_structure_energy_net net = null)
    {
        Dm.remove(ref energy_nets, net);
    }
}

// tg: code/modules/mod/modules/modules_ninja.dm:819
public partial class obj_projectile_energy_net : obj_projectile
{
    // The beam following the projectile (tg's untyped `line`; the types tool declares that var as a Type, so the beam lives here).
    private object beam_line;

    // tg: code/modules/mod/modules/modules_ninja.dm:830
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        net_module = WEAKREF(Dm.arg<datum>(__extra, 0)) as datum_weakref;
        return dot;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:834
    public override async DmTask fire(object fire_angle = null, atom direct_target = null)
    {
        if (firer != null)
            beam_line = firer.Beam(this, "net_beam", Dm.resource("icons/obj/clothing/modsuit/mod_modules.dmi"));
        await base.fire(fire_angle, direct_target);
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:839
    public override async DmTask<object> on_hit(atom target = null, float? blocked = null, object pierce_hit = null)
    {
        object dot = await base.on_hit(target, blocked, pierce_hit);
        if (target is not mob_living living_target)
            return dot;
        if (Dm.locate<obj_structure_energy_net>(get_turf(living_target)) != null)
            return dot;
        var net = Dm.@new<obj_structure_energy_net>(living_target.drop_location());
        var module = net_module?.resolve() as obj_item_mod_module_energy_net;
        if (module != null)
            module.add_net(net);
        firer?.visible_message(span_danger(I18n.T("[] caught [] with an energy net!", firer, living_target)), span_notice(I18n.T("You caught [] with an energy net!", living_target)));
        if (living_target.buckled != null)
            await living_target.buckled.unbuckle_mob(living_target, force: TRUE);
        await net.buckle_mob(living_target, force: TRUE);
        return dot;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:855
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref beam_line);
        return base.Destroy(force);
    }
}

// tg: code/modules/mod/modules/modules_ninja.dm:859
public partial class obj_structure_energy_net : obj_structure
{
    // tg: code/modules/mod/modules/modules_ninja.dm:872
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        image underlay = image(icon, icon_state: "energynet_underlay");
        underlay.layer = BELOW_MOB_LAYER;
        SET_PLANE_EXPLICIT(underlay, GAME_PLANE, this);
        add_overlay(underlay);
        ADD_TRAIT(this, TRAIT_DANGEROUS_BUCKLE, INNATE_TRAIT);
        return dot;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:879
    public override object play_attack_sound(object damage_amount = null, string damage_type = null, object damage_flag = null, params object[] __extra)
    {
        if (Dm.eq(damage_type, BRUTE) || Dm.eq(damage_type, BURN))
            playsound(this, Dm.resource("sound/items/weapons/slash.ogg"), 80, TRUE);
        return null;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:883
    public override async DmTask atom_destruction(object damage_flag = null)
    {
        foreach (mob recovered_mob in Dm.each<mob>(buckled_mobs))
            recovered_mob.visible_message(span_notice(I18n.T("[] is recovered from the energy net!", recovered_mob)), span_notice(I18n.T("You are recovered from the energy net!")), span_hear(I18n.T("You hear a grunt.")));
        await base.atom_destruction(damage_flag);
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:888
    public override async DmTask<object> attack_paw(mob user = null, DmList modifiers = null)
    {
        return await attack_hand(user, modifiers);
    }

    // We only want our target to be buckled
    // tg: code/modules/mod/modules/modules_ninja.dm:891
    public override async DmTask<object> user_buckle_mob(mob_living buckled_mob = null, mob user = null, float? check_loc = null)
    {
        return null;
    }

    // The net must be destroyed to free the target
    // tg: code/modules/mod/modules/modules_ninja.dm:894
    public override async DmTask<object> user_unbuckle_mob(mob_living buckled_mob = null, mob user = null)
    {
        return null;
    }
}

///Adrenaline Boost - Stops all stuns the ninja is affected with, increases his speed.
// tg: code/modules/mod/modules/modules_ninja.dm:897
public partial class obj_item_mod_module_adrenaline_boost : obj_item_mod_module
{
    private datum_reagents holder => (datum_reagents)reagents;

    // tg: code/modules/mod/modules/modules_ninja.dm:918
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        create_reagents(reagent_required_amount);
        Waiting.NoSleep(holder.add_reagent(reagent_required, reagent_required_amount));
        return dot;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:923
    public override async DmTask<object> used(mob activator = null)
    {
        if (!Dm.truthy(holder.has_reagent(reagent_required, reagent_required_amount)))
        {
            balloon_alert(mod.wearer, I18n.T("no charge!"));
            return FALSE;
        }
        return await base.used(activator);
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:929
    public override async DmTask<object> on_use(mob activator = null)
    {
        if (Dm.truthy(IS_SPACE_NINJA(mod.wearer)))
            await mod.wearer.say(pick_list_replacements(NINJA_FILE, "lines"), forced: GetType());
        to_chat(mod.wearer, span_notice(I18n.T("You have used the adrenaline boost.")));
        await mod.wearer.SetAllImmobility(0);
        await mod.wearer.adjust_stamina_loss(-200);
        mod.wearer.remove_status_effect(typeof(datum_status_effect_speech_stutter));
        await ((datum_reagents)mod.wearer.reagents).add_reagent(typeof(datum_reagent_medicine_stimulants), 5);
        await holder.remove_reagent(reagent_required, holder.total_volume * 0.75f);
        _addtimer(Dm.@new<datum_callback>(this, nameof(boost_aftereffects), mod.wearer), 7 * SECONDS, file: "code/modules/mod/modules/modules_ninja.dm", line: 938);
        return null;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:940
    public override async DmTask on_install()
    {
        await base.on_install();
        RegisterSignal(mod, COMSIG_ATOM_ITEM_INTERACTION, nameof(try_boost));
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:944
    public override async DmTask on_uninstall(float? deleting = null)
    {
        deleting ??= FALSE;
        await base.on_uninstall(deleting);
        UnregisterSignal(mod, COMSIG_ATOM_ITEM_INTERACTION);
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:948
    [SignalHandler]
    public virtual object try_boost(object source = null, mob user = null, obj_item attacking_item = null)
    {
        if (Dm.truthy(Waiting.NoSleep(charge_boost(attacking_item))))
            return COMPONENT_NO_AFTERATTACK;
        return NONE;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:954
    public virtual async DmTask<object> charge_boost(obj_item attacking_item = null)
    {
        if (!Dm.truthy(attacking_item.is_open_container()))
            return FALSE;
        if (Dm.truthy(holder.has_reagent(reagent_required, reagent_required_amount)))
        {
            balloon_alert(mod.wearer, I18n.T("already charged!"));
            return FALSE;
        }
        if (!Dm.truthy(await ((datum_reagents)attacking_item.reagents).trans_to(this, reagent_required_amount, target_id: reagent_required)))
            return FALSE;
        balloon_alert(mod.wearer, I18n.T("charge [] reloaded", Dm.truthy(holder.has_reagent(reagent_required, reagent_required_amount)) ? "fully" : "partially"));
        return TRUE;
    }

    // tg: code/modules/mod/modules/modules_ninja.dm:965
    public virtual async DmTask boost_aftereffects(mob affected_mob = null)
    {
        if (affected_mob == null)
            return;
        await holder.trans_to(affected_mob, holder.total_volume);
        to_chat(affected_mob, span_danger(I18n.T("You are beginning to feel the after-effect of the injection.")));
    }
}

// The base of every drain: an atom the gloves cannot drain does nothing. The machines and mobs that can be drained override it.
// tg: code/modules/mod/modules/modules_ninja.dm:193
public partial class atom
{
    public virtual async DmTask<object> ninjadrain_act(mob_living_carbon_human ninja = null, obj_item_mod_module_hacker hacking_module = null)
    {
        return NONE;
    }
}
