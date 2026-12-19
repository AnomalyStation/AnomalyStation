using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV1713): a xenomorph's drawn height. tg draws an adult on one 32-pixel tile and the royals on a 64-pixel sprite; at the mob scale
/// (0.8) an adult stood 1.4 m, lower than a human, and the queen 3.2 m. Each is drawn at a height of its own: an adult 1.7 m, a praetorian 1.9 m,
/// the queen 3 m, and 1.9 m under a roof one level high (a maintenance tunnel), where she stoops. The client draws by it, the server measures the
/// eye a shot starts from and the body part a shot crosses by it.
/// </summary>
public static class XenoSizes
{
    public const float AdultMetres = 1.7f, PraetorianMetres = 1.9f, QueenMetres = 3f, StoopedQueenMetres = 1.9f;

    // the visible rows of each standing sprite: alien.dmi's alienh (and its kin), alienqueen.dmi's alienp and alienq
    private const int AdultRows = 28, PraetorianRows = 40, QueenRows = 64;

    // a sprite pixel at the tile scale: 2 m to 32 pixels
    private const float MetresPerPixel = 2f / 32f;

    /// <summary>The standing height of a xenomorph of <paramref name="typePath"/>, metres; null for anything else (a larva keeps the mob scale).</summary>
    public static float? Metres(string typePath, bool lowRoof) => Of(typePath, lowRoof) is var (metres, _) && metres > 0 ? metres : null;

    /// <summary>The scale its picture is drawn at (the tile scale is 1), in place of the mob scale; null for anything else.</summary>
    public static float? Scale(string typePath, bool lowRoof) => Of(typePath, lowRoof) is var (metres, rows) && metres > 0 ? metres / (rows * MetresPerPixel) : null;

    /// <summary>Whether its size depends on the roof over it (the queen).</summary>
    public static bool Stoops(string typePath) => typePath != null
        && (typePath.StartsWith("/mob/living/carbon/alien/adult/royal/queen", StringComparison.Ordinal) || typePath.StartsWith("/mob/living/basic/alien/queen/large", StringComparison.Ordinal));

    private static (float Metres, int Rows) Of(string typePath, bool lowRoof)
    {
        if (typePath == null)
            return default;
        if (Stoops(typePath))
            return (lowRoof ? StoopedQueenMetres : QueenMetres, QueenRows);
        if (typePath.StartsWith("/mob/living/carbon/alien/adult/royal", StringComparison.Ordinal))
            return (PraetorianMetres, PraetorianRows);
        if (typePath.StartsWith("/mob/living/carbon/alien/adult", StringComparison.Ordinal) || typePath.StartsWith("/mob/living/basic/alien", StringComparison.Ordinal))
            return (AdultMetres, AdultRows);
        return default;
    }

    /// <summary>
    /// A roof one level high over <paramref name="t"/>: a ceiling of its own, or the floor of a level above (not open space, not space), as the
    /// client's <c>BodyEyes.Covered</c> reads it.
    /// </summary>
    public static bool LowRoof(turf t)
    {
        if (t == null || World.CurrentOrNull is not World world)
            return true;
        if (CeilingSystem.Of(world).At((int)Dm.num(t.x), (int)Dm.num(t.y), (int)Dm.num(t.z)).Exists)
            return true;
        return GET_TURF_ABOVE(t) is turf above && above is not turf_open_openspace && above is not turf_open_space;
    }

    /// <summary>The scale of <paramref name="m"/>'s picture as the client draws it: <see cref="Scale"/>, else <paramref name="mobScale"/>.</summary>
    public static float ScaleOf(atom m, float mobScale)
    {
        string path = m == null ? null : DmTypes.PathOf(m.GetType());
        return Scale(path, Stoops(path) && LowRoof(m.loc as turf)) ?? mobScale;
    }

    /// <summary>The height of <paramref name="m"/> standing where it is, metres; null for anything but a xenomorph.</summary>
    public static float? MetresOf(atom m)
    {
        string path = m == null ? null : DmTypes.PathOf(m.GetType());
        return Metres(path, Stoops(path) && LowRoof(m.loc as turf));
    }
}
