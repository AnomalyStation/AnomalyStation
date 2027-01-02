using System.IO;
using System.Linq;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>
/// Which batches are drawn a second time for their glass (ChunkBatch.SetGlass). One wrongly left out would lose its glass: the first pass leaves those pixels to
/// the second.
/// </summary>
public sealed class GlassPassTests
{
    private static string Root => Path.GetDirectoryName(ModelCatalog.Locate()!)!;

    private static ModelMeshData Build(ModelEntry entry, ModelPart part, int material = -1)
        => ModelMesh.Build(GlbFile.Read(File.ReadAllBytes(Path.Combine(Root, part.File))), entry, part, 2f, 2f, 0.75f, material);

    [Fact]
    public void AMeshHasGlassExactlyWhenTheShaderSeesAGlassFaceInIt()
    {
        ModelCatalog catalog = ModelCatalog.Parse(File.ReadAllText(Path.Combine(Root, ModelCatalog.FileName)));
        ModelEntry camera = catalog.Entries.Single(e => e.Id == "security_camera_on"), showcase = catalog.Entries.Single(e => e.Id == "display_case");
        // the camera's body is solid, the glow of its lens is blended
        Assert.All(camera.Parts.Values, p => Assert.Equal(p.Name.StartsWith("Light_"), Build(camera, p).HasGlass));
        Assert.Contains(showcase.Parts.Values, p => Build(showcase, p).HasGlass);
        // prop_atlas.gdshaderinc: bool glass = UV2.y < -8.0
        foreach (ModelMeshData mesh in camera.Parts.Values.Select(p => Build(camera, p)).Concat(showcase.Parts.Values.Select(p => Build(showcase, p))))
            Assert.Equal(mesh.Uv2.Any(uv => uv.Y < -8f), mesh.HasGlass);
    }

    [Fact]
    public void OnlyThePartsThatCarryAPanesShareArePanes()
    {
        int[] panes = Enumerable.Range(0, PieceParts.Count).Where(part => PieceParts.IsPane(part, 0.3f)).ToArray();
        Assert.Equal(new[] { PieceParts.DirectionalWindow, PieceParts.FirelockSouth, PieceParts.FirelockNorth, PieceParts.BlockSouth, PieceParts.BlockNorth, PieceParts.BlockEast,
            PieceParts.BlockWest, PieceParts.BlockTop }, panes);
        Assert.All(panes, part => Assert.False(PieceParts.IsPane(part, 0f)));
    }

    // The shader and IsPane state one rule in two places: whoever changes the shader's finds the other here.
    [Fact]
    public void TheShaderTakesTheSamePartsForPanes()
    {
        string shader = File.ReadAllText(Path.Combine(Root, "..", "..", "shaders", "prop_atlas.gdshaderinc"));
        Assert.Contains("if (want > 16.5 && want < 21.5 || want == 1.0 || want == 11.0 || want == 12.0) {\n\t\t\tv_pane = open;", shader.Replace("\r\n", "\n"));
        Assert.Contains("bool glass = UV2.y < -8.0;", shader);
        Assert.Contains("if (v_glass <= 0.0 && v_pane <= 0.0) {", shader);
    }
}
