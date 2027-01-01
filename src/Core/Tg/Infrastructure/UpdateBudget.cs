using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Anomaly.Core.Kernel;

namespace Anomaly.Core.Tg;

/// <summary>
/// How much work the things that fly and slide give the server, counted and not timed (docs/ai/specs/update-budget.md): looks, which find out what goes on around a thing and may wait,
/// and the tiles it comes to, which may not. Counting changes nothing in the round and is no part of its state.
/// Where there is too much of it, <see cref="LookPace"/> lets looks wait.
/// </summary>
public sealed class UpdateBudget
{
    /// <summary>What is counted, in the order of the status line.</summary>
    public enum Work { Flying, Thrown, ItemInWind, Sliding, Tile, Thing, ThingSteered }

    private static readonly ImmutableArray<string> Names = ["flying", "thrown", "items in the wind", "sliding", "tiles entered", "loose things", "loose things steered"];

    private readonly long[] _done = new long[Names.Length];

    /// <summary>How often the items in the wind ask for it, and the loose things (crates, lockers).</summary>
    public readonly LookPace Items = new("items in the wind", 120), Things = new("loose things in the wind", 60);

    public static UpdateBudget Of(World world) => world.GetExtension(static w =>
    {
        var budget = new UpdateBudget();
        w.AddStateHasher(nameof(UpdateBudget), (World _, ref StateHasher h) =>
        {
            budget.Items.Hash(ref h);
            budget.Things.Hash(ref h);
        });
        return budget;
    });

    /// <summary>What the dev command <c>lookpace</c> sets: the looks a tick of the items and of the loose things in the wind, and how near (tiles) is near.</summary>
    public (int Items, int Things, int NearTiles) Settings
    {
        get => (Items.Looks, Things.Looks, Items.NearTiles);
        set => (Items.Looks, Things.Looks, Items.NearTiles, Things.NearTiles) = (value.Items, value.Things, value.NearTiles, value.NearTiles);
    }

    /// <summary>The most looks a tick that can be set (none waits, whatever happens) and the most tiles.</summary>
    public const int MostLooks = 10000, MostNearTiles = 200;

    private readonly Dictionary<string, (int Ticks, long Last)> _paused = new(); // in how many ticks a subsystem of tg's used up its share since the last status line

    internal void Pause(World world, datum_controller_subsystem subsystem)
    {
        (int ticks, long last) = _paused.GetValueOrDefault($"{subsystem.name}");
        if (last != world.Tick) // (it is asked again in the same tick when others left something of theirs)
            _paused[$"{subsystem.name}"] = (ticks + 1, world.Tick);
    }

    internal void Count(Work work) => _done[(int)work]++;

    /// <summary>How often this was done since the last status line.</summary>
    public long Done(Work work) => _done[(int)work];

    /// <summary>The work of the last <paramref name="ticks"/> ticks, as so much a tick, and starts to count anew; null when there was none.</summary>
    public static string TakeStatus(World world, int ticks)
    {
        UpdateBudget budget = Of(world);
        IEnumerable<string> parts = budget._done.Select((done, i) => (done, i)).Where(one => one.done > 0)
            .Select(one => string.Create(CultureInfo.InvariantCulture, $"{Names[one.i]} {one.done / (double)Math.Max(1, ticks):0.#}"));
        string line = string.Join(", ", parts);
        Array.Clear(budget._done);
        foreach (LookPace pace in new[] { budget.Items, budget.Things })
            if (pace.TakeStatus() is string over)
                line += " | over budget: " + over;
        if (budget._paused.Count > 0)
            line += " | paused (ticks): " + string.Join(", ", budget._paused.OrderByDescending(p => p.Value.Ticks).Select(p => $"{p.Key} {p.Value.Ticks}"));
        budget._paused.Clear();
        return line.Length > 0 ? line : null;
    }
}
