using System.IO;
using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared.Models;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>One mesh that holds all pictures of a part that plays them (ModelMeshData.Reel, MapRenderer.JoinPictures): the shader draws the one the instance names.</summary>
public sealed class ModelReelTests
{
    private static string Root => Path.GetDirectoryName(ModelCatalog.Locate()!)!;

    [Theory]
    [InlineData("security_camera_on", "Light_", 7)]
    [InlineData("security_camera_in_use", "Light_", 7)]
    [InlineData("security_camera_emp", "Light_", 4)]
    public void EveryPictureOfACameraIsWholeInItsReel(string id, string named, int count)
    {
        ModelEntry camera = ModelCatalog.Parse(File.ReadAllText(Path.Combine(Root, ModelCatalog.FileName))).Entries.Single(e => e.Id == id);
        (int Frame, ModelMeshData Mesh)[] frames = camera.Parts.Values.Where(p => p.Name.StartsWith(named)).OrderBy(p => p.AnimFrame)
            .Select(p => (p.AnimFrame, ModelMesh.Build(GlbFile.Read(File.ReadAllBytes(Path.Combine(Root, p.File))), camera, p, 2f, 2f, 0.75f))).ToArray();
        Assert.Equal(Enumerable.Range(0, count), frames.Select(f => f.Frame));

        ModelMeshData reel = ModelMeshData.Reel(frames);
        foreach ((int frame, ModelMeshData mesh) in frames)
        {
            // what the shader keeps when the instance names this picture: the picture's own faces, corner by corner
            int[] shown = reel.Indices.Where(i => ModelMeshData.FrameOf(reel.Uv2[i]) == frame).ToArray();
            Assert.Equal(mesh.Indices.Select(i => (mesh.Positions[i], mesh.Normals[i], mesh.Uvs[i])), shown.Select(i => (reel.Positions[i], reel.Normals[i], reel.Uvs[i])));
        }
        Assert.Equal(frames.Any(f => f.Mesh.HasGlass), reel.HasGlass);
    }

    // The lamps keep their shadows while the pictures change, but for those that stand out from the first by a shadow's bias (LightLayer.LampShadowBias).
    [Theory]
    [InlineData("security_camera_on", new int[0])]
    [InlineData("security_camera_panel_open", new int[0])]
    [InlineData("security_camera_xray_on", new[] { 5, 6 })]
    [InlineData("security_camera_xray_in_use", new[] { 5, 6 })]
    [InlineData("security_camera_xray_panel_open", new[] { 5, 6 })]
    public void OnlyAnXrayCamerasLastTwoPicturesStandOut(string id, int[] standingOut)
    {
        ModelEntry camera = ModelCatalog.Parse(File.ReadAllText(Path.Combine(Root, ModelCatalog.FileName))).Entries.Single(e => e.Id == id);
        (int Frame, ModelMeshData Mesh)[] bodies = camera.Parts.Values.Where(p => p.AnimFrame >= 0 && !p.Name.StartsWith("Light_")).OrderBy(p => p.AnimFrame)
            .Select(p => (p.AnimFrame, ModelMesh.Build(GlbFile.Read(File.ReadAllBytes(Path.Combine(Root, p.File))), camera, p, 2f, 2f, 0.75f))).ToArray();
        Assert.Equal(Enumerable.Range(0, 7), bodies.Select(b => b.Frame));
        Assert.Equal(standingOut, ModelMeshData.StandingOut(bodies, 0.1f).Order());
    }

    [Fact]
    public void AMarkedFaceKeepsItsSlideAndItsGlass()
    {
        var plain = new Vector2(-1.5f, ModelMeshData.Uv2Y(1.25f, glass: true, 0.42f));
        Assert.Equal(-1, ModelMeshData.FrameOf(plain));
        for (int frame = 0; frame < 45; frame++)
        {
            Vector2 marked = plain + new Vector2((frame + 1) * ModelMeshData.FrameMark, 0f);
            Assert.Equal(frame, ModelMeshData.FrameOf(marked));
            Assert.Equal(ModelMeshData.SlideOf(plain), ModelMeshData.SlideOf(marked));
            Assert.True(ModelMeshData.IsGlass(marked));
        }
    }

    // The shader and ModelMeshData state one rule in two places: whoever changes the shader's finds the other here.
    [Fact]
    public void TheShaderReadsTheSameMark()
    {
        string shader = File.ReadAllText(Path.Combine(Root, "..", "..", "shaders", "prop_atlas.gdshaderinc"));
        Assert.Contains("float reel = UV2.x > 8.0 ? floor((UV2.x + 8.0) / 16.0) : 0.0;", shader);
        Assert.Contains("other_picture = reel > 0.5 && abs(reel - 1.0 - INSTANCE_CUSTOM.z) > 0.5;", shader);
        Assert.Equal(16f, ModelMeshData.FrameMark);
    }
}
