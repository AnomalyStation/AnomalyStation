namespace Anomaly.Protocol;

// The airflow streams (D141, DEVIATION DV34). Version 6 adds to version 5 (MessagesV5.cs) the Airflow message: the air flow
// of the cells around one player, which the server computes every air cycle (the wind of the turfs in high_pressure_delta, the same that
// pushes atoms) and which tg itself never shows. The server sends
// each player only the cells near them and only the changes since the last message; the client draws streams from them.

/// <summary>
/// The air flow of one cell in 16 bits: <see cref="Airflow.Clear"/> (no flow), <see cref="Airflow.Unchanged"/> (inside a run only: the cell keeps what it had), or
/// a level (1 to <see cref="Airflow.MaxLevel"/>, bits 0-4: the pressure difference on a log scale, <see cref="Airflow.KpaOf"/>), how steep the air rises (bits 5-8: 1 straight
/// down to 15 straight up, 8 level) and its bearing (bits 9-15: 128 steps from north through east; 0 when it goes straight up or down).
/// </summary>
public static class Airflow
{
    /// <summary>A cell with no flow.</summary>
    public const ushort Clear = 0;

    /// <summary>A cell that a run skips (it keeps its flow): lets one run cover a few unchanged cells between changes.</summary>
    public const ushort Unchanged = 0xFFFF;

    /// <summary>The highest level.</summary>
    public const int MaxLevel = 31;

    /// <summary>The pressure difference of level 1, in kPa; a smaller one is no flow.</summary>
    public const float MinKpa = 0.5f;

    /// <summary>Levels per doubling of the pressure difference (level 31 is about 190 kPa).</summary>
    public const float StepsPerDoubling = 3.5f;

    private const int Bearings = 128, Level = 8, Steepest = 7; // Level: the slope of air that neither rises nor sinks

    /// <summary>A cell's flow: where to (x east, y north, z up, of any length but zero) and its level.</summary>
    public static ushort Pack(float x, float y, float z, int level)
    {
        float along = MathF.Sqrt(x * x + y * y);
        if (!float.IsFinite(along + z) || along == 0f && z == 0f)
            throw new ArgumentOutOfRangeException(nameof(x), (x, y, z), "a direction");
        if (level < 1 || level > MaxLevel)
            throw new ArgumentOutOfRangeException(nameof(level), level, "a level 1.." + MaxLevel);
        int slope = (int)MathF.Round(MathF.Atan2(z, along) / (MathF.PI / 2) * Steepest);
        int bearing = Math.Abs(slope) == Steepest ? 0 : (int)MathF.Round(MathF.Atan2(x, y) / MathF.Tau * Bearings) & (Bearings - 1);
        return (ushort)(bearing << 9 | (slope + Level) << 5 | level);
    }

    /// <summary>Where a cell's air goes, of length 1 (x east, y north, z up).</summary>
    public static (float X, float Y, float Z) WayOf(ushort cell)
    {
        (float up, float along) = MathF.SinCos((SlopeOf(cell) - Level) * (MathF.PI / 2 / Steepest));
        (float x, float y) = MathF.SinCos(BearingOf(cell) * (MathF.Tau / Bearings));
        return (x * along, y * along, up);
    }

    /// <summary>How far two flows' directions are apart, in steps of the finer kind: bearings of 2.8 degrees; a step of the slope, 13 degrees, counts for five.</summary>
    public static int TurnBetween(ushort a, ushort b)
    {
        int bearing = Math.Abs(BearingOf(a) - BearingOf(b));
        return Math.Max(Math.Min(bearing, Bearings - bearing), 5 * Math.Abs(SlopeOf(a) - SlopeOf(b)));
    }

    private static int SlopeOf(ushort cell) => cell >> 5 & 15;

    private static int BearingOf(ushort cell) => cell >> 9;

    /// <summary>The level of a cell (0 for <see cref="Clear"/>).</summary>
    public static int LevelOf(ushort cell) => cell & 31;

