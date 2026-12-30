using System;
using System.Collections.Immutable;
using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV2044): what the next pull of the trigger does, told to the shooter's client ahead (protocol 138, GunReady): it shows the own shot at the press and not a round
/// trip later. Nothing here changes anything. A gun whose shot is not certain (one that rolls dice, or speaks or beeps when it is asked) is not told, and its shots are seen
/// when they come. The same for the push that a shot or a throw gives who has no weight.
/// </summary>
public static class GunReady
{
    /// <summary>The most rounds that are told.</summary>
    public const int MostRounds = 255;

    /// <summary>The next pull of the trigger; the times are ticks.</summary>
    /// <param name="Ready">The first tick of the world in which a press fires.</param>
    /// <param name="Rounds">How many rounds fire one after another, if nothing else is done to the gun.</param>
    /// <param name="Burst">The rounds of one pull.</param>
    /// <param name="Gap">From one round of a pull to the next.</param>
    /// <param name="Again">From the last round of a pull to the next pull.</param>
    /// <param name="Repeats">Whether the gun goes on for as long as the trigger is held.</param>
    /// <param name="Waits">Whether a press that comes too early fires as soon as it can, if the trigger is still held then (else it is lost).</param>
    /// <param name="Kick">How far a round kicks the view, tg's tiles.</param>
    /// <param name="Push">How fast a round pushes the shooter back (<see cref="LocomotionSeam.PushOf"/>).</param>
    public readonly record struct Pull(long Ready, int Rounds, int Burst, int Gap, int Again, bool Repeats, bool Waits, float Kick, int Push);

    private static readonly ImmutableArray<Type> PlainClickIgnored = [typeof(datum_component_callouts), typeof(datum_component_tackler), typeof(obj_item_mod_control)];
    private static readonly ImmutableArray<Type> ShotIgnored = [typeof(datum_component_scope)]; // it moves the shot to the cursor's tile, which a camera's aim does not have

    /// <summary>
    /// What a press with the left button on something out of the mob's reach fires next out of <paramref name="gun"/>, the gun in its active hand, and the casing of that round;
    /// null when it fires nothing or nobody can tell.
    /// </summary>
    public static Pull? Of(mob user, out obj_item_gun gun, out obj_item_ammo_casing shell)
    {
        gun = null;
        shell = null;
        if (user is not (mob_living_carbon or mob_living_silicon_robot) || user.client == null || !isturf(user.loc) || user.get_active_held_item() is not obj_item_gun held)
            return null;
        var shooter = (mob_living)user;
        gun = held;
        if (gun.gc_destroyed != null || !MayClick(shooter) || Dm.truthy(shooter.throw_mode) || IsHeard(shooter, COMSIG_MOB_TRYING_TO_FIRE_GUN)
            || !IsCertain(gun) || !MayPull(shooter, gun) || !Dm.truthy(gun.can_shoot()))
            return null;
        shell = gun.chambered ?? (gun is obj_item_gun_energy energy ? energy.ammo_type[energy.select] as obj_item_ammo_casing : null);
        if (shell?.loaded_projectile == null || Dm.truthy(shell.harmful) && HAS_TRAIT(shooter, TRAIT_PACIFISM))
            return null;

        bool twice = HAS_TRAIT(shooter, TRAIT_DOUBLE_TAP);
        int burst = Math.Clamp((int)gun.burst_size, 1, MostRounds);
        int gap = burst > 1 ? TimerTicks(twice ? ROUND_UP(gun.burst_delay * 0.5f) : gun.burst_delay) : 0;
        int span = (burst - 1) * gap;
        int cooling = TimerTicks(twice ? ROUND_UP(gun.fire_delay * 0.5f) : gun.fire_delay); // from the pull on
        long pulled = Ticks(gun.dm_pulled_at), ready;
        int again;
        var automatic = gun.GetComponent(typeof(datum_component_automatic_fire)) as datum_component_automatic_fire;
        if (automatic != null)
        {
            if (automatic.windup_autofire != 0)
                return null;
            float delay = automatic.autofire_shot_delay;
            again = Math.Max(1, Math.Max(Ticks(twice ? Dm.round(delay * 0.5f, SSprojectiles.wait) : delay), cooling) - span);
            ready = Ticks(automatic.next_shot_cd);
            // the click delay of the gun's own rounds does not hold back held fire, that of something else (a blow, a throw) does in reach
            if (Dm.num(shooter.next_move) > automatic.next_shot_cd + CLICK_CD_RANGE)
                ready = Math.Max(ready, Ticks(Dm.num(shooter.next_move)));
            if (Dm.truthy(gun.fire_cd))
                ready = Math.Max(ready, pulled + cooling);
        }
        else
        {
            float click = Dm.truthy(shell.click_cooldown_override) ? shell.click_cooldown_override : CLICK_CD_RANGE;
            // a click comes before the timers of its tick, which end the fire delay; and mob/ClickOn takes the next one after more than a decisecond
            again = Math.Max(Ticks(1f) + 1, Math.Max(Ticks(shooter.dm_click_delay(twice ? Dm.round(click * 0.5f) : click)), cooling + 1 - span));
            ready = ClickFrom(shooter);
            if (Dm.truthy(gun.fire_cd))
                ready = Math.Max(ready, pulled + cooling + 1);
        }
        if (Dm.truthy(gun.firing_burst))
            ready = Math.Max(ready, pulled + span + 1);
        float kick = Dm.num(gun.calculate_recoil(shooter, gun.recoil + FeltRecoil.TilesOf(gun, shooter)));
        return new Pull(Math.Max(1, ready), RoundsInARow(shooter, gun), burst, gap, again, automatic != null || burst > 1, automatic != null, kick,
            LocomotionSeam.PushOf(shooter, LocomotionSeam.RecoilForce(shell)));
    }

