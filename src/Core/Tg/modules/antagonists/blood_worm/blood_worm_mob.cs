// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/blood_worm_mob.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_blood_worm_mob;

namespace Anomaly.Core.Tg;

// The whole file: the blood worm mobs (hatchling, juvenile, adult and their polymorph forms), their action lists, health that follows
// the host's blood while inside one, and the invade effect. tg declares the four growth-dependent actions as typepaths that the worm
// replaces with instances at Initialize; a C# field cannot be both, so the instances live in the *_act fields. The var block is generated.

// tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:2
public partial class mob_living_basic_blood_worm : mob_living_basic
{
    /// <summary>The spit action instance (tg reuses the typepath var for it).</summary>
    public datum_action_cooldown_mob_cooldown_blood_worm_spit spit_act;
    /// <summary>The leech action instance.</summary>
    public datum_action_cooldown_mob_cooldown_blood_worm_leech leech_act;
    /// <summary>The cocoon action instance.</summary>
    public datum_action_cooldown_mob_cooldown_blood_worm_cocoon cocoon_act;
    /// <summary>The blood transfusion action instance.</summary>
    public datum_action_cooldown_mob_cooldown_blood_worm_inject transfuse_act;

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:99
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        // Innate and shared actions
        if (ispath(spit_action, typeof(datum_action_cooldown_mob_cooldown_blood_worm_spit)))
        {
            spit_act = Dm.@new(spit_action, this) as datum_action_cooldown_mob_cooldown_blood_worm_spit;
            Dm.append(innate_actions, spit_act);
            Dm.append(host_actions, spit_act);
        }
        if (ispath(leech_action, typeof(datum_action_cooldown_mob_cooldown_blood_worm_leech)))
        {
            leech_act = Dm.@new(leech_action, this) as datum_action_cooldown_mob_cooldown_blood_worm_leech;
            Dm.append(innate_actions, leech_act);
        }
        invade_action = Dm.@new<datum_action_cooldown_mob_cooldown_blood_worm_invade>(this);
        Dm.append(innate_actions, invade_action);
        if (ispath(cocoon_action, typeof(datum_action_cooldown_mob_cooldown_blood_worm_cocoon)))
        {
            cocoon_act = Dm.@new(cocoon_action, this) as datum_action_cooldown_mob_cooldown_blood_worm_cocoon;
            Dm.append(innate_actions, cocoon_act);
        }

        // Host actions
        if (ispath(transfuse_action, typeof(datum_action_cooldown_mob_cooldown_blood_worm_inject)))
        {
            transfuse_act = Dm.@new(transfuse_action, this) as datum_action_cooldown_mob_cooldown_blood_worm_inject;
            Dm.append(host_actions, transfuse_act);
        }
        eject_action = Dm.@new<datum_action_cooldown_mob_cooldown_blood_worm_eject>(this);
        Dm.append(host_actions, eject_action);
        revive_action = Dm.@new<datum_action_cooldown_mob_cooldown_blood_worm_revive>(this);
        Dm.append(host_actions, revive_action);

        grant_actions(this, innate_actions);

        ADD_TRAIT(this, TRAIT_BLOOD_HUD, INNATE_TRAIT);

        // Move speed delays at min health
        // Hatchling goes from 1.5 up to 2 deciseconds
        // Juvenile goes from 1.8 up to 2.3 deciseconds
        // Adult goes from 2 up to 2.5 deciseconds
        // For reference, a cyborg has a move speed delay of 1.5 deciseconds
        Waiting.NoSleep(AddComponent(typeof(datum_component_health_scaling_effects), Dm.named("min_health_slowdown", 0.5f)));

        Waiting.NoSleep(AddElement(typeof(datum_element_anti_self_harm)));

