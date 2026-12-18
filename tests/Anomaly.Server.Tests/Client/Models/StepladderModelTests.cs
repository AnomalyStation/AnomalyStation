using System.IO;
using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared.Models;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>
/// The deployed stepladder: its top meets the next level's floor whatever the level's height, and its legs and steps play the model's unfold clip while
/// it shows its unfolding state and the fold clip while it folds (ModelEntry.Clips), each part moved from the open rest pose its mesh is built in.
/// </summary>
public sealed class StepladderModelTests
{
    private static string Root => Path.GetDirectoryName(ModelCatalog.Locate()!)!;
    private static ModelCatalog Catalog => ModelCatalog.Parse(File.ReadAllText(Path.Combine(Root, ModelCatalog.FileName)));

    private static readonly string[] Moving = { "Steps_Front", "Steps_Rear", "Spreaders_Front", "Spreaders_Rear", "Sleeves_Front", "Sleeves_Rear" };

    private static ModelEntry Ladder(string state) => Catalog.Find("icons/obj/custom/stepladder.dmi", state)!;

    private static GlbFile FileOf(ModelEntry ladder) => GlbFile.Read(File.ReadAllBytes(Path.Combine(Root, ladder.Parts["model"].File)));

    [Fact]
    public void ItsStatesBindTheClips()
    {
        foreach (string state in new[] { "stepladder", "stepladder_unfolding", "stepladder_folding" })
            Assert.Equal("stepladder", Ladder(state).Id);
        ModelEntry ladder = Ladder("stepladder");
        Assert.Equal("unfold", ladder.Clips["stepladder_unfolding"]);
        Assert.Equal("fold", ladder.Clips["stepladder_folding"]);
        Assert.False(ladder.Clips.ContainsKey("stepladder"));
        Assert.Equal(7, ladder.Parts.Count);
    }

    [Theory]
    [InlineData(2f)]
    [InlineData(3.5f)]
    public void ItsTopMeetsTheLevelAbove(float wall)
    {
        ModelEntry ladder = Ladder("stepladder");
        ModelMeshData top = ModelMesh.Build(FileOf(ladder), ladder, ladder.Parts["model"], 2f, wall, .75f);
        Assert.Equal(wall, top.Positions.Max(p => p.Y), 3);
        Assert.InRange(top.Positions.Max(p => p.X) - top.Positions.Min(p => p.X), 0.9f, 1.3f); // its width stays a ladder's at any height
    }

    [Fact]
    public void UnfoldEndsOpenAndFoldStartsOpen()
    {
        ModelEntry ladder = Ladder("stepladder");
        GlbFile file = FileOf(ladder);
        ModelClip unfold = ModelClip.Of(file, "unfold"), fold = ModelClip.Of(file, "fold");
        Assert.Equal(1f, unfold.Length, 3);
        Assert.Equal(1f, fold.Length, 3);
        Assert.False(unfold.Keys("Top_Platform"));
        foreach (string node in Moving)
        {
            Assert.True(unfold.Keys(node), node);
            Assert.True(Near(unfold.Delta(node, 1f), Matrix4x4.Identity), node + ": unfold ends at rest");
            Assert.True(Near(fold.Delta(node, 0f), Matrix4x4.Identity), node + ": fold starts at rest");
            Assert.True(Near(unfold.Delta(node, 0f), fold.Delta(node, 1f)), node + ": both folded the same");
            Assert.True(Near(unfold.Delta(node, 5f), Matrix4x4.Identity), node + ": held at its last frame");
        }
        Assert.Contains(Moving, node => !Near(unfold.Delta(node, 0f), Matrix4x4.Identity));
    }

    [Fact]
    public void TheFittedMoveKeepsTheFoldedShapeAtAnyHeight()
    {
        // a fit of 2 m by 3.5 m (the level's height): the folded part fitted, the same as the folded file's part fitted
        ModelEntry ladder = Ladder("stepladder");
        GlbFile file = FileOf(ladder);
        ModelClip unfold = ModelClip.Of(file, "unfold");
        const float wall = 3.5f;
        (float sx, float sy) = ModelMesh.Scale(ladder, 2f, wall, .75f);
        var s = Matrix4x4.CreateScale(sx, sy, sx);
        foreach (string node in Moving)
        {
            ModelMeshData rest = ModelMesh.Build(file, ladder, ladder.Parts[node], 2f, wall, .75f);
            ModelMeshData source = ModelMesh.Build(file, ladder, ladder.Parts[node], 2f, 2f, .75f); // fit 1: the file's own frame (the source is 2 m)
            Matrix4x4 fitted = unfold.FittedDelta(node, 0f, sx, sy, sx), own = unfold.Delta(node, 0f);
            for (int i = 0; i < rest.Positions.Length; i += 7)
            {
                Vector3 expected = Vector3.Transform(Vector3.Transform(source.Positions[i], own), s);
                Assert.True(Vector3.Distance(expected, Vector3.Transform(rest.Positions[i], fitted)) < 1e-3f, node);
            }
        }
    }

    private static bool Near(Matrix4x4 a, Matrix4x4 b)
    {
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 4; c++)
                if (MathF.Abs(a[r, c] - b[r, c]) > 2e-3f)
                    return false;
        return true;
    }
}
