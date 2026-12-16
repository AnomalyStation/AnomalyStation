// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Collections.Immutable;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the mounted guns that fire pre-existing ammo without gunpowder (the pipe organ gun's junk barrage, the pirates'
// canister gatling and its canister shot, the hand-cranked Ratvarian repeater, the improvised ballista that fires spears and
// cattleprods). The var blocks are generated (D111).

//Mounted guns are basically a smaller equivalent to cannons, designed to use pre-existing ammo rather than cannonballs.
//Due to using pre-existing ammo, they dont require to be loaded with gunpowder or an equivalent.

// tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:4
public partial class obj_structure_mounted_gun : obj_structure
{
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:52
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_simple_rotation)));
        register_context();
        return dot;
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:57
    public override object add_context(atom source = null, DmList context = null, obj_item held_item = null, mob user = null)
    {
        if (!isliving(user))
            return null;

        if (Dm.truthy(anchorable_gun) && Dm.eq(held_item?.tool_behaviour, TOOL_WRENCH))
            context[SCREENTIP_CONTEXT_LMB] = Dm.truthy(anchored) ? I18n.T("Unanchor") : I18n.T("Anchor");

        if (Dm.truthy(is_type_in_list(held_item, accepted_ammo_types)))
            context[SCREENTIP_CONTEXT_LMB] = I18n.T("Load weapon");

        if (held_item == null)
            context[SCREENTIP_CONTEXT_LMB] = I18n.T("Fire weapon");

        return CONTEXTUAL_SCREENTIP_SET;
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:72
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        icon_state = base_icon_state + (Dm.truthy(is_firing) ? fire_suffix : "");
        return dot;
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:76
    public override async DmTask<object> wrench_act(mob_living user = null, obj_item tool = null)
    {
        await base.wrench_act(user, tool);
        if (!Dm.truthy(anchorable_gun)) /// Can't anchor an unanchorable gun.
            return FALSE;
        await default_unfasten_wrench(user, tool);
        return ITEM_INTERACT_SUCCESS;
    }

    ///Covers Reloading and lighting of the gun
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:84
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (Dm.truthy(user.combat_mode) || !Dm.truthy(is_type_in_list(tool, accepted_ammo_types))) //see if the gun needs to be loaded in some way.
            return NONE;

        if (Dm.truthy(is_firing))
        {
            balloon_alert(user, I18n.T("gun firing!"));
            return ITEM_INTERACT_BLOCKING;
        }

        bool fully_loaded = shots_in_gun >= max_shots_per_fire;
        if (fully_loaded)
        {
            balloon_alert(user, I18n.T("already loaded!"));
            return ITEM_INTERACT_BLOCKING;
        }

        if (load_delay > 0)
        {
            user.visible_message(span_warning(I18n.T("[] starts loading [].", user, this)));
            if (!Dm.truthy(await do_after(user, load_delay, target: this)))
                return ITEM_INTERACT_BLOCKING;
        }

        shots_in_gun = Dm.min(shots_in_gun + shots_per_load, max_shots_per_fire);
        balloon_alert(user, I18n.T(loading_message));
        QDEL_NULL(ref tool);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:106
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers, __extra);
        if (Dm.truthy(dot))
            return dot;
        if (Dm.truthy(is_firing))
        {
            balloon_alert(user, I18n.T("gun firing!"));
            return dot;
        }
        await try_firing(user as mob_living);
        return dot;
    }

    /// Start firing the weapon on interaction
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:116
    public virtual async DmTask try_firing(mob_living user = null)
    {
        user.log_message(Dm.text("fired a []", Dm.initial(this, (obj_structure_mounted_gun p) => p.name)), LOG_ATTACK);
        _addtimer(Dm.@new<datum_callback>(this, nameof(fire_sequence), user), fire_delay, file: "code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm", line: 118);
    }

    /// Loop firing until we are done
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:121
    public virtual async DmTask fire_sequence(mob_living user = null)
    {
        if (!Dm.truthy(shots_in_gun))
        {
            balloon_alert(user, I18n.T("not loaded!"));
            return;
        }

        is_firing = TRUE;
        update_appearance(UPDATE_ICON_STATE);

        float delay = 0;
        while (shots_in_gun > 0)
        {
            shots_in_gun--;
            _addtimer(Dm.@new<datum_callback>(this, nameof(fire_loop), user), delay, TIMER_DELETE_ME, file: "code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm", line: 133);
            if (shots_in_gun == 0)
                _addtimer(Dm.@new<datum_callback>(this, nameof(finish_firing)), delay, TIMER_DELETE_ME, file: "code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm", line: 135);
            else
                delay += Dm.num(time_until_next_shot());
        }
    }

    /// Called when we run out of bullets
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:140
    public virtual async DmTask finish_firing()
    {
        is_firing = FALSE;
        update_appearance(UPDATE_ICON_STATE);
    }

    /// Return
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:145
    public virtual object time_until_next_shot()
    {
        return shot_delay;
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:148
    public override async DmTask atom_deconstruct(float? disassembled = null)
    {
        disassembled ??= TRUE;
        await base.atom_deconstruct(disassembled);
        await dump_contents();
        var droploc = drop_location() as atom;
        foreach (Type type in Dm.each_cast<Type>(debris))
        {
            if (ispath(type, typeof(obj_item_stack)))
            {
                Dm.@new(type, droploc, debris[type]);
                continue;
            }
            for (int i = 1; i <= Dm.num(debris[type]); i++)
                Dm.@new(type, droploc);
        }
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:159
    public override async DmTask dump_contents(params object[] __extra)
    {
        // Generally we don't have contents to dump but some children do.
    }

    /// Perform the contents of the loop, return the amount of time until the next shot
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:163
    public virtual async DmTask fire_loop(mob_living user = null)
    {
        foreach (mob shaken_mob in Dm.each<mob>(urange(3, this)))
        {
            if (!IS_UNCONSCIOUS_OR_CRIT(shaken_mob) && Dm.truthy(firing_shakes_camera)) //is the mob awake to feel the shaking?
                shake_camera(shaken_mob, 3, 1);
        }
        playsound(this, shots_in_gun > 0 ? fire_sound : last_fire_sound, vol: 50, vary: FALSE, falloff_exponent: 5);
        await fire_gun(user);
    }

    /// Actually finally shoot the thing
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:171
    public virtual async DmTask<obj_projectile> fire_gun(mob_living user = null)
    {
        obj_projectile fired_projectile = get_fired_projectile();
        fired_projectile.firer = user;
        fired_projectile.fired_from = this;
        float fire_angle = Dm.num(dir2angle(dir)) + (!Dm.truthy(anchorable_gun) || Dm.truthy(anchored) ? 0 : rand(-unanchored_variance, unanchored_variance));
        await fired_projectile.fire(fire_angle);
        return fired_projectile;
    }

    /// What kind of ammo are we shooting
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:180
    public virtual obj_projectile get_fired_projectile()
    {
        return (obj_projectile)Dm.@new(projectile_type, get_turf(this));
    }
}

/// Rapidly fires a barrage of random junk ammo
// tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:184
public partial class obj_structure_mounted_gun_organ_gun : obj_structure_mounted_gun
{
    /// Different kinds of bullet we can fire
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:211  var/static/list_of_projectiles (constant data, kept as an immutable table)
    private static readonly ImmutableArray<(Type Path, int Weight)> list_of_projectiles = ImmutableArray.Create(
        (typeof(obj_projectile_bullet_junk), 40),
        (typeof(obj_projectile_bullet_incendiary_fire_junk), 25),
        (typeof(obj_projectile_bullet_junk_shock), 25),
        (typeof(obj_projectile_bullet_junk_hunter), 20),
        (typeof(obj_projectile_bullet_junk_phasic), 8),
        (typeof(obj_projectile_bullet_junk_ripper), 8),
        (typeof(obj_projectile_bullet_junk_reaper), 3));

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:221
    public override async DmTask<object> examine_more(mob user = null)
    {
        object dot = await base.examine_more(user);
        Dm.append(ref dot, span_notice(I18n.T("<b><i>Looking down at \\the [], you recall a tale told to you in some distant memory...</i></b>", this)));

        Dm.append(ref dot, span_info(I18n.T("To commit an act of vengeance is not unlike to enter a blood pact with a devil, ending the life of another, at the cost of your own.")));
        Dm.append(ref dot, span_info(I18n.T("When humanity first spilled the blood of its own kind, with likely nothing more than a rock, the seal was broken. Vengeance was borne unto the world.")));
        Dm.append(ref dot, span_info(I18n.T("However, vengeance alone is not enough to carry through the grim deed of murder. One must gain an advantage over their adversary.")));
        Dm.append(ref dot, span_info(I18n.T("As such, the man who ended another's life with a stone, was in turn smote himself by another wielding a spear. After spears, bows. Swords. Guns. Tanks. Missiles. And on and on Vengeance fed. Growing stronger. Growing Worse.")));
        Dm.append(ref dot, span_info(I18n.T("Vengeance persists to this day. It sometimes may slumber, seemingly content with having gorged itself, but in the end, its ceaseless hunger can be neither numbed nor sated.")));
        return dot;
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:231
    public override obj_projectile get_fired_projectile()
    {
        DmList weights = Dm.list();
        foreach (var (path, weight) in list_of_projectiles)
            weights[path] = weight;
        var random_type = pick_weight(weights) as Type;
        return (obj_projectile)Dm.@new(random_type, get_turf(this));
    }
}

/// Hand-cranked laser repeater which does not need to be reloaded
// tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:267
public partial class obj_structure_mounted_gun_ratvarian_repeater : obj_structure_mounted_gun
{
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:298
    public override object add_context(atom source = null, DmList context = null, obj_item held_item = null, mob user = null)
    {
        if (!isliving(user))
            return null;

        if (Dm.truthy(anchorable_gun) && Dm.eq(held_item?.tool_behaviour, TOOL_WRENCH))
            context[SCREENTIP_CONTEXT_LMB] = Dm.truthy(anchored) ? I18n.T("Unanchor") : I18n.T("Anchor");

        if (held_item == null)
            context[SCREENTIP_CONTEXT_LMB] = shots_in_gun >= max_shots_per_fire ? I18n.T("Fire weapon") : I18n.T("Crank weapon");

        return CONTEXTUAL_SCREENTIP_SET;
    }

    // Charge the gun instead of firing it if it's not loaded
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:311
    public override async DmTask try_firing(mob_living user = null)
    {
        bool fully_loaded = shots_in_gun >= max_shots_per_fire;
        if (fully_loaded)
        {
            await base.try_firing(user);
            return;
        }

        if (load_delay > 0)
        {
            user.visible_message(span_warning(I18n.T("[] starts winding [].", user, this)));
            if (!Dm.truthy(await do_after(user, load_delay, target: this)))
                return;
        }

        shots_in_gun = Dm.min(shots_in_gun + shots_per_load, max_shots_per_fire);
        playsound(this, Dm.resource("sound/effects/magic/clockwork/fellowship_armory.ogg"), 50, FALSE, 5);
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:325
    public override object time_until_next_shot()
    {
        return shots_in_gun % 2 != 1 ? shot_delay * 2 : shot_delay;
    }
}

/// A makeshift structure for firing spears with increased force
// tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:329
public partial class obj_structure_mounted_gun_ballista : obj_structure_mounted_gun
{
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:360
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        if (loaded_spear != null)
            icon_state = base_icon_state + (loaded_spear is obj_item_melee_baton_security_cattleprod ? "_loaded_prod" : "_loaded");
        else
            icon_state = Dm.str(base_icon_state);
        return dot;
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:367
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (!Dm.truthy(is_type_in_list(tool, accepted_ammo_types)) || Dm.truthy(user.combat_mode))
            return NONE;

        if (Dm.truthy(is_firing))
        {
            balloon_alert(user, I18n.T("gun firing!"));
            return ITEM_INTERACT_BLOCKING;
        }

        if (loaded_spear != null)
        {
            balloon_alert(user, I18n.T("already loaded!"));
            return ITEM_INTERACT_BLOCKING;
        }

        playsound(this, Dm.resource("sound/items/weapons/draw_bow.ogg"), 50, FALSE, 5);
        if (load_delay > 0)
        {
            user.visible_message(span_warning(I18n.T("[] starts loading [].", user, this)));
            if (!Dm.truthy(await do_after(user, load_delay, target: this)))
                return ITEM_INTERACT_BLOCKING;
        }

        shots_in_gun = 1;

        loaded_spear = tool;
        await loaded_spear.forceMove(this);
        update_appearance(UPDATE_ICON_STATE);
        RegisterSignals(loaded_spear, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_QDELETING), nameof(on_spear_left));
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:393
    public override obj_projectile get_fired_projectile()
    {
        if (loaded_spear is obj_item_spear_dragonator)
            return Dm.@new<obj_projectile_bullet_ballista_spear_dragonator>(get_turf(this));
        if (loaded_spear is obj_item_melee_baton_security_cattleprod)
            return Dm.@new<obj_projectile_bullet_ballista_spear_prod>(get_turf(this));
        return base.get_fired_projectile();
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:400
    public override async DmTask<obj_projectile> fire_gun(mob_living user = null)
    {
        var fired_projectile = (obj_projectile_bullet_ballista_spear)await base.fire_gun(user);
        await fired_projectile.attach_spear(loaded_spear);
        return fired_projectile;
    }

    /// Called when our spear is not inside us any more
    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:405
    public virtual void on_spear_left(params object[] __extra)
    {
        UnregisterSignal(loaded_spear, Dm.list(COMSIG_MOVABLE_MOVED, COMSIG_QDELETING));
        shots_in_gun = 0;
        loaded_spear = null;
        update_appearance(UPDATE_ICON_STATE);
    }

    // tg: code/game/objects/structures/cannons/mounted_guns/mounted_gun.dm:412
    public override async DmTask dump_contents(params object[] __extra)
    {
        await base.dump_contents(__extra);
        if (loaded_spear != null)
            await loaded_spear.forceMove(drop_location() as atom);
    }
}
