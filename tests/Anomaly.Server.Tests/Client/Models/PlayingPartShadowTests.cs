using System.IO;
using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared.Models;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>
/// The lamps keep their shadows while a part of a model blinks or plays an overlay's frames (ChunkBatch.SetModelTransform's plays), so the shadow holds it as it
/// stood when it was drawn. That goes unseen for a part within its model's body, or no farther out than a shadow's bias (0.1 m, LightLayer.LampShadowBias).
/// </summary>
public sealed class PlayingPartShadowTests
{
    private static string Root => Path.GetDirectoryName(ModelCatalog.Locate()!)!;

    private static ModelCatalog Catalog => ModelCatalog.Parse(File.ReadAllText(Path.Combine(Root, ModelCatalog.FileName)));

    private static bool Plays(ModelPart part) => part.BlinkOn > 0f || part.AnimState != null;

    [Fact]
    public void APartThatBlinksStaysAtItsModelsBodyOrCastsNoShadow()
    {
        ModelEntry[] entries = Catalog.Entries.Where(e => e.Parts.Values.Any(Plays)).ToArray();
        Assert.Contains(entries, e => e.Id == "shield_wall_generator");
        Assert.Contains(entries, e => e.Id == "security_camera_emp");
        foreach (ModelEntry entry in entries)
        {
            (Vector3 Min, Vector3 Max) body = Box(entry, entry.Parts.Values.Where(p => !Plays(p) && p.AnimFrame <= 0).ToArray());
            foreach (ModelPart part in entry.Parts.Values.Where(p => Plays(p) && p.CastsShadow))
            {
                (Vector3 Min, Vector3 Max) box = Box(entry, part);
                Vector3 beyond = Vector3.Max(body.Min - box.Min, box.Max - body.Max);
                Assert.True(Math.Max(beyond.X, Math.Max(beyond.Y, beyond.Z)) < 0.1f, $"{entry.Id}, {part.Name}: {beyond} beyond the body");
            }
        }
    }

    [Fact]
    public void OnlyArcsAndSparksCastNoShadow()
    {
        string[] none = Catalog.Entries.SelectMany(e => e.Parts.Values.Where(p => !p.CastsShadow).Select(p => $"{e.Id} {p.Name}")).Order(StringComparer.Ordinal).ToArray();
        string[] sparks = new[] { "security_camera_emp", "security_camera_xray_emp" }.SelectMany(id => Enumerable.Range(0, 4).Select(n => $"{id} Light_{n}")).ToArray();
        Assert.Equal(sparks.Concat(Enumerable.Range(0, 8).Select(n => $"shield_wall_generator Powered_Arc_{n}")), none);
    }

    // where the parts stand in their model, also those built about a hinge
    private static (Vector3 Min, Vector3 Max) Box(ModelEntry entry, params ModelPart[] parts)
    {
        Vector3[] at = parts.SelectMany(p => ModelMesh.Build(GlbFile.Read(File.ReadAllBytes(Path.Combine(Root, p.File))), entry, p with { Pivot = false }, 2f, 2f, 0.75f).Positions).ToArray();
        return (at.Aggregate(Vector3.Min), at.Aggregate(Vector3.Max));
    }
}
