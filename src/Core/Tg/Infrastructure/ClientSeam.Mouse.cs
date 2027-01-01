using System.Linq;
using System.Globalization;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;

namespace Anomaly.Core.Tg;

// Protocol version 34 (M7x slice A, D177, docs/ai/specs/protocol.md section 43): BYOND's MouseDown, MouseDrag and MouseUp reach tg's
// /client procs (code/_onclick/drag_drop.dm:129, :143, :173), which tg's full auto listens to; and the camera's aim rides tg's click
// params as one port key (DV94), so it reaches aim_projectile through tg's own chain (fire_gun, process_fire, fire_casing, throw_proj).

public static partial class ClientSeam
{
    /// <summary>
    /// DEVIATION(DV94): the click params key of the shot's 3D aim, <c>anomaly-aim=EAST,NORTH,UP,YAW,PITCH</c>: the eye's point in absolute tile
    /// pixels (32 to a tile, a tile's centre at 32 times its x; the height above the level's floor in the same pixels) and the crosshair's
    /// direction in degrees (the yaw clockwise from north as tg's projectile angle, the pitch up). tg's params never hold it.
    /// </summary>
    public const string AIM_PARAM = "anomaly-aim";

    /// <summary>
    /// The <see cref="AIM_PARAM"/> pair (no separator) for an eye at (<paramref name="east"/>, <paramref name="north"/>, <paramref name="up"/>)
    /// tile pixels aiming along <paramref name="yawDegrees"/> and <paramref name="pitchDegrees"/>; invariant culture, four decimals.
    /// </summary>
    public static string AimParam(double east, double north, double up, double yawDegrees, double pitchDegrees)
        => AIM_PARAM + "=" + string.Join(",", new[] { east, north, up, yawDegrees, pitchDegrees }.Select(v => Math.Round(v, 4).ToString(CultureInfo.InvariantCulture)));

    /// <summary>
    /// DEVIATION(DV527): the click params key the server adds beside <see cref="AIM_PARAM"/>, <c>anomaly-rewind=TICKS</c>: how many ticks behind its
    /// world the client drew the others when it aimed (the click's seen tick, protocol 88), up to <see cref="ShotRewind.MaxTicks"/>.
    /// </summary>
    public const string REWIND_PARAM = "anomaly-rewind";

    /// <summary>The <see cref="REWIND_PARAM"/> pair for <paramref name="ticks"/> (two decimals).</summary>
    public static string RewindParam(double ticks) => REWIND_PARAM + "=" + Math.Round(ticks, 2).ToString(CultureInfo.InvariantCulture);