    /// <summary>
    /// The first tick of the world in which the player throws what the active hand holds, and how fast that pushes them back (<see cref="LocomotionSeam.PushOf"/>). Null when it
    /// pushes them nowhere, when nothing is thrown or nobody can tell.
    /// </summary>
    public static (long From, int Push)? ThrowOf(mob user)
    {
        if (user is not mob_living { client: not null } thrower || LocomotionSeam.PushOf(thrower, 1) == 0 || !MayClick(thrower)
            || !HAS_TRAIT(thrower, TRAIT_CAN_THROW_ITEMS) || HAS_TRAIT(thrower, TRAIT_NO_THROWING) || thrower.get_active_held_item() is not obj_item { gc_destroyed: null } held
            || held is obj_item_cain_and_abel or obj_item_mob_holder or obj_item_inhand_desk_bell // these throw something else, or only sometimes
            || Dm.truthy(Dm.bitand(held.item_flags, ABSTRACT)) || HAS_TRAIT(held, TRAIT_NODROP) || Dm.truthy(held.throwforce) && HAS_TRAIT(thrower, TRAIT_PACIFISM))
            return null;
        return (Math.Max(1, ClickFrom(thrower)), LocomotionSeam.PushOf(thrower, mob_living.dm_throw_push(held, thrower.dm_throw_power(held))));
    }

    // mob/ClickOn takes the next click after more than a decisecond, and does something with it once the last act's delay is over
    private static long ClickFrom(mob_living who) => Math.Max(Ticks(Dm.num(who.next_move)), Ticks(who.next_click) + 1);

    private static int Ticks(float deciseconds) => (int)MathF.Ceiling(deciseconds / World.TickLag);

    // a timer runs in the next tick at the earliest
    private static int TimerTicks(float deciseconds) => Math.Max(1, Ticks(deciseconds));

    // A gun that is worked by hand, or whose next chamber may be empty, fires the one round that is ready.
    private static int RoundsInARow(mob_living shooter, obj_item_gun gun)
    {
        if (DevCommands.HasInfiniteAmmo(shooter))
            return MostRounds;
        if (gun is obj_item_gun_ballistic ballistic && (!Dm.truthy(ballistic.semi_auto) || gun is obj_item_gun_ballistic_revolver))
            return 1;
        return (int)Math.Clamp(gun.dm_rounds_shown() ?? MostRounds, 1, MostRounds);
    }

