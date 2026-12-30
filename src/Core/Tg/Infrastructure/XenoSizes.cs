namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV1713): a xenomorph's drawn height. tg draws an adult on one 32-pixel tile and the royals on a 64-pixel sprite; at the mob scale (0.8) an adult stood 1.4 m, lower
/// than a human, and the queen 3.2 m. Each is drawn at a height of its own: an adult 1.7 m, a praetorian 1.9 m, the queen 3 m. Under a low ceiling she is smaller, as every body
/// that is too high for it (<see cref="Anomaly.Core.Motion.MotionStep.SizeAt"/>). The client draws by it, and the server measures bodies and shots by it.
/// </summary>
public static class XenoSizes
{
    public const float AdultMetres = 1.7f, PraetorianMetres = 1.9f, QueenMetres = 3f;

    // the visible rows of each standing sprite: alien.dmi's alienh (and its kin), alienqueen.dmi's alienp and alienq
    private const int AdultRows = 28, PraetorianRows = 40, QueenRows = 64;

    // a sprite pixel at the tile scale: 2 m to 32 pixels
    private const float MetresPerPixel = 2f / 32f;

    /// <summary>The scale the picture of a xenomorph of <paramref name="typePath"/> is drawn at (the tile scale is 1), in place of the mob scale; null for anything else (a larva).</summary>
    public static float? Scale(string typePath) => Of(typePath) is var (metres, rows) && metres > 0 ? metres / (rows * MetresPerPixel) : null;

    private static (float Metres, int Rows) Of(string typePath)
    {
        if (typePath == null)
            return default;
        if (typePath.StartsWith("/mob/living/carbon/alien/adult/royal/queen", StringComparison.Ordinal) || typePath.StartsWith("/mob/living/basic/alien/queen/large", StringComparison.Ordinal))
            return (QueenMetres, QueenRows);
        if (typePath.StartsWith("/mob/living/carbon/alien/adult/royal", StringComparison.Ordinal))
            return (PraetorianMetres, PraetorianRows);
        if (typePath.StartsWith("/mob/living/carbon/alien/adult", StringComparison.Ordinal) || typePath.StartsWith("/mob/living/basic/alien", StringComparison.Ordinal))
            return (AdultMetres, AdultRows);
        return default;
    }
}
