using System.IO;
using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Models;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>
/// One shadow for the still, solid pieces of a model (ModelMeshData.ShapeOf, MapRenderer.AddShadowShapes). A piece wrongly taken for solid would cast the shadow
/// of its holes, one wrongly left out would cast none.
/// </summary>
public sealed class ModelShadowTests
{
    private static string Root => Path.GetDirectoryName(ModelCatalog.Locate()!)!;

    [Fact]
    public void TheShapeHasEveryFaceOfItsPiecesAndEachCornerOnce()
    {
        ModelEntry bin = ModelCatalog.Parse(File.ReadAllText(Path.Combine(Root, ModelCatalog.FileName))).Entries.Single(e => e.Id == "linen_bin");
        ModelMeshData[] pieces = bin.Parts.Values.Select(p => ModelMesh.Build(GlbFile.Read(File.ReadAllBytes(Path.Combine(Root, p.File))), bin, p, 2f, 2f, 0.75f)).ToArray();
        Assert.True(pieces.Length > 1);

        (Vector3[] positions, int[] indices) = ModelMeshData.ShapeOf(pieces);
        Assert.Equal(pieces.SelectMany(p => p.Indices.Select(i => p.Positions[i])), indices.Select(i => positions[i]));
        Assert.Equal(positions.Length, positions.Distinct().Count());
        Assert.True(positions.Length < pieces.Sum(p => p.Positions.Length));
    }

    [Theory]
    [InlineData(-1f, 255, 255, true, false)] // no glass, no holes
    [InlineData(-1f, 128, 255, true, false)]
    [InlineData(-1f, 127, 255, false, false)] // a pixel under the scissor
    [InlineData(-1f, 0, 0, false, false)] // (a picture without a pixel to draw: left to the shader)
    [InlineData(0.42f, 255, 255, false, true)] // a table's glass
    [InlineData(1f, 0, 170, false, true)] // a door's, by its picture's alpha
    [InlineData(1f, 0, 255, false, false)] // glass with a frame painted on it: the shader draws those pixels as solid ones
    public void APieceCastsItsShapeOrNothingOrWhatTheShaderFinds(float glass, int minAlpha, int maxAlpha, bool solid, bool nothing)
    {
        var piece = new ModelMeshData { Uv2 = new[] { new Vector2(0f, ModelMeshData.Uv2Y(0f, glass >= 0f, glass)) } };
        Assert.Equal(solid, piece.IsSolid((byte)minAlpha));
        Assert.Equal(nothing, piece.CastsNothing((byte)maxAlpha));
    }

    [Fact]
    public void APieceWithSomeGlassIsNeitherSolidNorWithoutAShadow()
    {
        var piece = new ModelMeshData { Uv2 = new[] { Vector2.Zero, new Vector2(0f, ModelMeshData.Uv2Y(0f, true, 0.3f)) } };
        Assert.False(piece.IsSolid(255));
        Assert.False(piece.CastsNothing(255));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 5)]
    [InlineData(32, 32)]
    [InlineData(61, 7)]
    public void TheAlphaRangeFindsTheLowestAndTheHighestWhereverTheyAre(int width, int height)
    {
        var picture = new Raster(width, height);
        int pixels = width * height;
        for (int low = 0; low < pixels; low++)
        {
            // colours beyond every alpha, so that a colour taken for one shows
            for (int i = 0; i < pixels; i++)
                (picture.Pixels[i * 4], picture.Pixels[i * 4 + 1], picture.Pixels[i * 4 + 2], picture.Pixels[i * 4 + 3]) = (0, 255, 0, 200);
            picture.Pixels[low * 4 + 3] = 90;
            (byte min, byte max) = picture.AlphaRange();
            Assert.Equal((90, pixels == 1 ? 90 : 200), ((int)min, (int)max));
            picture.Pixels[low * 4 + 3] = 230;
            (min, max) = picture.AlphaRange();
            Assert.Equal((pixels == 1 ? 230 : 200, 230), ((int)min, (int)max));
        }
    }

    // The shader and ModelMeshData state one rule in two places: whoever changes the shader's finds the other here.
    [Fact]
    public void TheShaderDrawsTheSamePixels()
    {
        string shader = File.ReadAllText(Path.Combine(Root, "..", "..", "shaders", "prop_atlas.gdshaderinc"));
        Assert.Contains("uniform float scissor = 0.5;", shader);
        Assert.Contains("const float GLASS_SOLID = 0.97;", shader);
        Assert.Contains("glass_share = c.a * v_glass;", shader);
        Assert.Contains("if (glass_share < GLASS_SOLID) {", shader);
        Assert.Contains("if (IN_SHADOW_PASS && mode > 5.5 && (COLOR.b > 1.5 || INSTANCE_CUSTOM.w > 7.5)) {", shader); // a lamp's fitting, an arc
    }
}
