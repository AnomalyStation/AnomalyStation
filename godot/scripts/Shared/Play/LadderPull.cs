using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Owner: D325 (multi-z). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// DEVIATION(DV397): where a ladder's climber is drawn over the climb. tg climbs from any tile beside the ladder; in 3D a body climbing beside the
/// rails looked broken (the owner, 2026-11-11), so over an announced ride (DV371) that starts by a ladder the drawn place eases onto the spot before
/// its rails (<see cref="LadderBody.Front"/>), where the server puts the climber on the other level when the climb ends. A climb given up eases back.
/// One per entity; <see cref="Pull"/> once per frame.
/// </summary>
public sealed class LadderPull
{
    /// <summary>Seconds from the climb's start (as it is first drawn) to the ladder.</summary>
    public const double InSeconds = 0.3;

    /// <summary>Seconds to ease back to the body's own place after a climb ended without arriving.</summary>
    public const double OutSeconds = 0.25;

    private RideState _ride;
    private int _from;
    private float _toX, _toY;
    private double _share;

    /// <summary>
    /// Where to draw a thing whose own place is (<paramref name="x"/>, <paramref name="y"/>) on level <paramref name="z"/> (BYOND tiles), <paramref name="ride"/> its
    /// newest announced ride, <paramref name="ladderDir"/> the dir of a ladder standing on a tile, 0 for none, <paramref name="dt"/> real seconds since the last frame.
    /// </summary>
    /// <remarks>
    /// DV1700: a stepladder's climber (<paramref name="stepladderDir"/> gives a stepladder's dir on a tile, 0 for none) is drawn on the step side
    /// it climbs: going up, the side nearest it beside the ladder; going down from its top, the side its <paramref name="dir"/> faces along the
    /// ladder, else the ladder's front, the other side when that tile is solid, as the server lands it (<c>obj_structure_stepladder.landing_turf</c>).
    /// </remarks>
    public (float X, float Y) Pull(float x, float y, int z, RideState ride, double renderTick, long newestTick, double dt, Func<int, int, int, byte> ladderDir,
        Func<int, int, int, byte> stepladderDir = null, byte dir = 0, Func<int, int, int, bool> isSolid = null)
    {
        if (!ride.IsNone && ride != _ride && (TryStepladder(x, y, z, ride.Dz, dir, stepladderDir, isSolid, out float lx, out float ly) || TryLadder(x, y, z, ladderDir, out lx, out ly)))
            (_ride, _from, _toX, _toY) = (ride, z, lx, ly);
        // as LevelRise: held until the drawn level changes, or the ride clearly ended without arriving
        bool holding = !_ride.IsNone && z == _from
            && !(ride.IsNone && (newestTick < _ride.EndTick - 2 || renderTick > _ride.EndTick + LevelRise.Grace));
        // by the frames' clock, not the ride's ticks: a ride first drawn a few ticks after its start still eases in from where the body is
        if (holding)
            _share = Math.Min(1, _share + Math.Max(0, dt) / InSeconds);
        else
        {
            _ride = RideState.None;
            _share = Math.Max(0, _share - Math.Max(0, dt) / OutSeconds);
        }
        if (_share <= 0)
            return (x, y);
        float s = (float)(_share * _share * (3 - 2 * _share));
        return (x + (_toX - x) * s, y + (_toY - y) * s);
    }

    /// <summary>How much of the way onto the ladder the drawn place is (0 to 1): how far a body is drawn climbing.</summary>
    public double Share => _share;

    /// <summary>DV1700: how far from a stepladder's centre its climber is drawn, tiles: on its steps, half way up their slope.</summary>
    public const float StepladderReach = 0.35f;

    // DV1700: the spot on a stepladder's step side for a climb up from beside it, or down from the tile over it
    private static bool TryStepladder(float x, float y, int z, int dz, byte dir, Func<int, int, int, byte> stepladderDir, Func<int, int, int, bool> isSolid, out float lx, out float ly)
    {
        lx = ly = 0;
        if (stepladderDir == null || dz == 0)
            return false;
        int cx = (int)MathF.Round(x), cy = (int)MathF.Round(y);
        if (dz < 0)
        {
            byte ladder = stepladderDir(cx, cy, z - 1);
            if (ladder == 0)
                return false;
            byte side = dir == ladder || dir == Reverse(ladder) ? dir : ladder;
            (float sx, float sy) = Step(side);
            // a blocked side is not landed on: the other one (the server also skips an edge closed by a window, which the replica cannot tell)
            if (isSolid != null && isSolid(cx + (int)sx, cy + (int)sy, z - 1))
                (sx, sy) = (-sx, -sy);
            (lx, ly) = (cx + sx * StepladderReach, cy + sy * StepladderReach);
            return true;
        }
        float best = float.MaxValue;
        for (int ty = cy - 1; ty <= cy + 1; ty++)
        {
            for (int tx = cx - 1; tx <= cx + 1; tx++)
            {
                byte ladder = stepladderDir(tx, ty, z);
                if (ladder == 0)
                    continue;
                foreach (byte side in new[] { ladder, Reverse(ladder) })
                {
                    (float sx, float sy) = Step(side);
                    float px = tx + sx * StepladderReach, py = ty + sy * StepladderReach;
                    float d = (px - x) * (px - x) + (py - y) * (py - y);
                    if (d < best)
                        (best, lx, ly) = (d, px, py);
                }
            }
        }
        return best < float.MaxValue;
    }

    private static byte Reverse(byte dir) => (byte)(((dir & 0x55) << 1) | ((dir & 0xAA) >> 1));

    private static (float X, float Y) Step(byte dir) => ((dir & 4) != 0 ? 1 : (dir & 8) != 0 ? -1 : 0, (dir & 1) != 0 ? 1 : (dir & 2) != 0 ? -1 : 0);

    // The nearest spot before a ladder on the thing's tile or one beside it (tg's in_range).
    private static bool TryLadder(float x, float y, int z, Func<int, int, int, byte> ladderDir, out float lx, out float ly)
    {
        lx = ly = 0;
        if (ladderDir == null)
            return false;
        int cx = (int)MathF.Round(x), cy = (int)MathF.Round(y);
        float best = float.MaxValue;
        for (int ty = cy - 1; ty <= cy + 1; ty++)
        {
            for (int tx = cx - 1; tx <= cx + 1; tx++)
            {
                byte ladder = ladderDir(tx, ty, z);
                if (ladder == 0)
                    continue;
                (int fx, int fy) = LadderBody.Front(tx, ty, ladder, MotionMath.Quantize(MotionMath.DefaultRadius));
                float sx = MotionMath.ToTiles(fx), sy = MotionMath.ToTiles(fy);
                float d = (sx - x) * (sx - x) + (sy - y) * (sy - y);
                if (d < best)
                    (best, lx, ly) = (d, sx, sy);
            }
        }
        return best < float.MaxValue;
    }
}
