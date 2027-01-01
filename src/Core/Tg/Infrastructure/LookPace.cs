using System.Collections.Immutable;
using Anomaly.Core.Kernel;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV2070): how often the things of one kind look what goes on around them, when there are more of them than their budget allows (docs/ai/specs/update-budget.md). Only
/// looks may wait, whose answer is as good later: what the wind does to a thing now. What happens to it (a tile's border, a wall, the floor) does not go by this. The budget is
/// counted in looks and never in time, so that the same seed and commands give the same round. Nobody is passed over: each look says when the next one is, at most four times later
/// than usual. Where that is not enough the tick takes longer.
/// </summary>
public sealed class LookPace
{
    // How many times longer than usual the near ones and the far ones wait, from the least to the most.
    private static readonly ImmutableArray<(int Near, int Far)> Steps = [(1, 1), (1, 2), (1, 4), (2, 4)];

    // How often (ticks) what is asked for is compared with the budget.
    private const int Window = 10;

    private readonly string _name;
    private int _step;
    private long _since;
    private double _near, _far; // the looks that were asked for since then, as if none had waited
    private double _asked; // the same since the last status line, the ticks of that and the longest waits
    private long _ticks;
    private int _worst;

    internal LookPace(string name, int looks) => (_name, Looks) = (name, looks);

    /// <summary>The budget: looks a tick for all of them together.</summary>
    public int Looks { get; internal set; }

    /// <summary>How near (tiles) to somebody's body or eye a thing waits the least.</summary>
    public int NearTiles { get; internal set; } = 20;

    /// <summary>Whether there are more of them now than the budget allows.</summary>
    public bool IsOver => _step > 0;

    /// <summary>In how many ticks a thing that looks now looks again, if it usually does so every <paramref name="usual"/> ticks. <paramref name="at"/>: where it is (tiles, levels).</summary>
    internal int Next(World world, long id, int usual, (double X, double Y, double Z) at)
    {
        if (world.Tick - _since >= Window)
            EndWindow(world.Tick);
        bool near = _step > 0 && FarDrift.Of(world).IsNear(world, at, NearTiles);
        int period = usual * (near ? Steps[_step].Near : Steps[_step].Far);
        int wait = period == usual ? usual : period - (int)((world.Tick + id) % period); // (each has a tick of its own, or all that one blast threw would look in the same)
        (near ? ref _near : ref _far) += wait / (double)usual;
        return wait;
    }

    private void EndWindow(long tick)
    {
        long ticks = tick - _since;
        double allowed = Looks * (double)ticks;
        int step = 0;
        while (step < Steps.Length - 1 && _near / Steps[step].Near + _far / Steps[step].Far > allowed)
            step++;
        (_asked, _ticks, _worst) = (_asked + _near + _far, _ticks + ticks, Math.Max(_worst, step));
        (_step, _since, _near, _far) = (step, tick, 0, 0);
    }

    internal void Hash(ref StateHasher h)
    {
        if (_step == 0)
            return; // hashed only when set, as NoClip
        h.Add(0x4C50);
        h.Add(_step);
        h.Add(_near);
        h.Add(_far);
    }

    // What the status log says of it; null when nobody had to wait.
    internal string TakeStatus()
    {
        string line = _worst == 0 ? null
            : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{_name} {_asked / Math.Max(1, _ticks):0} of {Looks} looks a tick, near x{Steps[_worst].Near} far x{Steps[_worst].Far}");
        (_asked, _ticks, _worst) = (0, 0, 0);
        return line;
    }
}
