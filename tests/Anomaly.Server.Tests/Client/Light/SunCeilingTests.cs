using System.IO;
using System.Text.RegularExpressions;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Light;
using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>
/// The sun on a wall where a ceiling ends (a room two decks high, half of it under a glass roof): it falls where its ray says, whatever the viewer's
/// distance. The shadow map alone leaks under the ceiling (<see cref="Leak"/>, Godot's own arithmetic); the ceilings' mask keeps the sun out there.
/// </summary>
public class SunCeilingTests
{
    private const string Iron = "/turf/open/floor/iron", Glass = "/turf/open/floor/glass", Gap = "/turf/open/openspace", Wall = "/turf/closed/wall";
    private const int Width = 9, Height = 10, WallX = 7; // the wall's tiles are x 7 and up; its lit face looks west
    private const int GlassTo = 5; // the roof is glass to this row, iron north of it

    // 54 degrees high, a little north of west: the light comes from under the iron roof's side
    private static readonly (float East, float North, float Up) Sun = (-0.539f, 0.235f, 0.809f);

    [Theory]
    [InlineData(1, 0)] // the presets' sun shadow and shadow softness: low
    [InlineData(2, 2)] // medium
    [InlineData(3, 3)] // high
    [InlineData(4, 4)] // extreme
    [InlineData(2, 5)] // a coarse shadow with the softest edge: the widest leak
    public void TheSunOnAWallAtACeilingsEdgeIsTheSameFromEveryDistance(int sunShadow, int softness)
    {
        byte[][] masks = Masks(Room());
        float lh = TileSpace.LevelHeight, face = (WallX - 1) * TileSpace.TileSize, edge = GlassTo * TileSpace.TileSize;
        int sunny = 0, shaded = 0;
        for (float north = 2.3f; north < 17f; north += 0.37f)
            for (float under = 0.03f; under < 2f * lh; under += 0.07f) // metres under the roof, down the walls of both decks
            {
                float over = north + Sun.North * under / Sun.Up - edge; // where the ray to the sun passes the roof, past the glass's edge
                if (MathF.Abs(over) < 0.15f || MathF.Abs(under - lh) < 0.01f)
                    continue; // the shadow's soft edge; the two decks' joint itself
                bool sun = over < 0f;
                _ = sun ? sunny++ : shaded++;
                foreach (float distance in new[] { 4f, 8f, 14f })
                {
                    float shadowMap = sun || under < Leak(sunShadow, softness, distance) ? 1f : 0f;
                    int deck = under < lh ? 1 : 0;
                    float past = SkyLight.SunPastCeiling(masks[deck], Width + 1, face - SkyLight.SunEdge / 2f, north, under - (1 - deck) * lh, Sun);
                    Assert.True(MathF.Abs(shadowMap * past - (sun ? 1f : 0f)) < 0.001f,
                        $"{north:0.0} m along the wall, {under:0.00} m under the roof, seen from {distance} m: {shadowMap * past} of the sun, not {(sun ? 1 : 0)}");
                }
            }
        Assert.True(sunny > 100 && shaded > 100, $"{sunny} sunny points, {shaded} shaded ones");
    }

    [Fact]
    public void TheShadowMapAloneLeaksMoreInItsFarSplit()
    {
        // what the rule is for: past the medium shadow's first split (6 m) the lit patch jumps from a few centimetres to a metre
        Assert.InRange(Leak(2, 5, 4f), 0.1f, 0.25f);
        Assert.InRange(Leak(2, 5, 8f), 0.9f, 1.3f);
        Assert.Equal(Leak(2, 5, 8f), Leak(2, 5, 14f));
    }

    [Fact]
    public void ACellPassesTheSunUnlessACeilingOrAWholeWallClosesItsHead()
    {
        const byte Covered = 0, Passes = SkyLight.OpenAbove, Open = SkyLight.Open;
        // a row of tiles: the lower deck, the upper one, the roof over that, and whether the lower wall is a diagonal corner
        var columns = new (string Lower, string Upper, string Roof, bool Diagonal)[]
        {
            (Iron, Glass, Iron, false), // under a glass floor, which casts no shadow
            (Iron, Gap, Iron, false),
            (Iron, Iron, null, false),
            (Wall, Gap, Iron, false), // a wall with nothing over it closes its own tile
            (Wall, Gap, Iron, true),  // a shuttle's cut corner leaves half of it
            (Wall, Iron, null, true), // under a floor nothing passes
        };
        var map = new MapGrid { Width = columns.Length, Height = 1, Levels = 2 };
        map.TurfTypes.AddRange(new[] { Iron, Glass, Gap, Wall });
        foreach (var c in columns)
            Add(map, c.Lower, c.Diagonal ? 2 : 1);
        foreach (var c in columns)
            Add(map, c.Upper, 1);
        for (int i = 0; i < columns.Length; i++)
            if (columns[i].Roof != null)
                map.Ceilings.Add(new(i + 1, 1, 2, CeilingState.Of(columns[i].Roof)));
        byte[][] masks = Masks(Replica(map));
        Assert.Equal(new[] { Covered, Passes, Passes, Covered, Covered, Passes, Covered }, masks[0][(columns.Length + 1)..]);
        Assert.Equal(new[] { Covered, Covered, Covered, Open, Covered, Covered, Open }, masks[1][(columns.Length + 1)..]);
    }

