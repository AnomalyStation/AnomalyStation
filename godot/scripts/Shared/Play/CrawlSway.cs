using Anomaly.Core.Motion;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).
// DEVIATION(DV1721): tg has no crawl animation; a crawling body's card rocks in time with the distance crawled, as WalkSway rocks a walker.

/// <summary>
/// A lying body's crawl: its phase (a step every pi, one every <see cref="LyingTuning.CrawlStepMetres"/>) and its strength, which follows the
/// crawling speed so the card settles when the body stops. <see cref="LyingPose"/> turns them into the card's roll, turn and lift.
/// </summary>
public sealed class CrawlSway
{
    /// <summary>The speed of a full sway, metres a second (tg's crawl is slow: about a tile a second).</summary>
    public const double FullMetresPerSecond = 1.5;

    /// <summary>How fast the strength follows the speed (per second).</summary>
    public const double Follow = 8.0;

    public double Phase { get; private set; }
    public double Amount { get; private set; }

    /// <summary>Advances by <paramref name="metres"/> crawled in <paramref name="seconds"/>.</summary>
    public void Step(double metres, double seconds)
    {
        if (seconds <= 0)
            return;
        if (metres > WalkSway.JumpMetres)
            metres = 0;
        double target = Math.Min(metres / seconds / FullMetresPerSecond, 1.0);
        Amount += (target - Amount) * Math.Min(1.0, seconds * Follow);
        Phase = (Phase + metres / Math.Max(LyingTuning.CrawlStepMetres, 0.05) * Math.PI) % (2 * Math.PI);
        if (Amount < 0.01)
        {
            Amount = 0;
            Phase = 0;
        }
    }
}
