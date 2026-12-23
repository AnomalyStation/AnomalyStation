// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/object_possession.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_components_object_possession;

namespace Anomaly.Core.Tg;

/// Component that allows a user to control any object as if it were a mob. Does give the user incorporeal movement.
// tg: code/datums/components/object_possession.dm:2
public partial class datum_component_object_possession : datum_component
{
    // tg: code/datums/components/object_possession.dm:15
    [DmParams("target")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        obj target = Dm.arg(__extra, 0) as obj;
        if (target == null || !ismob(parent))
            return COMPONENT_INCOMPATIBLE;

        if (!await bind_to_new_object(target))
            return COMPONENT_INCOMPATIBLE;

        mob user = (mob)parent;
        screen_alert_ref = WEAKREF(user.throw_alert(ALERT_UNPOSSESS_OBJECT, typeof(atom_movable_screen_alert_unpossess_object)) as datum) as datum_weakref;

        // we can expect to be possessed by either a nonliving or a living mob
        RegisterSignals(parent, Dm.list(COMSIG_MOB_CLIENT_PRE_LIVING_MOVE, COMSIG_MOB_CLIENT_PRE_NON_LIVING_MOVE), nameof(on_move));
        RegisterSignals(parent, Dm.list(COMSIG_MOB_GHOSTIZED, COMSIG_KB_ADMIN_AGHOST_DOWN), nameof(end_possession));
        return null;
    }

    // tg: code/datums/components/object_possession.dm:30
    public override object Destroy(float? force = null)
    {
        cleanup_object_binding();
        UnregisterSignal(parent, Dm.list(COMSIG_KB_ADMIN_AGHOST_DOWN, COMSIG_MOB_CLIENT_PRE_LIVING_MOVE, COMSIG_MOB_CLIENT_PRE_NON_LIVING_MOVE, COMSIG_MOB_GHOSTIZED));

        mob user = (mob)parent;
        var alert_to_clear = screen_alert_ref?.resolve() as atom_movable_screen_alert;
        if (!QDELETED(alert_to_clear))
            user.clear_alert(ALERT_UNPOSSESS_OBJECT);

        return base.Destroy(force);
    }

    // tg: code/datums/components/object_possession.dm:44
    [DmParams("old_component", "i_am_original", "target")]
    public override async DmTask InheritComponent(datum_component old_component = null, object i_am_original = null, params object[] __extra)
    {
        obj target = Dm.arg(__extra, 0) as obj;
        cleanup_object_binding();
        if (!await bind_to_new_object(target))
            qdel(this);

        stashed_name = ((datum_component_object_possession)old_component).stashed_name;
    }

    /// Binds the mob to the object and sets up the naming and everything.
    /// Returns FALSE if we don't bind, TRUE if we succeed.
    // tg: code/datums/components/object_possession.dm:52
    public virtual async DmTask<bool> bind_to_new_object(obj target = null)
    {
        if (Dm.truthy(Dm.bitand(target.obj_flags, DANGEROUS_POSSESSION)) && Dm.truthy(config.Get(typeof(datum_config_entry_flag_forbid_singulo_possession))))
        {
            to_chat(parent, I18n.T(Tx.is_too_powerful_for_you_to_possess, target), confidential: TRUE);
            return false;
        }

        mob user = (mob)parent;

        stashed_name = user.real_name;
        possessed = target;

        await user.forceMove(target);
        user.real_name = target.name;
        user.name = target.name;
        await user.reset_perspective(target);

        await target.AddElement(typeof(datum_element_weather_listener), typeof(datum_weather_particle_ash_storm), ZTRAIT_ASHSTORM, GLOB.ash_storm_sounds);
        await target.AddElement(typeof(datum_element_weather_listener), typeof(datum_weather_snow_storm), ZTRAIT_SNOWSTORM, GLOB.snowstorm_sounds);
        await target.AddElement(typeof(datum_element_weather_listener), typeof(datum_weather_particle_rain_storm), ZTRAIT_RAINSTORM, GLOB.rain_storm_sounds);
        await target.AddElement(typeof(datum_element_weather_listener), typeof(datum_weather_sand_storm), ZTRAIT_SANDSTORM, GLOB.sand_storm_sounds);

        RegisterSignal(target, COMSIG_QDELETING, nameof(end_possession));
        return true;
    }

