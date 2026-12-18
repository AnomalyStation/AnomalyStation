// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/space_dive.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the voidwalker's dive under the station. Bumping an anchored thing (not a door) from space dives into a phased
// holder that moves under the station; reaching a space tile or a nebula vomit surfaces there. A nebula vomit can also be dived into
// once, from the station. The var block and the holders are generated.

/// Lets us dive under the station from space
// tg: code/datums/components/space_dive.dm:3
public partial class datum_component_space_dive : datum_component
{
    /// Traits added during phasing (and removed after)
    // tg: code/datums/components/space_dive.dm:10  var/static/phase_traits
    public static DmList phase_traits => TgState.Current.datum_component_space_dive__phase_traits;

    // tg: code/datums/components/space_dive.dm:16
    [DmParams("jaunt_type")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        if (!isliving(parent))
            return COMPONENT_INCOMPATIBLE;

        jaunt_type = Dm.arg(__extra, 0) as Type;

        RegisterSignal(parent, COMSIG_MOVABLE_BUMP, nameof(bump));
        RegisterSignal(parent, COMSIG_LIVING_UNARMED_ATTACK, nameof(on_unarmed_attack));
        return null;
    }

    // tg: code/datums/components/space_dive.dm:25
    [SignalHandler]
    public virtual void bump(mob_living parent = null, atom bumped = null)
    {
        if (!istype(get_turf(parent), diveable_turf))
            return;

        if (ismovable(bumped))
        {
            if (istype(bumped, typeof(obj_machinery_door)))//door check is kinda lame but it just plays better
                return;

            var mover = (atom_movable)bumped;
            if (!Dm.truthy(mover.anchored))
                return;
        }

        Waiting.Detach(attempt_dive(parent, bumped)); // INVOKE_ASYNC
    }

    // tg: code/datums/components/space_dive.dm:41
    public virtual async DmTask attempt_dive(mob_living parent = null, atom bumped = null)
    {
        if (!Dm.truthy(await do_after(parent, dive_time, bumped)))
            return;

        await dive(bumped);
    }

    // tg: code/datums/components/space_dive.dm:47
    public virtual async DmTask dive(atom bumped = null)
    {
        var jaunt = Dm.@new(jaunt_type, get_turf(bumped), parent) as obj_effect_dummy_phased_mob;

        var diver = (mob_living)parent;
        await diver.drop_all_held_items();

        RegisterSignal(jaunt, COMSIG_MOB_EJECTED_FROM_JAUNT, nameof(surface));
        RegisterSignal(jaunt, COMSIG_MOB_PHASED_CHECK, nameof(move_check));
        (parent as atom).add_traits(phase_traits, REF(this));

        // This needs to happen at the end, after all the traits and stuff is handled
        parent.SEND_SIGNAL(COMSIG_MOB_ENTER_JAUNT, Dm.list(this, jaunt));
    }

    // tg: code/datums/components/space_dive.dm:60
    [SignalHandler]
    public virtual object move_check(obj_effect_dummy_phased_mob jaunt = null, mob_living parent = null, turf new_turf = null)
    {
        if (!istype(new_turf, diveable_turf) && Dm.locate_type(diveable_decal, new_turf) == null)
            return null;

        Waiting.Detach(attempt_surface(parent, new_turf)); // INVOKE_ASYNC
        return COMPONENT_BLOCK_PHASED_MOVE;
    }

    /// try and surface by doing a do_after
    // tg: code/datums/components/space_dive.dm:70
    public virtual async DmTask attempt_surface(mob_living parent = null, turf new_turf = null)
    {
        if (Dm.truthy(await do_after(parent, surface_time, new_turf, extra_checks: Dm.@new<datum_callback>(this, nameof(check_if_moved), parent, get_turf(parent)))))
        {
            var decal = Dm.locate_type(diveable_decal, new_turf) as atom;

            if (decal != null)
            {
                var particles = Dm.@new<obj_effect_abstract_particle_holder>(decal, typeof(particles_void_vomit));
                _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), WEAKREF(particles)), 60 * SECONDS, file: "code/datums/components/space_dive.dm", line: 76); // QDEL_IN
            }

            surface(null, parent, new_turf);
        }
    }

    // we check if we moved for the do_after, since relayed movements arent caught that well by the do_after
    // tg: code/datums/components/space_dive.dm:81
    public virtual object check_if_moved(mob_living parent = null, turf do_after_turf = null)
        => Dm.num(get_turf(parent) == do_after_turf);

    // tg: code/datums/components/space_dive.dm:84
    [SignalHandler]
    public virtual object surface(atom holder = null, mob_living parent = null, turf target = null)
    {
        var jaunt = parent.loc as obj_effect_dummy_phased_mob;
        if (jaunt == null)
            return FALSE;

        parent.remove_traits(phase_traits, REF(this));

        Waiting.NoSleep(parent.forceMove(target ?? get_turf(parent)));
        qdel(jaunt);

        // This needs to happen at the end, after all the traits and stuff is handled
        parent.SEND_SIGNAL(COMSIG_MOB_AFTER_EXIT_JAUNT, Dm.list(this));
        return null;
    }

    // tg: code/datums/components/space_dive.dm:99
    [SignalHandler]
    public virtual object on_unarmed_attack(mob_living source = null, atom target = null, object proximity = null, DmList modifiers = null)
    {
        if (istype(target, diveable_decal))
        {
            Waiting.Detach(try_enter(source, target as atom_movable)); // INVOKE_ASYNC
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }
        return null;
    }

    // tg: code/datums/components/space_dive.dm:106
    public virtual async DmTask try_enter(mob_living source = null, atom_movable decal = null)
    {
        if (!Dm.truthy(await do_after(source, 1 * SECONDS, decal)))
            return;

        await dive(decal);
        Dm.@new<obj_effect_temp_visual_circle_wave_unsettle>(get_turf(decal));
        qdel(decal);
    }
}

public sealed partial class TgState
{
    // tg: code/datums/components/space_dive.dm:10  var/static/phase_traits = list(TRAIT_MAGICALLY_PHASED, TRAIT_RUNECHAT_HIDDEN, TRAIT_WEATHER_IMMUNE)
    internal DmList datum_component_space_dive__phase_traits = Dm.list(TRAIT_MAGICALLY_PHASED, TRAIT_RUNECHAT_HIDDEN, TRAIT_WEATHER_IMMUNE);
}
