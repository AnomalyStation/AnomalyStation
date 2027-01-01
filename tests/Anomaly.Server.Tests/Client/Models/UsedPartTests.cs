using System.IO;
using System.Numerics;
using System.Security.Cryptography;
using Anomaly.Client.Shared.Models;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>The part of a model's image the client stores (ModelFrame.UsedPart), over the repository's own catalog and files: every face shows the pixels it showed with the whole image.</summary>
public class UsedPartTests
{
    private static readonly string Root = Path.GetDirectoryName(ModelCatalog.Locate()!)!;
    private static readonly ModelCatalog Catalog = ModelCatalog.Parse(File.ReadAllText(ModelCatalog.Locate()!));

    // A file that names one of tg's sheets gets a stand-in of 1024 x 1024 pixels: only its size is read here, and the converted sheets are not in the repository.
    private static readonly byte[] Sheet = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, 0, 0, 4, 0, 0, 0, 4, 0];

    private static GlbFile Read(ModelPart part) => GlbFile.Read(File.ReadAllBytes(Path.Combine(Root, part.File)), _ => Sheet);

    private static ModelMeshData Build(GlbFile file, ModelEntry entry, ModelPart part, int index, ModelFrame cut)
        => ModelMesh.Build(file, entry, part, tile: 2f, wallHeight: 2f, tableTop: 0.6f, onlyMaterial: index, frame: cut);

    [Fact]
    public void EveryModelShowsTheSamePixelsFromTheUsedPartOfItsImage()
    {
        var files = new Dictionary<string, GlbFile>();
        var whole = new Dictionary<string, long>();
        var used = new Dictionary<(string, ModelFrame), long>();
        string standIn = Convert.ToHexString(SHA256.HashData(Sheet));
        foreach (ModelEntry entry in Catalog.Entries.Where(e => e.Texture == ModelTexture.Model))
            foreach ((string name, ModelPart part) in entry.Parts)
            {
                if (!files.TryGetValue(part.File, out GlbFile file))
                    files[part.File] = file = Read(part);
                foreach (int index in ModelMesh.MaterialsOf(file, part))
                {
                    if (ModelFrame.UsedPart(entry, file, part, index) is not { } cut)
                        continue;
                    (int width, int height) = ModelMesh.SheetSize(file, file.Materials[index]);
                    Assert.True(cut.X >= 0 && cut.Y >= 0 && cut.X + cut.Width <= width && cut.Y + cut.Height <= height, $"{entry.Id}/{name}: {cut} leaves its image");
                    Vector2[] before = Build(file, entry, part, index, null).Uvs, after = Build(file, entry, part, index, cut).Uvs;
                    Assert.Equal(before.Length, after.Length);
                    for (int i = 0; i < before.Length; i++)
                    {
                        Assert.True(after[i].X is >= 0f and <= 1f && after[i].Y is >= 0f and <= 1f, $"{entry.Id}/{name}: {after[i]} leaves the stored part");
                        // in pixels of the image, from its top: closer than the thousandth by which the shader reads off a pixel's edge
                        double x = cut.X + (double)after[i].X * cut.Width - (double)before[i].X * width, y = cut.Y + (1.0 - after[i].Y) * cut.Height - (1.0 - before[i].Y) * height;
                        Assert.True(Math.Abs(x) < 0.001 && Math.Abs(y) < 0.001, $"{entry.Id}/{name}: a corner moved by {x}, {y} pixels");
                    }
                    string image = Convert.ToHexString(SHA256.HashData(file.Images[file.Materials[index].Image]));
                    if (image == standIn)
                        continue; // its size is not the real sheet's, so it says nothing about the room taken
                    whole[image] = (long)width * height;
                    used[(image, cut)] = (long)cut.Width * cut.Height;
                }
            }
        // many models show corners of the same image: even so, all their parts together are far smaller than the images
        Assert.True(used.Count > 500, $"only {used.Count} parts");
        Assert.True(used.Values.Sum() * 10 < whole.Values.Sum(), $"{used.Values.Sum()} pixels used of {whole.Values.Sum()}");
    }

    [Theory]
    [InlineData("table_fancy_table")] // its own image and a top laid on it for each junction
    [InlineData("table_fancy_table_flipped")] // its own image in the kit's uv
    [InlineData("metal_table")] // a laid top
    [InlineData("emitter")] // a filled image
    public void AModelThatNeedsItsWholeImageKeepsIt(string id)
    {
        ModelEntry entry = Catalog.Entries.Single(e => e.Id == id);
        Assert.Contains(entry.Parts.Values, part => entry.Image != null || entry.SpriteTop || part.Fill);
        foreach (ModelPart part in entry.Parts.Values.Where(p => entry.Image != null || entry.SpriteTop || p.Fill))
        {
            GlbFile file = Read(part);
            Assert.All(ModelMesh.MaterialsOf(file, part), index => Assert.Null(ModelFrame.UsedPart(entry, file, part, index)));
        }
    }
}
