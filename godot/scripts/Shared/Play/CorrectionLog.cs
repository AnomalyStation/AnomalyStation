using System.Globalization;
using System.Linq;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

/// <summary>
/// What the client's log says of a correction, when the server had the own body somewhere else than predicted: where, by how much, what the body was doing and what stands
/// there. The faults of movement that a play test meets are found by these lines.
/// </summary>
public sealed class CorrectionLog(ReplicaWorld replica)
{
    // Corrections that follow within half a second have the same cause: they are only counted.
    private const int QuietTicks = 10;

    private const int MostThings = 8;

    // What is in nobody's way.
    private static readonly string[] Left = ["/obj/item", "/obj/effect", "/obj/structure/cable", "/obj/machinery/atmospherics", "/obj/machinery/light", "/obj/structure/disposalpipe"];

    private long _last = -QuietTicks - 1;
    private int _more;

    /// <summary>The line for a correction at <paramref name="tick"/>; null for one that only counts.</summary>
    public string Note(long tick, in MotionState predicted, in MotionState actual, float errorTiles)
    {
        if (tick - _last <= QuietTicks)
        {
            (_last, _more) = (tick, _more + 1);
            return null;
        }
        (int x, int y, int z) = (actual.TileX, actual.TileY, actual.Z);
        IEnumerable<string> things = replica.Entities.Where(e => e.State.Z == z && Math.Abs(e.State.X - x) <= 1 && Math.Abs(e.State.Y - y) <= 1 && !e.IsOwn && !Left.Any(l => e.TypePath.StartsWith(l, StringComparison.Ordinal)))
            .OrderBy(e => Math.Abs(e.State.X - x) + Math.Abs(e.State.Y - y)).ThenBy(e => e.Id).Take(MostThings).Select(e => string.Create(CultureInfo.InvariantCulture, $"{e.TypePath} {e.State.X - x:+0;-0;0},{e.State.Y - y:+0;-0;0}"));
        string line = string.Create(CultureInfo.InvariantCulture,
            $"correction of {errorTiles * TileSpace.TileSize:0.00} m at tick {tick}: predicted {At(in predicted)}, the server has {At(in actual)}; {_more} more since the last; near: {string.Join(", ", things)}");
        (_last, _more) = (tick, 0);
        return line;
    }

    private static string At(in MotionState s) => string.Create(CultureInfo.InvariantCulture,
        $"({s.X / 256.0:0.00}, {s.Y / 256.0:0.00}, {s.Z}) high {s.Height} {s.Driver} yaw {s.Yaw * 360 / 65536}{(s.Slide.Active ? " slides" : "")}{(s.Flow.Active ? " carried" : "")}{(s.Lurch.Active ? " shoved" : "")}{(s.VelH != 0 ? " falls" : "")}");
}