    /// Cleans up everything pertinent to the current possessed object.
    // tg: code/datums/components/object_possession.dm:78
    public virtual void cleanup_object_binding()
    {
        if (QDELETED(possessed))
            return;

        mob poltergeist = (mob)parent;

        possessed.RemoveElement(typeof(datum_element_weather_listener), typeof(datum_weather_particle_ash_storm), ZTRAIT_ASHSTORM, GLOB.ash_storm_sounds);
        possessed.RemoveElement(typeof(datum_element_weather_listener), typeof(datum_weather_particle_rain_storm), ZTRAIT_RAINSTORM, GLOB.rain_storm_sounds);
        possessed.RemoveElement(typeof(datum_element_weather_listener), typeof(datum_weather_sand_storm), ZTRAIT_SANDSTORM, GLOB.sand_storm_sounds);
        possessed.RemoveElement(typeof(datum_element_weather_listener), typeof(datum_weather_snow_storm), ZTRAIT_SNOWSTORM, GLOB.snowstorm_sounds);
        UnregisterSignal(possessed, COMSIG_QDELETING);

        if (stashed_name != null)
        {
            poltergeist.real_name = Dm.str(stashed_name);
            poltergeist.name = Dm.str(stashed_name);
            if (poltergeist is mob_living_carbon_human human_user)
                human_user.name = Dm.str(human_user.get_visible_name());
        }

        Waiting.NoSleep(poltergeist.forceMove(get_turf(possessed)));
        Waiting.NoSleep(poltergeist.reset_perspective());

        possessed = null;
    }

    /**
     * force move the parent object instead of the source mob.
     *
     * Has no sanity other than checking the possed obj's density. this means it effectively has incorporeal movement, making it only good for badminnery.
     *
     * We always want to return `COMPONENT_MOVABLE_BLOCK_PRE_MOVE` here regardless
     */
    // tg: code/datums/components/object_possession.dm:107
    [SignalHandler]
    public virtual object on_move(datum source = null, object new_loc = null, object direct = null)
    {
        // SIGNAL_HANDLER
        // both signals that invoke this are explicitly tied to listen for this define as the return value
        if (QDELETED(possessed))
            return COMPONENT_MOVABLE_BLOCK_PRE_MOVE;

        if (!Dm.truthy(possessed.density))
            Waiting.NoSleep(possessed.forceMove(get_step(possessed, Dm.num(direct))));
        else
            Waiting.NoSleep(step(possessed, Dm.num(direct)));

        if (QDELETED(possessed))
            return COMPONENT_MOVABLE_BLOCK_PRE_MOVE;

        Waiting.NoSleep(possessed.setDir(Dm.num(direct)));
        return COMPONENT_MOVABLE_BLOCK_PRE_MOVE;
    }

    /// Just the overall "get me outta here" proc.
    // tg: code/datums/components/object_possession.dm:126
    [SignalHandler]
    public virtual void end_possession(datum source = null)
    {
        // SIGNAL_HANDLER
        qdel(this);
    }
}

// tg: code/_onclick/hud/screen_objects/alert.dm:1191
public partial class atom_movable_screen_alert_unpossess_object : atom_movable_screen_alert
{
    public override async DmTask<object> Click(object location = null, object control = null, object @params = null)
    {
        object dot = await base.Click(location, control, @params);
        if (!Dm.truthy(dot))
            return dot;

        qdel(owner.GetComponent(typeof(datum_component_object_possession)));
        return dot;
    }
}

// tg: code/modules/admin/verbs/possess.dm:2  ADMIN_VERB_AND_CONTEXT_MENU(possess, R_POSSESS, "Possess Obj", "Possess an object.", ADMIN_CATEGORY_FUN, /obj)
public partial class datum_admin_verb_possess : datum_admin_verb
{
    public override void __avd_register_args()
    {
        ____register_verb_arg(typeof(datum_admin_verb_possess), "/datum/admin_verb/possess/proc/__avd_do_verb", "target", VERB_ARG_TYPE_OBJ, typeof(obj), VERB_ARG_SOURCE_WORLD);
    }

    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        obj target = structured_args["target"] as obj;
        if (target == null || target.loc == null)
            return;

        object result = await user.mob.AddComponent(typeof(datum_component_object_possession), target);

        if (result == null) // trigger a safety movement just in case we yonk
        {
            await user.mob.forceMove(get_turf(user.mob));
            return;
        }

        turf target_turf = get_turf(target) as turf;
        string message = Dm.text("[] has possessed [] ([]) at []", key_name(user), target, target.type, AREACOORD(target_turf));
        message_admins(message);
        log_admin(message);

        BLACKBOX_LOG_ADMIN_VERB("Possess Object");
    }
}

// tg: code/modules/admin/verbs/possess.dm:20  ADMIN_VERB(release, R_POSSESS, "Release Object", "Stop possessing an object.", ADMIN_CATEGORY_FUN)
public partial class datum_admin_verb_release : datum_admin_verb
{
    public override async DmTask __avd_do_verb(client user, DmList structured_args)
    {
        object possess_component = user.mob.GetComponent(typeof(datum_component_object_possession));
        if (possess_component != null)
            qdel(possess_component);
        BLACKBOX_LOG_ADMIN_VERB("Release Object");
    }
}
