using System;
using System.Numerics;

namespace Anomaly.Client.Shared;

/// <summary>
/// Motes of dust that stand still in open space around an eye, so that whoever flies sees which way and how fast (engine-free; <c>Render/SpaceDust.cs</c> draws them). They fill a
/// box around the eye; one that the eye leaves behind comes back at the opposite side, so the same ones are enough for any distance.
/// </summary>
public sealed class DustField
{
    public const int Count = 700;

    /// <summary>From the eye to a side of the box, in metres. The motes fade out before it, so none is seen to come or go.</summary>
    public const float Reach = 12f;

    /// <summary>For how long a mote leaves its streak, in seconds, and the longest streak in metres.</summary>
    public const float Exposure = 0.045f, LongestStreak = 0.6f;

    // Every mote is asked again this many frames apart whether it is in the open: a wall may have been built around it.
    private const int AskEvery = 60;

    // A step faster than this is no flight: a teleport, another body's eyes.
    private const float FastestFlight = 80f;

    private readonly Vector3[] _at = new Vector3[Count];
    private readonly bool[] _open = new bool[Count];
    private int _turn;
    private Vector3? _last;

    public DustField(int seed = 1)
    {
        var random = new Random(seed);
        for (int i = 0; i < Count; i++)
            _at[i] = new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * (2f * Reach);
    }

    /// <summary>The eye's velocity, evened out over a few frames.</summary>
    public Vector3 Velocity { get; private set; }

    /// <summary>How strongly the dust is seen, 0 to 1: not at all from inside, faintly at rest, fully in flight.</summary>
    public float Strength { get; private set; }

    /// <summary>What a mote leaves behind in the eye: the way it goes past while it is seen.</summary>
    public Vector3 Streak
    {
        get
        {
            Vector3 way = Velocity * Exposure;
            float length = way.Length();
            return length > LongestStreak ? way * (LongestStreak / length) : way;
        }
    }

    public Vector3 At(int mote) => _at[mote];

    /// <summary>Whether the mote is in open space, and so to be drawn.</summary>
    public bool IsOpen(int mote) => _open[mote];

    /// <summary>
    /// One frame. <paramref name="body"/> is what flies (its way gives the velocity), <paramref name="eye"/> where it is seen from, <paramref name="open"/> whether a point is in open
    /// space; <paramref name="changed"/> is called for each mote that went elsewhere, appeared or vanished.
    /// </summary>
    public void Step(Vector3 body, Vector3 eye, float seconds, Func<Vector3, bool> open, Action<int> changed)
    {
        if (seconds > 0f)
        {
            Vector3 way = body - (_last ?? body);
            _last = body;
            Velocity = way.Length() > FastestFlight * seconds + 0.5f ? Vector3.Zero : Vector3.Lerp(Velocity, way / seconds, 1f - MathF.Exp(-seconds / 0.08f));
            float seen = open(body + Vector3.UnitY) ? 0.25f + 0.75f * Math.Clamp(Velocity.Length() / 3f, 0f, 1f) : 0f;
            Strength += (seen - Strength) * (1f - MathF.Exp(-seconds / 0.25f));
        }
        if (Strength < 0.01f)
            return;
        _turn = (_turn + 1) % AskEvery;
        for (int i = 0; i < Count; i++)
        {
            Vector3 at = _at[i], near = new(Wrap(at.X, eye.X), Wrap(at.Y, eye.Y), Wrap(at.Z, eye.Z));
            bool moved = near != at;
            if (!moved && i % AskEvery != _turn)
                continue;
            _at[i] = near;
            bool now = open(near);
            if (!moved && now == _open[i])
                continue;
            _open[i] = now;
            changed(i);
        }
    }

    // The same place in the box around the eye; one that is in it already keeps its exact number.
    private static float Wrap(float at, float eye)
        => MathF.Abs(at - eye) <= Reach ? at : at - 2f * Reach * MathF.Round((at - eye) / (2f * Reach));
}