    /// <summary>Whether these bits are a cell's flow (or <see cref="Clear"/>).</summary>
    public static bool IsFlow(ushort cell) => cell == Clear || LevelOf(cell) >= 1 && SlopeOf(cell) >= 1 && (Math.Abs(SlopeOf(cell) - Level) < Steepest || BearingOf(cell) == 0);

    /// <summary>The level of a pressure difference in kPa: 0 under <see cref="MinKpa"/>, else 1 to <see cref="MaxLevel"/>.</summary>
    public static int LevelOfKpa(float kpa)
    {
        if (!(kpa >= MinKpa)) return 0; // NaN too
        int level = 1 + (int)MathF.Round(MathF.Log2(kpa / MinKpa) * StepsPerDoubling);
        return Math.Clamp(level, 1, MaxLevel);
    }

    /// <summary>The pressure difference a level stands for, in kPa (0 for level 0).</summary>
    public static float KpaOf(int level) => level <= 0 ? 0f : MinKpa * MathF.Pow(2f, (Math.Min(level, MaxLevel) - 1) / StepsPerDoubling);
}

/// <summary>Version 7: which way a floor device moves the air of its cell.</summary>
public enum AirflowVentKind : byte
{
    None = 0,

    /// <summary>Out of the device into the room (a vent releasing, an injector, a passive vent filling the room).</summary>
    Out = 1,

    /// <summary>From the room into the device (a vent or scrubber siphoning, a scrubber scrubbing, a passive vent draining it).</summary>
    In = 2,
}

/// <summary>
/// Version 7: a floor device's air movement as one byte: <see cref="Airflow.Clear"/> (none), or a kind
/// (<see cref="AirflowVentKind"/>, bits 5-7) and a level (1 to <see cref="Airflow.MaxLevel"/>, bits 0-4, on <see cref="Airflow"/>'s
/// scale: the pressure the moved gas makes in the cell's air in one SSair cycle).
/// </summary>
public static class AirflowVents
{
    /// <summary>The byte of a kind and a level.</summary>
    public static byte Pack(AirflowVentKind kind, int level)
    {
        if (kind is not (AirflowVentKind.Out or AirflowVentKind.In))
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Out or In");
        if (level < 1 || level > Airflow.MaxLevel)
            throw new ArgumentOutOfRangeException(nameof(level), level, "a level 1.." + Airflow.MaxLevel);
        return (byte)(((int)kind << 5) | level);
    }

    public static AirflowVentKind KindOf(byte cell) => (AirflowVentKind)(cell >> 5);

    /// <summary>Whether a byte is a device's air movement (<see cref="Airflow.Clear"/> or Out/In with a level 1..31).</summary>
    public static bool IsVent(byte cell)
    {
        if (cell == Airflow.Clear) return true;
        int kind = cell >> 5, level = cell & 31;
        return kind is (int)AirflowVentKind.Out or (int)AirflowVentKind.In && level >= 1;
    }
}

/// <summary>Version 7: a floor device's cell and its air movement byte (<see cref="AirflowVents"/>; <see cref="Airflow.Clear"/>: it stopped).</summary>
public readonly record struct AirflowVent(int X, int Y, int Z, byte Cell);

/// <summary>Consecutive cells of one row: the cells (<see cref="Airflow"/>) of x = <see cref="X0"/> onwards on row <see cref="Y"/> of level <see cref="Z"/>.</summary>
public readonly record struct AirflowRun(int X0, int Y, int Z, ushort[] Cells);

/// <summary>
/// Version 6, server to client on the State channel after the tick's Delta (and after the MapGrid of a join): the changes of
/// the air flow of the cells around the player since the last update. The client starts with no flow anywhere (and drops
/// it all when a MapGrid arrives); a cell far from the player is cleared before it leaves the server's interest.
/// </summary>
public sealed class AirflowUpdate
{
    /// <summary>The runs, at most <see cref="Limits.MaxAirflowRuns"/> with at most <see cref="Limits.MaxAirflowCells"/> cells in all.</summary>
    public List<AirflowRun> Runs { get; } = new();

    /// <summary>Version 7: the floor devices whose air movement changed, at most <see cref="Limits.MaxAirflowVents"/>.</summary>
    public List<AirflowVent> Vents { get; } = new();
}
