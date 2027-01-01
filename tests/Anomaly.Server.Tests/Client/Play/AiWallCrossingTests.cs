using System.IO;
using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Client.Interaction;
using Anomaly.Server.Tests.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

public sealed class AiWallCrossingTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void WallOptionsAreIndependent(bool fade, bool binary)
    {
        var options = PlayOptions.Parse("options_version=12");
        Assert.False(options.AiWallCrossing);
        Assert.False(options.AiBinaryMesons);
        options.AiWallCrossing = fade;
        options.AiBinaryMesons = binary;
        var saved = PlayOptions.Parse(options.ToText());
        Assert.False(saved.TrySet("ai_wall_crossing", "invalid", out _));
        Assert.False(saved.TrySet("ai_binary_mesons", "invalid", out _));
        Assert.Equal(fade, saved.AiWallCrossing);
        Assert.Equal(binary, saved.AiBinaryMesons);
    }

    [Fact]
    public void OnlyTheStationAiMainEyeCanStyleCoveredWalls()
    {
        const string ai = "/mob/living/silicon/ai", eye = "/mob/eye/camera/ai";
        Assert.True(AiWallCrossing.MainEye(ai, eye, false));
        Assert.True(AiWallCrossing.MainEye(ai + "/subtype", eye, false));
        Assert.False(AiWallCrossing.MainEye(ai, eye, true));
        Assert.False(AiWallCrossing.MainEye(ai, eye + "/pic_in_pic", false));
        Assert.False(AiWallCrossing.MainEye(ai, ai, false));
        Assert.False(AiWallCrossing.MainEye("/mob/dead/observer", eye, false));
        Assert.False(AiWallCrossing.MainEye("/mob/living/silicon/robot", eye, false));
    }

    [Fact]
    public void OrbitArmSelectsTheActualWallStoreyOnAscentAndDescent()
    {
        float height = TileSpace.LevelHeight;
        var targets = new HashSet<(int X, int Y, int Z)>();
        bool CoveredWall(int x, int y, int z) => (x, y) == (8, 8) && z is 1 or 2;
        Vector3 start = Point(7, 8, height * 0.65f);
        float[] lensHeights = { height * 0.75f, height * 1.25f, height * 0.75f };
        int[][] expectedLevels = { new[] { 1 }, new[] { 1, 2 }, new[] { 1 } };
        for (int i = 0; i < lensHeights.Length; i++)
        {
            AiWallCrossing.Collect(Point(8, 8, lensHeights[i]), start, CoveredWall, targets);
            Assert.Equal(expectedLevels[i], targets.Select(tile => tile.Z).Order().ToArray());
        }

        // A covered upper wall at the same x/y stays independent if the arm itself is entirely above the cap.
        AiWallCrossing.Collect(Point(8, 8, height * 1.25f), Point(6, 8, height * 1.25f), CoveredWall, targets);
        Assert.Equal((8, 8, 2), Assert.Single(targets));

        // Floor/ceiling, uncovered wall, or an unrelated stack are rejected by the caller's wall filter.
        AiWallCrossing.Collect(Point(8, 8, height * 1.25f), start, (x, y, z) => z == 1 && CoveredWall(x, y, z), targets);
        Assert.Equal((8, 8, 1), Assert.Single(targets));
        AiWallCrossing.Collect(Point(7, 8, height), start, CoveredWall, targets);
        Assert.Empty(targets);
    }

    [Fact]
    public void PackedCoverageKeepsChunkEdgesAndStackedMasksIndependent()
    {
        const int width = 16, rows = 2;
        var texels = new byte[width * rows * 2];
        var chunks = new Dictionary<(int, int, int), ulong> { [(0, 0, 1)] = 1UL, [(8, 8, 1)] = ulong.MaxValue, [(8, 8, 2)] = 1UL << 63 };
        MesonView.PackCameraCoverage(chunks, width, rows, texels);
        Assert.False(AiWallCrossing.Covered(chunks, 0, 0, 1));
        Assert.True(AiWallCrossing.Covered(chunks, 7, 7, 1));
        Assert.False(AiWallCrossing.Covered(chunks, 8, 7, 1));
        Assert.True(AiWallCrossing.Covered(chunks, 8, 8, 2));
        Assert.False(AiWallCrossing.Covered(chunks, 15, 15, 2));
        Assert.Equal(0xfe, texels[0]); // (0, 0, 1) is obscured, its neighbors are covered.
        Assert.Equal(0xff, texels[7]); // The last row of the first chunk.
        Assert.Equal(0, texels[8]); // Missing x=8 chunk in the first row.
        Assert.Equal(0, texels[24]); // Same x/y as the covered upper chunk, but no coverage below.
        Assert.Equal(0xff, texels[56]);
        Assert.Equal(0x7f, texels[63]);
        chunks.Clear();
        MesonView.PackCameraCoverage(chunks, width, rows, texels);
        Assert.All(texels, value => Assert.Equal(0, value));

        // open space goes on past tile 1: the picture's chunks wrap round there as well
        chunks[(-8, -16, 1)] = 1UL << 63;
        MesonView.PackCameraCoverage(chunks, width, rows, texels);
        Assert.True(AiWallCrossing.Covered(chunks, -8, -16, 1));
        Assert.False(AiWallCrossing.Covered(chunks, -1, -9, 1));
        Assert.Equal((0xff, 0x7f), (texels[8], texels[15])); // (the second chunk of the first row)
    }

    [Fact]
    public void MainEyeMesonsFollowReplacedAndClearedCameraCoverage()
    {
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(24, 24, 2));
        world.Apply(Msg.Snapshot(10, 1, 0, new[] { "/mob" }, Msg.State(1)));
        MesonCell Eye(int x, int y, int z) => Assert.Single(MesonView.Plan(world, x, y, z, radius: 0, mainAi: true));
        Assert.Equal(MesonCell.None, Eye(10, 9, 1));
        Delta change = Msg.Delta(11, own: 1);
        change.Own.StaticChunks = new() { new StaticChunk(8, 8, 1, 1UL << 9), new StaticChunk(16, 16, 1, 0), new StaticChunk(8, 8, 2, 0) };
        world.Apply(change);
        Assert.Equal(MesonCell.None, Eye(9, 9, 1));
        Assert.Equal(MesonCell.Floor, Eye(10, 9, 1));
        Assert.Equal(MesonCell.Floor, Eye(17, 17, 1));
        Assert.Equal(MesonCell.Floor, Eye(9, 9, 2));
        Assert.Equal(MesonCell.None, Eye(7, 7, 1));
        Assert.Equal(MesonCell.Floor, Assert.Single(MesonView.Plan(world, 7, 7, 1, radius: 0)));
        world.Apply(Msg.Delta(12, own: 1));
        Assert.Equal(MesonCell.Floor, Eye(10, 9, 1));
        change = Msg.Delta(13, own: 1);
        change.Own.StaticChunks = new() { new StaticChunk(16, 16, 1, 0) };
        world.Apply(change);
        Assert.Equal(MesonCell.None, Eye(10, 9, 1));
        Assert.Equal(MesonCell.Floor, Eye(17, 17, 1));
        change = Msg.Delta(14, own: 1);
        change.Own.StaticChunks = new();
        world.Apply(change);
        Assert.Equal(MesonCell.None, Eye(17, 17, 1));
    }

    [Fact]
    public void MovingBetweenStacksClearsTheOldMask()
    {
        var chunks = new Dictionary<(int, int, int), ulong> { [(8, 8, 1)] = 0, [(8, 8, 2)] = 1 };
        var bytes = new byte[64];
        MesonView.PackCameraCoverage(chunks, 16, 2, bytes, z => z == 1);
        Assert.Equal(0xff, bytes[24]);
        Assert.All(bytes.Skip(32), value => Assert.Equal(0, value));
        MesonView.PackCameraCoverage(chunks, 16, 2, bytes, z => z == 2);
        Assert.All(bytes.Take(32), value => Assert.Equal(0, value));
        Assert.Equal(0xfe, bytes[56]);
    }

    [Fact]
    public void TransparentForegroundCannotBorrowCoverageFromTheOpaqueRoomBehindIt()
    {
        const int width = 24, rows = 3;
        var chunks = new Dictionary<(int, int, int), ulong> { [(8, 8, 1)] = 0, [(16, 8, 1)] = 1UL << 8 };
        var packed = new byte[width * rows * 2];
        MesonView.PackCameraCoverage(chunks, width, rows, packed);
        // Reference the shader's instance projection with independently specified camera masks.
        bool At(Vector3 anchor)
        {
            int x = (int)MathF.Floor(anchor.X / TileSpace.TileSize) + 1;
            int y = (int)MathF.Floor(-anchor.Z / TileSpace.TileSize) + 1;
            int level = (int)MathF.Floor((anchor.Y + 0.001f) / TileSpace.LevelHeight);
            int index = (level * rows + (y >> 3)) * width + (x >> 3) * 8 + (y & 7);
            return (packed[index] & (1 << (x & 7))) != 0;
        }
        Vector3 room = Point(9, 9, 0);
        Vector3 pane = Point(9, 9, TileSpace.LevelHeight + 0.01f);
        Assert.True(At(room));
        Assert.False(At(pane)); // same XY, missing upper chunk
        Assert.False(At(Point(7, 9, 0))); // missing side chunk
        Assert.False(At(Point(16, 9, 0))); // supplied but obscured
        Assert.True(At(Point(17, 9, 0)));
        chunks[(8, 8, 2)] = 0;
        MesonView.PackCameraCoverage(chunks, width, rows, packed);
        Assert.True(At(pane));
        chunks.Remove((8, 8, 1));
        MesonView.PackCameraCoverage(chunks, width, rows, packed);
        Assert.False(At(room));
        Assert.True(At(pane));
    }

    private static string Source(string file, [System.Runtime.CompilerServices.CallerFilePath] string here = "")
    {
        string dir = Path.GetDirectoryName(here);
        while (dir != null && !File.Exists(Path.Combine(dir, "AnomalyStation.sln")))
            dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir, "godot", file));
    }

    [Fact]
    public void FreeEyeSkipsFramingAndReachProbesIndependentlyOfFade()
    {
        string scene = Source("scripts/GameScene.cs");
        Assert.Contains("steadyOrbit = aiView && !throughLens && _rig.Mode == CameraMode.Orbit", scene);
        Assert.Contains("offsets, proneAnchor?.Body, steadyOrbit)", scene);
        Assert.Contains("aiOrbit && _options.AiWallCrossing", scene);
        Assert.Contains("_aiWallTargets.Contains(at)", scene);
        Assert.Contains("_aiLensObstructed || replica == null", Source("scripts/GameScene.Interaction.cs"));
        string rig = Source("scripts/CameraRig.cs");
        Assert.Contains("!steadyOrbit && i < 40 && lookHeight", rig);
        Assert.Contains("!steadyOrbit && i < 40 && Mathf.Abs(shoulder)", rig);
        Assert.Contains("steadyOrbit ? (OrbitDistance, OrbitDistance) : OrbitReach", rig);
    }

    [Fact]
    public void LensCellTracksCornersAndTheActualUpperStorey()
    {
        float h = TileSpace.LevelHeight;
        Assert.Equal((7, 7, 1), AiWallCrossing.LensCell(new(13.999f, h - 0.001f, -13.999f)));
        Assert.Equal((8, 8, 2), AiWallCrossing.LensCell(new(14, h, -14)));
        Assert.Equal((8, 7, 2), AiWallCrossing.LensCell(new(14.001f, h + 0.001f, -13.999f)));
    }

    [Fact]
    public void OnlyTheMovingLeafMasksTheLens()
    {
        Vector3 min = new(-1, 0, -0.08f), max = new(0, TileSpace.LevelHeight, 0.08f);
        bool Inside(float x, float z, float open) => AiWallCrossing.InsideSlidingLeaf(new(x, 1, z), min, max, new(-0.8f, 0), open, false);
        Assert.True(Inside(-0.1f, 0, 0));
        Assert.False(Inside(-0.1f, 0, 0.5f));
        Assert.True(Inside(-0.5f, 0, 0.5f));
        Assert.False(Inside(-0.5f, 0, 1));
        Assert.False(Inside(-0.5f, 0.081f, 0));
        Assert.False(Inside(-1.01f, 0, 1));
        Vector3 lip = new(-0.5f, TileSpace.LevelHeight - 0.05f, 0);
        Vector2 lift = new(0, TileSpace.LevelHeight - WorldGeometry.PodDoorLip);
        Assert.True(AiWallCrossing.InsideSlidingLeaf(lip, min, max, lift, 1, false));
        Assert.False(AiWallCrossing.InsideSlidingLeaf(lip, min, max, lift, 1, true));
    }

    [Fact]
    public void DoorBlocksTheRayAndAnEmbeddedLensCannotClickPastIt()
    {
        var world = new PickFixture().WallColumn(8);
        world.AddPiece(20, RenderKind.Airlock, 6, 3, ByondDir.East);
        var ray = PickFixture.Look(3, 3, 1, 0, 0, 20);
        bool inside = false;
        var picker = new WorldPicker(world) { AiCameraTarget = (_, _, _, _) => !inside };
        Assert.Equal(20L, picker.Pick(ray, 0).Id);
        inside = AiWallCrossing.InsidePanel(new(0.2f, 1, 0), PieceParts.AirlockRight, 0, false);
        Assert.True(inside);
        Assert.False(picker.Pick(ray, 0).IsHit);
        Assert.Null(picker.LastShape);
        Assert.False(AiWallCrossing.InsidePanel(new(0.2f, 1, 0), PieceParts.AirlockRight, 0.5f, false));
        Assert.False(AiWallCrossing.InsidePanel(new(0.2f, 1, 0.101f), PieceParts.AirlockRight, 0, false));
        Assert.False(AiWallCrossing.InsidePanel(new(0, 1, 0), PieceParts.FullWindow, 0, false));
    }

    [Fact]
    public void GlassAndPicturesGateTheirOwnInstanceBeforeBlending()
    {
        Assert.Contains("prop_atlas.gdshaderinc", Source("shaders/prop_glass.gdshader"));
        foreach (string file in new[] { "prop_atlas.gdshaderinc", "picture_billboard_translucent.gdshader",
            "picture_billboard_spin.gdshader", "see_mobs.gdshader", "turf_glass.gdshader", "foam_volume.gdshaderinc" })
        {
            string shader = Source("shaders/" + file);
            Assert.Contains("ai_coverage.gdshaderinc", shader);
            string vertex = shader[shader.IndexOf("void vertex()", StringComparison.Ordinal)..shader.IndexOf("void fragment()", StringComparison.Ordinal)];
            Assert.Contains("ai_hidden(MODEL_MATRIX[3].xyz, CAMERA_VISIBLE_LAYERS", vertex);
            Assert.Contains("VERTEX = vec3(0.0)", vertex);
        }
        string guard = Source("shaders/ai_coverage.gdshaderinc");
        Assert.Contains("layers & (1u << 19u)", guard);
        Assert.Contains("distance(camera, main_camera)", guard);
        Assert.Contains("anomaly_ai_map.w <= 0.0", guard);
        Assert.Contains("texelFetch(anomaly_ai_coverage", guard);
        Assert.DoesNotContain("SCREEN_UV", guard);
        string owner = Source("scripts/Render/CameraStatic.cs");
        Assert.Contains("_ExitTree() => Publish(null, Vector4.Zero)", owner);
        int disabled = owner.IndexOf("if (!enabled)", StringComparison.Ordinal);
        Assert.Contains("Publish(null, Vector4.Zero)", owner[disabled..owner.IndexOf("return;", disabled, StringComparison.Ordinal)]);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.6f)]
    [InlineData(1.2f)]
    public void TheSteadyAiOrbitTurnsRoundTheEyeItself(float down)
    {
        // a walking body's orbit looks at a point ahead and to the side, which swings round it as the view turns
        (float ahead, _, float shoulder) = OrbitFraming.Target(down, null, (0.4f, -0.1f, 0f), 0f, 2f);
        Assert.True(ahead > 0f || shoulder != 0f);
        (ahead, float height, shoulder) = OrbitFraming.Target(down, null, (0.4f, -0.1f, 0f), 0f, 2f, steady: true);
        Assert.Equal(0f, ahead);
        Assert.Equal(0f, shoulder);
        Assert.Equal(OrbitFraming.LevelHeight - 0.1f, height); // the same at every pitch, so looking up or down does not slide either
    }

    private static Vector3 Point(int x, int y, float height) => new(TileSpace.WorldX(x), height, TileSpace.WorldZ(y));
}