        id_number = rand(1, 999);
        update_name();
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:143
    public override object Destroy(float? force = null)
    {
        unregister_host();

        spit_action = null;
        leech_action = null;
        invade_action = null;
        cocoon_action = null;
        spit_act = null;
        leech_act = null;
        cocoon_act = null;
        transfuse_act = null;

        transfuse_action = null;
        eject_action = null;
        revive_action = null;

        innate_actions = null;
        host_actions = null;

        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:159
    public override async DmTask<object> Login()
    {
        object dot = await base.Login();
        if (!Dm.truthy(dot) || client == null)
            return FALSE;
        if (host != null)
            ADD_TRAIT(host, TRAIT_MIND_TEMPORARILY_GONE, BLOOD_WORM_HOST_TRAIT);
        atom_movable_screen_alert_bloodworm_info info_alert = throw_alert(ALERT_BLOODWORM_INFO, typeof(atom_movable_screen_alert_bloodworm_info)) as atom_movable_screen_alert_bloodworm_info;
        info_alert.worm_owner = this;
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:169
    public override async DmTask<object> Logout()
    {
        object dot = await base.Logout();
        if (host != null)
            REMOVE_TRAIT(host, TRAIT_MIND_TEMPORARILY_GONE, BLOOD_WORM_HOST_TRAIT);
        clear_alert(ALERT_BLOODWORM_INFO);
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:176
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (host == null)
            return null;
        sync_health();
        return null;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:182
    public override object Life(object seconds_per_tick = null, params object[] __extra)
    {
        object dot = base.Life(seconds_per_tick, __extra);
        if (host == null)
            adjust_worm_health(regen_rate * Dm.num(seconds_per_tick)); // Moved to host life while in a host.
        else
            bodytemperature = T20C;
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:191
    public override async DmTask handle_environment(datum_gas_mixture environment = null, object seconds_per_tick = null, params object[] __extra)
    {
        if (host != null)
            bodytemperature = T20C;
        else
            await base.handle_environment(environment, seconds_per_tick, __extra);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:197
    public override object update_name(float? updates = null)
    {
        object dot = base.update_name(updates);
        name = Dm.text("[] ([])", Dm.initial(this, nameof(name)), id_number);
        real_name = name;
        return dot;
    }

    // Prevents damage from adjust_x_loss while in a host, because that damage would be nullified by the next sync_health call. Adjust host blood volume instead.
    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:203
    public override object can_adjust_brute_loss(object amount = null, object forced = null, object required_bodytype = null)
        => host != null ? FALSE : base.can_adjust_brute_loss(amount, forced, required_bodytype);

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:206
    public override object can_adjust_fire_loss(object amount = null, object forced = null, object required_bodytype = null)
        => host != null ? FALSE : base.can_adjust_fire_loss(amount, forced, required_bodytype);

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:209
    public override object can_adjust_tox_loss(object amount = null, object forced = null, float? required_biotype = null)
        => host != null ? FALSE : base.can_adjust_tox_loss(amount, forced, required_biotype);

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:212
    public override object can_adjust_oxy_loss(object amount = null, object forced = null, object required_biotype = null)
        => host != null ? FALSE : base.can_adjust_oxy_loss(amount, forced, required_biotype);

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:215
    public override async DmTask<object> set_stat(object new_stat = null)
    {
        object dot = await base.set_stat(new_stat);
        if (host != null && IS_UNCONSCIOUS_OR_CRIT(this))
            leave_host();
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:221
    public override async DmTask<object> Moved(atom old_loc = null, object movement_dir = null, object forced = null, DmList old_locs = null, float? momentum_change = null)
    {
        object dot = await base.Moved(old_loc, movement_dir, forced, old_locs, momentum_change);
        if (host != null && loc != host)
            unregister_host();
        return dot;
    }

    /// <summary>Gets the current health of the worm, regardless of if its in a host or not.</summary>
    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:230
    public virtual float get_worm_health()
        => host != null ? Math.Min(Dm.num(host.get_blood_volume()) * BLOOD_WORM_BLOOD_TO_HEALTH, maxHealth) : health;

    /// <summary>Adjusts the current health of the worm, regardless of if its in a host or not.</summary>
    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:234
    public virtual object adjust_worm_health(float amount = 0)
        => host != null
            ? Dm.num(host.adjust_blood_volume(amount * BLOOD_WORM_HEALTH_TO_BLOOD)) * BLOOD_WORM_BLOOD_TO_HEALTH
            : Waiting.NoSleep(adjust_brute_loss(-amount));

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:237
    public virtual void grant_actions(mob target = null, DmList actions = null)
    {
        foreach (datum_action action in Dm.each_cast<datum_action>(actions))
            Waiting.NoSleep(action.Grant(target));
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:241
    public virtual void remove_actions(mob target = null, DmList actions = null)
    {
        foreach (datum_action action in Dm.each_cast<datum_action>(actions))
            Waiting.NoSleep(action.Remove(target));
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:245
    public virtual void sync_health(bool already_ejecting = false)
    {
        if (host == null)
            return;

        float host_max_blood = maxHealth * BLOOD_WORM_HEALTH_TO_BLOOD;

        // Cap host blood to maximum
        if (Dm.num(host.get_blood_volume()) > host_max_blood)
            host.set_blood_volume(host_max_blood);

        float cached_blood_volume = Dm.num(host.get_blood_volume());

        // Sync mob health to host blood
        Waiting.NoSleep(set_brute_loss(maxHealth * (1 - cached_blood_volume / host_max_blood)));

        // Checks if we still have a host since setBruteLoss() can kill us, causing us to leave our host.
        if (!already_ejecting && cached_blood_volume <= get_eject_volume_threshold())
        {
            // Sent before leave_host() for the correct message order in chat
            to_chat_self(span_userdanger(I18n.T(Tx.you_run_out_of_blood_to_control)));

            leave_host();

            // Has to be sent after the forceMove() in leave_host()
            balloon_alert_self(I18n.T(Tx.out_of_blood));
        }
    }

    /// <summary>Gets BLOOD_WORM_EJECT_THRESHOLD as an actionable blood volume threshold.</summary>
    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:270
    public virtual float get_eject_volume_threshold() => maxHealth * BLOOD_WORM_HEALTH_TO_BLOOD * BLOOD_WORM_EJECT_THRESHOLD;

    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:284
    public override async DmTask lazarus_revive(mob_living reviver = null, object malfunctioning = null)
    {
        if (!IS_BLOODWORM(this)) // checks to see if this isn't just a poly'd bloodworm
        {
            await base.lazarus_revive(reviver, malfunctioning);
            return;
        }
        await revive(HEAL_ALL);
        to_chat(reviver, span_userdanger(I18n.T(Tx.resists_the_control_of_the_injector, this)));
        balloon_alert(reviver, I18n.T(Tx.cant_control));
    }
}

// tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:294
public partial class mob_living_basic_blood_worm_hatchling : mob_living_basic_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:325
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_VENTCRAWLER_ALWAYS, INNATE_TRAIT);
        Waiting.NoSleep(AddComponent(typeof(datum_component_slide_under_doors), Dm.named("slide_in_delay", 3 * SECONDS)));
        Waiting.NoSleep(AddElement(typeof(datum_element_pressure_sensitive), Dm.named("min_pressure", 20f), Dm.named("max_pressure", 0f), Dm.named("low_pressure_damage", 0.5f), Dm.named("high_pressure_damage", 0f)));
        return dot;
    }
}

// tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:340
public partial class mob_living_basic_blood_worm_juvenile : mob_living_basic_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:373
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(typeof(datum_component_slide_under_doors), Dm.named("slide_in_delay", 5 * SECONDS)));
        Waiting.NoSleep(AddElement(typeof(datum_element_pressure_sensitive), Dm.named("min_pressure", 20f), Dm.named("max_pressure", 0f), Dm.named("low_pressure_damage", 1f), Dm.named("high_pressure_damage", 0f)));
        return dot;
    }
}

// tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:379
public partial class mob_living_basic_blood_worm_adult : mob_living_basic_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:430
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_pressure_sensitive), Dm.named("min_pressure", 20f), Dm.named("max_pressure", 0f), Dm.named("low_pressure_damage", 2f), Dm.named("high_pressure_damage", 0f)));
        return dot;
    }
}

// tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:277
public partial class obj_effect_temp_visual_blood_worm_invade_host : obj_effect_temp_visual
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_mob.dm:282
    [DmParams("mapload", "effect_name")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object effect_name = Dm.arg(__extra, 0);
        object dot = base.Initialize(mapload, __extra);
        icon_state = Dm.text("invade-[]", effect_name);
        return dot;
    }
}