    // mob/ClickOn and the automatic fire's press
    private static bool MayClick(mob_living who)
        => !Dm.truthy(who.incapacitated) && !HAS_TRAIT(who, TRAIT_HANDS_BLOCKED) && !HAS_TRAIT(who, TRAIT_NO_TRANSFORM)
            && who.click_intercept == null && who.client.click_intercept == null && !IsHeard(who, COMSIG_MOB_CLICKON, PlainClickIgnored);

    // can_trigger_gun with can_use_guns and handle_pins, check_botched and fire_gun's two hands: most of them tell the player why the gun does not fire
    private static bool MayPull(mob_living shooter, obj_item_gun gun)
    {
        if (gun.trigger_guard == TRIGGER_GUARD_NONE || gun.trigger_guard != TRIGGER_GUARD_ALLOW_ALL && !ISADVANCEDTOOLUSER(shooter) && !HAS_TRAIT(shooter, TRAIT_GUN_NATURAL))
            return false;
        if (shooter is mob_living_carbon_human human
            && (HAS_TRAIT(human, TRAIT_NOGUNS) || gun.trigger_guard == TRIGGER_GUARD_NORMAL && Dm.truthy(human.check_chunky_fingers())))
            return false;
        if (Dm.truthy(gun.clumsy_check) && HAS_TRAIT(shooter, TRAIT_CLUMSY))
            return false; // it may go off into the foot
        if (gun.weapon_weight == WEAPON_HEAVY
            && (Dm.truthy(shooter.get_inactive_held_item()) || !Dm.truthy(shooter.has_hand_for_held_index(shooter.get_inactive_hand_index()))))
            return false;
        if (Dm.truthy(gun.pinless))
            return true;
        return gun.pin is obj_item_firing_pin pin && (Dm.truthy(Dm.bitand(pin.obj_flags, EMAGGED))
            // these honk, screech or ask for money when they are asked
            || pin is not (obj_item_firing_pin_clown or obj_item_firing_pin_monkey or obj_item_firing_pin_paywall) && Dm.truthy(Waiting.NoSleep(pin.pin_auth(shooter))));
    }

    // Whether the gun surely fires, and as the rest of its kind does, once its trigger is pulled.
    private static bool IsCertain(obj_item_gun gun) => !InertSeam.IsInert(gun) && !IsHeard(gun, COMSIG_GUN_TRY_FIRE, ShotIgnored) && gun switch
    {
        obj_item_gun_ballistic_bow or obj_item_gun_ballistic_revolver_russian or obj_item_gun_ballistic_revolver_reverse or obj_item_gun_ballistic_rifle_enchanted
            or obj_item_gun_ballistic_automatic_smartgun or obj_item_gun_energy_event_horizon or obj_item_gun_energy_minigun or obj_item_gun_energy_dueling
            or obj_item_gun_energy_tesla_cannon => false,
        obj_item_gun_ballistic_automatic_l6_saw saw => !Dm.truthy(saw.cover_open),
        obj_item_gun_ballistic_automatic_battle_rifle rifle => !Dm.truthy(rifle.emp_malfunction) && rifle.degradation_stage != rifle.degradation_stage_max,
        obj_item_gun_ballistic ballistic => ballistic.misfire_probability <= 0 || !Dm.truthy(ballistic.can_misfire) && !Dm.truthy(ballistic.chambered?.can_misfire),
        obj_item_gun_energy => true,
        _ => false,
    };

    // Whether anything but the kinds that let a plain shot pass listens to a signal, and may stop what it is sent before.
    private static bool IsHeard(datum sender, string signal, ImmutableArray<Type> ignored = default)
    {
        return sender._listen_lookup?[signal] switch
        {
            null => false,
            DmList many => Dm.each(many).Any(Counts),
            object one => Counts(one),
        };

        bool Counts(object one) => ignored.IsDefault || !ignored.Any(kind => kind.IsInstanceOfType(one));
    }
}

public partial class obj_item_gun
{
    /// <summary>The world time of the last pull that fired: the gun's fire delay and its burst are counted from it (<see cref="GunReady"/>).</summary>
    public float dm_pulled_at;
}
