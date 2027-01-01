using Anomaly.Core.Motion;

namespace Anomaly.Client.Shared;

// Owner: M2 P8 (client play). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>What the held keys ask of one who flies: the keys as they are, the way the view looks, and how far up or down it looks (radians, up positive).</summary>
public readonly record struct FlightKeys(MoveKeys Keys, double GodotYaw, double Pitch);

/// <summary>
/// The movement keys and the view yaw as the world-space wish vector of a <c>MotionInput</c> (scope 2b: "the client turns
/// yaw and keys into the world-space wish vector, so the server does no trigonometry"). East is +x, north is +y, the unit
/// of the vector is full speed; a diagonal is as fast as a straight line (DV15: the same in every direction). The
/// client's own trigonometry is plain double math: only the controller's step has to be bit-exact (Anomaly.Core.Motion).
/// <para>
/// Yaw is Godot's, as <see cref="ViewInput"/> and <c>CameraRig</c> keep it: radians about +Y, counter-clockwise seen from
/// above, 0 faces north, +90 degrees faces west. The wire's yaw is a compass bearing (a <c>ushort</c>, 65536 per turn,
/// clockwise from north), which is the negative of it.
/// </para>
/// </summary>
public static class MoveWish
{
    /// <summary>The wish of <paramref name="keys"/> (opposite keys cancel, as tg's own sanity check does) for a view facing <paramref name="godotYawRadians"/>: east and north components, together at most 1 long.</summary>
    public static (float East, float North) FromKeys(MoveKeys keys, double godotYawRadians)
    {
        (float east, float north, _) = Fly(new FlightKeys(keys & ~(MoveKeys.Up | MoveKeys.Down), godotYawRadians, 0));
        return (east, north);
    }

    /// <summary>
    /// The wish of one who flies, as a free camera's: forward goes where the view looks, up and down too, and the up and down keys go straight up and down. East, north and up
    /// components, together at most 1 long.
    /// </summary>
    public static (float East, float North, float Up) Fly(in FlightKeys flight)
    {
        MoveKeys keys = ViewInput.Cancel(flight.Keys);
        double forward = ((keys & MoveKeys.Forward) != 0 ? 1 : 0) - ((keys & MoveKeys.Back) != 0 ? 1 : 0);
        double right = ((keys & MoveKeys.Right) != 0 ? 1 : 0) - ((keys & MoveKeys.Left) != 0 ? 1 : 0);
        double up = ((keys & MoveKeys.Up) != 0 ? 1 : 0) - ((keys & MoveKeys.Down) != 0 ? 1 : 0);
        double sin = Math.Sin(flight.GodotYaw), cos = Math.Cos(flight.GodotYaw), pitch = Math.Clamp(flight.Pitch, -Math.PI / 2, Math.PI / 2);
        double level = forward * Math.Cos(pitch);
        // Facing: (-sin, cos) in (east, north); to its right: (cos, sin).
        return AtMostOne(-sin * level + cos * right, cos * level + sin * right, up + forward * Math.Sin(pitch));
    }

    // How far below level the third person's camera looks before one who flies goes down: it looks 40 degrees down on the body by itself.
    private const double LevelDown = 0.85;

    /// <summary>
    /// How steeply one flies whom the third person's camera shows, by how that looks (radians, up positive): up as it looks up, level while it looks down over their shoulder, and
    /// down once it looks more steeply than that, straight down from right above them.
    /// </summary>
    public static double ThirdPersonPitch(double pitch)
        => pitch >= 0 ? pitch : -Math.PI / 2 * Math.Clamp((-pitch - LevelDown) / (OrbitFraming.MaxDown - LevelDown), 0, 1);

    /// <summary>
    /// The wish of one who pulls themself along a lattice with their hands: the keys lead along it wherever they look, and down to it from <paramref name="height"/> subunits over
    /// it. Only the up and down keys lead off it.
    /// </summary>
    public static (float East, float North, float Up) Crawl(in FlightKeys flight, int height)
    {
        (float east, float north, float up) = Fly(flight with { Pitch = 0 });
        return up != 0 || (east, north) == (0, 0) ? (east, north, up) : AtMostOne(east, north, -Math.Clamp(height / (double)MotionStep.ArmLift, 0, 1));
    }