    /// <summary>The click's <see cref="REWIND_PARAM"/> within 0 to <see cref="ShotRewind.MaxTicks"/>; 0 when there is none.</summary>
    public static float ReadRewind(DmList modifiers)
        => modifiers?[REWIND_PARAM] is string text && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double ticks) && double.IsFinite(ticks)
            ? (float)Math.Clamp(ticks, 0, ShotRewind.MaxTicks) : 0f;

    /// <summary>
    /// DEVIATION(DV2047): the click params key the server adds beside <see cref="AIM_PARAM"/>, <c>anomaly-far=METRES</c>: how far from the eye the thing under the crosshair is.
    /// </summary>
    public const string FAR_PARAM = "anomaly-far";

    /// <summary>The <see cref="FAR_PARAM"/> pair for <paramref name="metres"/> (two decimals).</summary>
    public static string FarParam(double metres) => FAR_PARAM + "=" + Math.Round(metres, 2).ToString(CultureInfo.InvariantCulture);

    /// <summary>The click's <see cref="FAR_PARAM"/>, 0 when there is none.</summary>
    public static double ReadFar(DmList modifiers)
        => modifiers?[FAR_PARAM] is string text && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double metres) && double.IsFinite(metres) ? Math.Max(0, metres) : 0;

    /// <summary>Whether the click's modifiers hold a camera's aim (<see cref="AIM_PARAM"/>): the click of a 3D client on the world.</summary>
    public static bool HasAim(DmList modifiers) => modifiers != null && modifiers[AIM_PARAM] is string;

    /// <summary>
    /// DEVIATION(DV2042): the params of the click that <paramref name="clicker"/> is making now on <paramref name="target"/>, when they hold the camera's aim, for the
    /// projectiles that tg launches without them (a spell, a suit module, a creature's spit, a blown kiss); else null.
    /// </summary>
    public static DmList ClickAim(object clicker, atom target)
        => clicker is mob { client: not null } user && user.dm_attack_target == target && user.dm_attack_tick == World.Current.Tick && HasAim(user.dm_attack_modifiers) ? user.dm_attack_modifiers : null;

    /// <summary>
    /// DEVIATION(DV2040): what an aimed shot is fired at: <paramref name="target"/>, or a floor along the crosshair when that is gone by now (tg fires at nothing that is
    /// gone). The shot flies the aim's line either way.
    /// </summary>
    public static atom AimedAt(atom target, atom shooter, object @params)
        => (target == null || target.gc_destroyed != null) && TryReadAim(Dm.params2list(@params), out _, out _, out _, out double yaw, out _) ? TurfAlong(shooter, yaw) : target;

    /// <summary>A floor well out of reach along <paramref name="yawDegrees"/> (clockwise from north), within the map.</summary>
    public static turf TurfAlong(atom from, double yawDegrees)
    {
        const double tiles = 7;
        if (GlobalProcs.get_turf(from) is not turf here)
            return null;
        double yaw = yawDegrees * Math.PI / 180;
        return Builtins.locate((float)Math.Clamp(Math.Round(Dm.num(here.x) + tiles * Math.Sin(yaw)), OpenSpace.West(here.z), OpenSpace.East(here.z)),
            (float)Math.Clamp(Math.Round(Dm.num(here.y) + tiles * Math.Cos(yaw)), OpenSpace.South(here.z), OpenSpace.North(here.z)), here.z);
    }

    /// <summary>The newest aim of the player's camera (its last press, drag, click or release) as a click's modifiers, or null.</summary>
    public static DmList NewestAim(mob shooter) => shooter?.client is client player && Dm.params2list(player.mouseParams) is DmList held && HasAim(held) ? held : null;

    /// <summary>
    /// DEVIATION(DV2041): where the crosshair of a shooter is now, for what goes on firing after its press (a burst's later rounds): the newest aim of the player's
    /// mouse and what is under it, instead of the press's. Nothing changes for a shot without a camera's aim.
    /// </summary>
    public static void FollowCrosshair(mob shooter, ref atom target, ref object @params)
    {
        if (!HasAim(Dm.params2list(@params)) || NewestAim(shooter) == null)
            return;
        @params = shooter.client.mouseParams;
        target = AimedAt(shooter.client.mouse_object_ref?.resolve() as atom ?? target, shooter, @params);
    }

    /// <summary>The same for a shot that keeps its click's modifiers.</summary>
    public static void FollowCrosshair(mob shooter, ref atom target, ref DmList modifiers)
    {
        if (!HasAim(modifiers) || NewestAim(shooter) is not DmList now)
            return;
        modifiers = now;
        target = AimedAt(shooter.client.mouse_object_ref?.resolve() as atom ?? target, shooter, shooter.client.mouseParams);
    }

    /// <summary>
    /// DEVIATION(DV2040): whether a launcher that tg fires only at what is out of reach fires at <paramref name="target"/> in reach: a camera's crosshair is on the floor or a
    /// wall close by all the time. A thing is fired at in combat mode only (otherwise a table or a bag takes what is used on it), and somebody in reach is hit with it, as in tg.
    /// </summary>
    public static bool FiresNear(atom target, mob_living user, DmList modifiers)
        => HasAim(modifiers) && (target is turf || target is not mob && Dm.truthy(user.combat_mode));

    /// <summary>Whether the player holds the trigger: the left button is down over the world.</summary>
    public static bool HoldsTrigger(client player)
        => player?.dm_mouse_down != null && !player.dm_cursor_free && Dm.params2list(player.mouseParams) is DmList held && HasAim(held) && !Dm.truthy(held[Defines.MIDDLE_CLICK]);

    // tg keeps the newest drag's params and thing (/client/MouseDrag); a press, its click and its release that hold the camera's aim are kept the same way
    private static void KeepAim(client player, atom over, string @params)
    {
        if (@params == null || !@params.Contains(AIM_PARAM))
            return;
        player.mouseParams = @params;
        player.mouse_object_ref = GlobalProcs.WEAKREF(over) as datum_weakref;
    }

    /// <summary>
    /// Reads <see cref="AIM_PARAM"/> from tg's modifiers list (<c>params2list</c> of the click params); false when the key is absent or does not
    /// hold five finite numbers with the pitch within a quarter turn.
    /// </summary>
    public static bool TryReadAim(DmList modifiers, out double east, out double north, out double up, out double yawDegrees, out double pitchDegrees)
    {
        east = north = up = yawDegrees = pitchDegrees = 0;
        if (modifiers == null || modifiers[AIM_PARAM] is not string text)
            return false;
        string[] parts = text.Split(',');
        if (parts.Length != 5)
            return false;
        var values = new double[5];
        for (int i = 0; i < 5; i++)
            if (!double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]) || !double.IsFinite(values[i]))
                return false;
        if (Math.Abs(values[4]) > 90)
            return false;
        (east, north, up, yawDegrees, pitchDegrees) = (values[0], values[1], values[2], values[3], values[4]);
        return true;
    }

    /// <summary>
    /// Version 34: a button went down over <paramref name="target"/> (null: nothing under the crosshair, which BYOND never gives a map
    /// MouseDown for, so none runs): tg's <c>/client/MouseDown(object, location, control, params)</c> with <c>usr</c> the client's mob, the
    /// location rule of <see cref="Click"/> and the map's control. Detached: tg's MouseDown may loop an autoclick (<c>CanMobAutoclick</c>).
    /// The pressed thing is kept for the drags (BYOND's <c>src_object</c>).
    /// </summary>
    public static void MouseDown(client player, atom target, string @params)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (!player.dm_connected || player.gc_destroyed != null)
            return;
        player.dm_mouse_down = player.dm_mouse_held_over = target;
        KeepAim(player, target, @params);
        DevCommands.KeepLoaded(player.mob); // DEVIATION(DV2043): the infinite ammo switch
        if (target == null || target.gc_destroyed != null)
            return;
        WithUsr(player, () => Waiting.Detach(player.MouseDown(target, LocationOf(player, target), Defines.SKIN_MAPWINDOW_MAP, @params)));
    }

    /// <summary>
    /// Version 34: the mouse moved with a button held: tg's <c>/client/MouseDrag(src_object, over_object, src_location, over_location,
    /// src_control, over_control, params)</c> with the pressed thing as <c>src_object</c> and <paramref name="over"/> (null over nothing) as
    /// <c>over_object</c>. Detached (its parent's default is BYOND's MouseDrag of the src_object, which tg's atoms may override).
    /// </summary>
    public static void MouseDrag(client player, atom over, string @params)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (!player.dm_connected || player.gc_destroyed != null)
            return;
        atom pressed = player.dm_mouse_down is atom p && p.gc_destroyed == null ? p : null;
        if (over != null && over.gc_destroyed != null)
            over = null;
        player.dm_mouse_held_over = over;
        WithUsr(player, () => Waiting.Detach(player.MouseDrag(pressed, over, pressed == null ? null : LocationOf(player, pressed), over == null ? null : LocationOf(player, over),
            Defines.SKIN_MAPWINDOW_MAP, Defines.SKIN_MAPWINDOW_MAP, @params)));
    }

    /// <summary>
    /// Version 34: the button went up over <paramref name="target"/> (null over nothing): tg's <c>/client/MouseUp(object, location, control,
    /// params)</c>. Not detached: tg's MouseUp does not sleep. The press's drags end here: BYOND would call MouseDrop on a release after a
    /// drag, but a held trigger is no drag and drop (the cursor mode's Drop is, DV45), so only tg's MouseDrop's own bookkeeping
    /// (<c>drag_start</c>, <c>drag_details</c>, drag_drop.dm:193) is reset.
    /// </summary>
    public static void MouseUp(client player, atom target, string @params)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (!player.dm_connected || player.gc_destroyed != null)
            return;
        if (target != null && target.gc_destroyed != null)
            target = null;
        player.dm_mouse_down = player.dm_mouse_held_over = null;
        KeepAim(player, target, @params);
        WithUsr(player, () => player.MouseUp(target, target == null ? null : LocationOf(player, target), Defines.SKIN_MAPWINDOW_MAP, @params));
        player.drag_start = 0;
        player.drag_details = null;
    }

    /// <summary>
    /// Version 70: the wheel turned <paramref name="deltaY"/> (BYOND's notches of 120, above 0 up) over <paramref name="target"/>: BYOND's
    /// <c>/client/MouseWheel(object, delta_x, delta_y, location, control, params)</c>, whose default is the object's <c>/atom/MouseWheel</c>
    /// (tg's <c>usr.MouseWheelOn</c>, which the RPD listens to). Over nothing the mob's own turf is the object: BYOND's map always has a turf
    /// under the mouse.
    /// </summary>
    public static void MouseWheel(client player, atom target, int deltaY, string @params)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (!player.dm_connected || player.gc_destroyed != null)
            return;
        if (target == null || target.gc_destroyed != null)
            target = GlobalProcs.get_turf(player.mob);
        if (target == null)
            return;
        WithUsr(player, () => target.MouseWheel(0, deltaY, LocationOf(player, target), Defines.SKIN_MAPWINDOW_MAP, @params));
    }

    private static void WithUsr(client player, Action call)
    {
        World world = World.Current;
        object caller_usr = world.usr;
        try
        {
            world.usr = player.mob;
            call();
        }
        finally
        {
            world.usr = caller_usr;
        }
    }
}
