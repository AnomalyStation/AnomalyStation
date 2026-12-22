using Anomaly.Core.DmShim;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV1736): what a camera's screen shows. A lens in a 3D room sees farther than tg's 7 tiles and through open space to other
/// levels. Only the screens use this: the AI's camera net keeps tg's <c>can_see</c> and its range.
/// </summary>
public static class CameraSight
{
    /// <summary>tg's camera range, and how far the screen of a camera with at least that range sees. A shorter one (out of focus) keeps its own.</summary>
    public const float NormalRange = 7, ScreenRange = 15;

    // tg's can_see adds one tile around an opening on the level beyond it. A lens looks through it at a slant, so it sees farther past its edge.
    private const int OpeningRing = 3;

    /// <summary>The turfs <paramref name="camera"/>, standing on <paramref name="at"/>, sees: its own level's first.</summary>
    public static DmList Turfs(obj_machinery_camera camera, turf at, bool xray)
    {
        float range = camera.view_range >= NormalRange ? Math.Max(camera.view_range, ScreenRange) : camera.view_range;
        DmList seen = Dm.list();
        foreach (turf tile in WithLinked(xray ? Dm.each<turf>(RANGE_TURFS(range, at)) : view_turfs(range, at), at))
            seen.Add(tile);
        return seen;
    }

    /// <summary>The square of turfs an AI's camera window sees into around <paramref name="at"/>; the camera net still hides what no camera covers.</summary>
    public static List<turf> Around(turf at) => at == null ? new() : WithLinked(Dm.each<turf>(RANGE_TURFS(ScreenRange, at)), at);

    // The turfs of one level, then those on the levels that open space joins to them.
    private static List<turf> WithLinked(IEnumerable<turf> level, turf at)
    {
        var found = new List<turf>(level);
        bool lower = GET_TURF_BELOW(at) != null, higher = GET_TURF_ABOVE(at) != null;
        if (!lower && !higher)
            return found;
        var known = new HashSet<turf>(found, ReferenceEqualityComparer.Instance);
        int own = found.Count;
        for (int i = 0; i < own; i++)
        {
            for (turf t = found[i]; lower && t != null && istransparentturf(t);)
                AddRing(t = GET_TURF_BELOW(t) as turf);
            for (turf t = higher ? GET_TURF_ABOVE(found[i]) as turf : null; t != null && istransparentturf(t); t = GET_TURF_ABOVE(t) as turf)
                AddRing(t);
        }
        return found;

        void AddRing(turf t)
        {
            for (int dy = -OpeningRing; t != null && dy <= OpeningRing; dy++)
                for (int dx = -OpeningRing; dx <= OpeningRing; dx++)
                    if (locate(t.x + dx, t.y + dy, t.z) is turf near && known.Add(near))
                        found.Add(near);
        }
    }
}

public partial class atom_movable_screen
{
    /// <summary>The turfs a camera window's view in perspective sees past its <c>vis_contents</c>, sent to its viewer too; null for every other screen object.</summary>
    public List<turf> FeedTurfs;
}