    [Fact]
    public void TheSunFallsThroughALaddersHatchWhileItIsOpen()
    {
        var map = new MapGrid { Width = 3, Height = 1, Levels = 2 };
        map.TurfTypes.AddRange(new[] { Iron, Glass, Gap, Wall });
        foreach (string turf in new[] { Iron, Iron, Wall, Iron, Iron, Iron })
            Add(map, turf, 1);
        map.Ceilings.Add(new(2, 1, 1, CeilingState.Of(CeilingState.Plating))); // the hatch is cut out of the ceiling under it too
        ReplicaWorld replica = Replica(map);
        var holes = new HashSet<(int, int, int)> { (2, 1, 2), (3, 1, 2) };
        bool Hole(int x, int y, int z) => holes.Contains((x, y, z));
        Assert.Equal(new byte[] { 0, 0, SkyLight.OpenAbove, 0 }, Masks(replica, Hole)[0][4..]); // over the wall there is nothing to fall into
        holes.Clear();
        Assert.Equal(new byte[] { 0, 0, 0, 0 }, Masks(replica, Hole)[0][4..]);
    }

    [Fact]
    public void TheShaderAsksTheCeilingsForEveryPoint()
    {
        string shader = File.ReadAllText(RepoFile("godot", "shaders", "light_grid.gdshaderinc"));
        Assert.Equal(SkyLight.SunEdge, float.Parse(Regex.Match(shader, @"const float SUN_EDGE = ([\d.]+);").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Contains("share * anomaly_sun_past_ceiling(shown_at", Regex.Match(shader, @"float anomaly_sun_share_of\(.*?\n\}", RegexOptions.Singleline).Value);
        Assert.DoesNotContain("view_distance", Regex.Match(shader, @"float anomaly_sun_past_ceiling\(.*?\n\}", RegexOptions.Singleline).Value);
    }

    // Metres under a ceiling that the sun's shadow map still leaves lit at a distance from the camera. Godot 4.7 moves a point toward the light by
    // shadow_bias / 100 * (the split's width + the pancake size) * the softness' radius (renderer_scene_cull.cpp, light_storage.cpp).
    private static float Leak(int sunShadow, int softness, float distance)
    {
        const float bias = 0.1f, pancake = 20f; // a DirectionalLight3D's defaults, which the sun keeps
        SunShadowPlan plan = SunShadowPlan.For(sunShadow);
        float[] splits = plan.Splits == 2 ? new[] { 0f, 0.1f, 1f } : new[] { 0f, 0.1f, 0.2f, 0.5f, 1f };
        int far = Array.FindIndex(splits, s => s * plan.Distance > distance);
        float from = splits[far - 1] * plan.Distance, to = splits[far] * plan.Distance;
        float corner = to * MathF.Tan(107f / 2f * MathF.PI / 180f) * MathF.Sqrt(1f + 16f / 9f * 16f / 9f); // a wide view, 16:9
        float radius = MathF.Sqrt((to - from) * (to - from) / 4f + corner * corner);
        float soft = new[] { 1f, 1.5f, 2f, 2f, 3f, 4f }[softness];
        return bias / 100f * (2f * radius + pancake) * soft * Sun.Up;
    }

    private static ReplicaWorld Room()
    {
        var map = new MapGrid { Width = Width, Height = Height, Levels = 2 };
        map.TurfTypes.AddRange(new[] { Iron, Glass, Gap, Wall });
        for (int z = 1; z <= 2; z++)
            for (int y = 1; y <= Height; y++)
                for (int x = 1; x <= Width; x++)
                {
                    Add(map, x >= WallX ? Wall : z == 1 ? Iron : Gap, 1);
                    if (z == 2)
                        map.Ceilings.Add(new(x, y, z, CeilingState.Of(y <= GlassTo && x < WallX ? Glass : Iron)));
                }
        return Replica(map);
    }

    private static void Add(MapGrid map, string turf, int look)
    {
        map.Runs.Add(new TurfRun(1, map.TurfTypes.IndexOf(turf)));
        map.AppearanceRuns.Add(new TurfRun(1, look));
        map.FlagRuns.Add(new TurfRun(1, turf == Wall ? CellFlags.Opaque : 0));
    }

    private static ReplicaWorld Replica(MapGrid map)
    {
        map.LinkedBelowLevels.Add(2);
        var replica = new ReplicaWorld();
        replica.Apply(map);
        var snapshot = new Snapshot();
        snapshot.Strings.AddRange(new[] { "wall-0", "shuttle_wall-5-diagonal" });
        snapshot.Appearances.Add(new AppearanceEntry { IconState = TableRef.Public(1) });
        snapshot.Appearances.Add(new AppearanceEntry { IconState = TableRef.Public(2) });
        replica.Apply(snapshot);
        return replica;
    }

    // both decks' masks, lower first, filled in one pass; every cell is what SkyLight.At says of it alone
    private static byte[][] Masks(ReplicaWorld replica, Func<int, int, int, bool> holes = null)
    {
        var cells = new ReplicaLightCells(replica, replica.Map.Width, replica.Map.Height) { LadderHoleAt = holes };
        int w = cells.MaxX + 1;
        var levels = new[] { new byte[w * (cells.MaxY + 1)], new byte[w * (cells.MaxY + 1)] };
        cells.FillSkyStack(levels, 1);
        for (int z = 1; z <= 2; z++)
            for (int y = 1; y <= cells.MaxY; y++)
                for (int x = 1; x < w; x++)
                    Assert.Equal(SkyLight.At(cells, x, y, z), levels[z - 1][y * w + x]);
        return levels;
    }

    private static string RepoFile(params string[] parts)
    {
        for (string dir = AppContext.BaseDirectory; dir != null; dir = Path.GetDirectoryName(dir))
        {
            string candidate = Path.Combine(new[] { dir }.Concat(parts).ToArray());
            if (File.Exists(candidate))
                return candidate;
        }
        throw new FileNotFoundException(string.Join("/", parts));
    }
}