    /// <summary>A wish no longer than 1.</summary>
    internal static (float East, float North, float Up) AtMostOne(double east, double north, double up)
    {
        double length = Math.Max(1.0, Math.Sqrt(east * east + north * north + up * up));
        return ((float)(east / length), (float)(north / length), (float)(up / length));
    }

    /// <summary>A component of the wish in -1 to 1 as the wire's <c>sbyte</c> (-127 to 127).</summary>
    public static sbyte ToWire(float component)
    {
        if (float.IsNaN(component))
            return 0;
        return (sbyte)Math.Clamp((int)Math.Round(component * 127.0, MidpointRounding.AwayFromZero), -127, 127);
    }

    /// <summary>The wire's compass bearing of a Godot yaw.</summary>
    public static ushort CompassYaw(double godotYawRadians)
    {
        if (double.IsNaN(godotYawRadians) || double.IsInfinity(godotYawRadians))
            return 0;
        double turns = -godotYawRadians / (2 * Math.PI);
        turns -= Math.Floor(turns);
        return (ushort)((int)Math.Round(turns * 65536.0, MidpointRounding.AwayFromZero) & 0xFFFF);
    }

    /// <summary>A compass bearing as a Godot yaw in radians, -pi to pi.</summary>
    public static double GodotYaw(ushort compass)
    {
        double yaw = -compass * (2 * Math.PI / 65536.0);
        return Math.IEEERemainder(yaw, 2 * Math.PI);
    }

    /// <summary>The replicated yaw byte (256 per turn, compass) of a 16-bit bearing.</summary>
    public static byte YawByte(ushort compass) => (byte)(compass >> 8);

    /// <summary>The 16-bit bearing the middle of a yaw byte stands for.</summary>
    public static ushort FromYawByte(byte yaw) => (ushort)((yaw << 8) | 0x80);
}

/// <summary>
/// Turns what the keys did over one tick into the frame of that tick. The client sends one frame per tick of its input
/// clock, and a key pressed in the middle of a tick must still show on the next rendered frame and must not make the view
/// jump back at the tick's end. So the frame carries the time-weighted wish: a key held for 40 per cent of the tick is 0.4 of
/// full speed (the wire's wish is analog), and the camera's render-only partial step of the tick in progress is the same
/// integral so far (<see cref="Peek"/>): at the tick's end it equals the step the frame makes.
/// </summary>
public sealed class WishIntegrator
{
    private double _east;
    private double _north;
    private double _up;

    /// <summary>Adds a wish held for <paramref name="seconds"/>.</summary>
    public void Add((float East, float North, float Up) wish, double seconds)
    {
        if (seconds <= 0)
            return;
        _east += wish.East * seconds;
        _north += wish.North * seconds;
        _up += wish.Up * seconds;
    }

    /// <summary>The integral so far over <paramref name="periodSeconds"/> (the tick's length at the clock's rate), at most one long, as the wire's components.</summary>
    public (sbyte East, sbyte North, sbyte Up) Peek(double periodSeconds)
    {
        (float east, float north, float up) = Average(periodSeconds);
        return (MoveWish.ToWire(east), MoveWish.ToWire(north), MoveWish.ToWire(up));
    }

    /// <summary>As <see cref="Peek"/>, in -1 to 1.</summary>
    public (float East, float North, float Up) Average(double periodSeconds)
        => periodSeconds <= 0 ? default : MoveWish.AtMostOne(_east / periodSeconds, _north / periodSeconds, _up / periodSeconds);

    /// <summary>The frame's wish for a tick of <paramref name="periodSeconds"/>, and a fresh start.</summary>
    public (sbyte East, sbyte North, sbyte Up) Take(double periodSeconds)
    {
        (sbyte East, sbyte North, sbyte Up) wish = Peek(periodSeconds);
        Reset();
        return wish;
    }

    /// <summary>Forgets what was added.</summary>
    public void Reset()
    {
        _east = 0;
        _north = 0;
        _up = 0;
    }
}
