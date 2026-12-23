using Tx = Anomaly.Client.Texts.client_Shared_World_PostLook;

namespace Anomaly.Client.Shared.World;

// Owner: D298. Engine-free. The post-processing look's choices (the owner, 2026-10-30, picking from the lead's survey: the colour
// grade, the dark distance fog, the film grain and vignette, the bloom of bright things and the edge outlines, each with a setting).

/// <summary>The Look tab's choices and the numbers they stand for.</summary>
public static class PostLook
{
    /// <summary>Godot's tonemappers by the options' value: linear (the look before D298), filmic, AgX.</summary>
    public static readonly (string Label, int Value)[] Tonemaps = { ("linear", 0), ("filmic", 1), (Tx.agx.Text, 2) };

    /// <summary>The dark distance fog: where it starts and where it is whole, in tiles (0: off).</summary>
    public static readonly (string Label, int Tiles)[] Fogs = { ("off", 0), (Tx.near_6_to_16_tiles.Text, 16), (Tx.medium_10_to_24_tiles.Text, 24), (Tx.far_16_to_40_tiles.Text, 40) };

    /// <summary>The bloom's threshold: how bright a pixel must be to glow (the scene's own is 1.3).</summary>
    public static readonly (string Label, int Percent)[] BloomThresholds = { (Tx.low_0_9.Text, 90), (Tx.medium_1_3.Text, 130), (Tx.high_1_8.Text, 180) };

    /// <summary>The edge outlines' width in pixels at 1080 lines (0: off).</summary>
    public static readonly (string Label, int Width)[] Outlines = { ("off", 0), ("thin", 1), ("thick", 2) };

    /// <summary>Where a fog of <paramref name="tiles"/> starts, in tiles: two fifths of the way.</summary>
    public static int FogStart(int tiles) => tiles * 2 / 5;
}
