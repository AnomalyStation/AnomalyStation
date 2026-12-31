using System;
using System.Collections.Generic;

namespace Anomaly.Client.Shared.Dev;

/// <summary>
/// The hitches of a run: the frames one feels as a jerk. A slow frame among others as slow is not one (the picture is heavy there, but
/// moves evenly); one that takes far longer than those around it is.
/// </summary>
public static class FrameHitches
{
    /// <summary>A frame at or under this many milliseconds is never a hitch.</summary>
    public const float LimitMs = 33;

    /// <summary>How many times as long as the frames around it a hitch takes at the least.</summary>
    public const float Factor = 2;

    /// <summary>How many frames on each side count as those around.</summary>
    public const int Around = 10;

    /// <summary>The number of hitches among the frame times <paramref name="ms"/>, in the order they were drawn.</summary>
    public static int Count(IReadOnlyList<float> ms)
    {
        int hitches = 0;
        for (int i = 0; i < ms.Count; i++)
            if (IsHitch(ms, i))
                hitches++;
        return hitches;
    }

    /// <summary>Whether frame <paramref name="index"/> is a hitch: over <see cref="LimitMs"/> and over <see cref="Factor"/> times the median of up to <see cref="Around"/> frames on each side.</summary>
    public static bool IsHitch(IReadOnlyList<float> ms, int index)
    {
        if (ms[index] <= LimitMs)
            return false;
        var around = new List<float>(2 * Around);
        for (int i = Math.Max(0, index - Around); i <= Math.Min(ms.Count - 1, index + Around); i++)
            if (i != index)
                around.Add(ms[i]);
        if (around.Count == 0)
            return true;
        around.Sort();
        return ms[index] > Factor * around[around.Count / 2];
    }
}
