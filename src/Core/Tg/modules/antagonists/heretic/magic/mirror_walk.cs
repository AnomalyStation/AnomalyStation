// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/mirror_walk.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:2
public partial class datum_action_cooldown_spell_jaunt_mirror_walk : datum_action_cooldown_spell_jaunt
{
    // tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:21  var/static/list/special_reflective_surfaces
    public static DmList special_reflective_surfaces => TgState.Current.datum_action_cooldown_spell_jaunt_mirror_walk__special_reflective_surfaces ??= (DmList)typecacheof(Dm.list(
        typeof(obj_structure_window),
        typeof(obj_structure_mirror)));

    // tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:26
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        object dot = await base.Grant(grant_to, __extra);
        RegisterSignal(grant_to, COMSIG_MOVABLE_MOVED, nameof(update_status_on_signal));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:30
    public override async DmTask Remove(mob remove_from = null)
    {
        await base.Remove(remove_from);
        UnregisterSignal(remove_from, COMSIG_MOVABLE_MOVED);
    }

    // tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:34
    public override async DmTask<object> can_cast_spell(float? feedback = null)
    {
        feedback ??= TRUE;
        if (!Dm.truthy(await base.can_cast_spell(feedback)))
            return FALSE;

        bool we_are_phasing = istype(((atom)owner).loc, typeof(obj_effect_dummy_phased_mob)); // is_jaunting
        turf owner_turf = get_turf(owner);
        if (is_reflection_nearby(get_turf(owner_turf)) == null)
        {
            if (Dm.truthy(feedback))
                to_chat(owner, span_warning(we_are_phasing
                    ? I18n.T("There are no reflective surfaces nearby to exit the mirror's realm here!")
                    : I18n.T("There are no reflective surfaces nearby to enter the mirror's realm here!")));
            return FALSE;
        }

        if (Dm.truthy(await owner_turf.is_blocked_turf(exclude_mobs: TRUE)))
        {
            if (Dm.truthy(feedback))
                to_chat(owner, span_warning(we_are_phasing
                    ? I18n.T("Something is blocking you from exiting the mirror's realm here!")
                    : I18n.T("Something is blocking you from entering the mirror's realm here!")));
            return FALSE;
        }

        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:53
    public override async DmTask<object> cast(atom cast_on = null)
    {
        await base.cast(cast_on);
        var living = (mob_living)cast_on;
        if (istype(living.loc, typeof(obj_effect_dummy_phased_mob)))
            return await exit_jaunt(living);
        return await enter_jaunt(living);
    }

    // tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:60
    public override async DmTask<object> enter_jaunt(mob_living jaunter = null, turf loc_override = null)
    {
        atom nearby_reflection = is_reflection_nearby(jaunter);
        if (nearby_reflection == null)
        {
            to_chat(jaunter, span_warning(I18n.T("There are no reflective surfaces nearby to enter the mirror's realm!")));
            return null;
        }

        jaunter.Beam(nearby_reflection, "light_beam", time: phase_out_time);
        nearby_reflection.visible_message(span_warning(I18n.T("[] begins to shimmer and shake slightly!", nearby_reflection)));
        if (!Dm.truthy(await do_after(jaunter, phase_out_time, nearby_reflection, IGNORE_USER_LOC_CHANGE | IGNORE_INCAPACITATED, cog_icon: null)))
            return null;

        playsound(jaunter, Dm.resource("sound/effects/magic/ethereal_enter.ogg"), 50, TRUE, -1);
        jaunter.visible_message(
            span_boldwarning(I18n.T("[] phases out of reality, vanishing before your very eyes!", jaunter)),
            span_notice(I18n.T("You jump into the reflection coming off of [], entering the mirror's realm.", nearby_reflection)));

        // the turf of the nearby reflection is the location actually jaunted into
        var jaunt = await base.enter_jaunt(jaunter, get_turf(nearby_reflection)) as obj_effect_dummy_phased_mob;
        if (jaunt == null)
            return FALSE;
        RegisterSignal(jaunt, COMSIG_MOVABLE_MOVED, nameof(update_status_on_signal));
        return jaunt;
    }

    // tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:85
    public override async DmTask<object> exit_jaunt(mob_living unjaunter = null, turf loc_override = null)
    {
        turf phase_turf = get_turf(unjaunter);
        atom nearby_reflection = is_reflection_nearby(phase_turf);
        if (nearby_reflection == null)
        {
            to_chat(unjaunter, span_warning(I18n.T("There are no reflective surfaces nearby to exit from the mirror's realm!")));
            return FALSE;
        }

        // It would likely be a bad idea to teleport into an ai monitored area (ai sat)
        if (Dm.truthy(((area)get_area(phase_turf)).motion_monitored))
        {
            to_chat(unjaunter, span_warning(I18n.T("It's probably not a very wise idea to exit the mirror's realm here.")));
            return FALSE;
        }

        nearby_reflection.Beam(phase_turf, "light_beam", time: phase_in_time);
        nearby_reflection.visible_message(span_warning(I18n.T("[] begins to shimmer and shake slightly!", nearby_reflection)));
        if (!Dm.truthy(await do_after(unjaunter, phase_in_time, nearby_reflection, cog_icon: null)))
            return FALSE;

        // Moving around while phasing in is allowed, the exit is where it started.
        return await base.exit_jaunt(unjaunter, phase_turf);
    }

    // tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:108
    public override void on_jaunt_exited(obj_effect_dummy_phased_mob jaunt = null, mob_living unjaunter = null)
    {
        base.on_jaunt_exited(jaunt, unjaunter);
        UnregisterSignal(jaunt, COMSIG_MOVABLE_MOVED);
        playsound(unjaunter, Dm.resource("sound/effects/magic/ethereal_exit.ogg"), 50, TRUE, -1);
        turf phase_turf = get_turf(unjaunter);

        // Chilly!
        if (phase_turf is turf_open)
            phase_turf.TakeTemperature(-20);

        atom nearby_reflection = is_reflection_nearby(phase_turf);
        if (nearby_reflection == null) // Should only be true if you're forced out somehow, like by having the spell removed
            return;
        unjaunter.visible_message(
            span_boldwarning(I18n.T("[] phases into reality before your very eyes!", unjaunter)),
            span_notice(I18n.T("You jump out of the reflection coming off of [], exiting the mirror's realm.", nearby_reflection)));
    }

    /**
     * Goes through all nearby atoms in sight of the passed caster and returns the first "reflective" one,
     * or null if none is found.
     */
    // tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:134
    public virtual atom is_reflection_nearby(atom caster = null)
    {
        foreach (atom thing in Dm.each<atom>(view(2, caster)))
        {
            if (thing is obj_item item_thing && Dm.truthy(Waiting.NoSleep(item_thing.IsReflect())))
                return thing;

            if (thing is mob_living_carbon_human human_thing && Dm.truthy(Waiting.NoSleep(human_thing.check_reflect())))
                return thing;

            if (thing is turf turf_thing)
            {
                if (((int)Dm.num(turf_thing.turf_flags) & NOJAUNT) != 0)
                    continue;
                if (((int)Dm.num(turf_thing.flags_ricochet) & RICOCHET_SHINY) != 0)
                    return thing;
            }

            if (Dm.truthy(is_type_in_typecache(thing, special_reflective_surfaces)))
                return thing;
        }
        return null;
    }
}

// tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:159
public partial class obj_effect_dummy_phased_mob_mirror_walk : obj_effect_dummy_phased_mob
{
    // tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:161
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        START_PROCESSING(SSobj, this);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/mirror_walk.dm:165
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (!isliving(jaunter))
        {
            STOP_PROCESSING(SSobj, this);
            return base.process(seconds_per_tick, __extra);
        }
        float healed = 5 * Dm.num(seconds_per_tick);
        Waiting.NoSleep(((mob_living)jaunter).heal_overall_damage(healed));
        return null;
    }
}

public sealed partial class TgState
{
    internal DmList datum_action_cooldown_spell_jaunt_mirror_walk__special_reflective_surfaces;
}
