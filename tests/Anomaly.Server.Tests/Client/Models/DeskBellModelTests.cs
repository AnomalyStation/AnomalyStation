using System.IO;
using System.Linq;
using Anomaly.Client.Shared.Models;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>
/// A desk bell's ring (tg's flick of desk_bell_ring) presses its plunger: the dome is swapped for the same dome with the model's Press shape key applied
/// while the flick holds its first frame.
/// </summary>
public sealed class DeskBellModelTests
{
    private static string Root => Path.GetDirectoryName(ModelCatalog.Locate()!)!;
    private static ModelCatalog Catalog => ModelCatalog.Parse(File.ReadAllText(Path.Combine(Root, ModelCatalog.FileName)));

    [Fact]
    public void TheRingSwapsTheDomeForItsPressedShape()
    {
        ModelEntry bell = Catalog.Find("icons/obj/service/bureaucracy.dmi", "desk_bell")!;
        Assert.Equal("desk_bell", bell.Id);
        ModelPart dome = bell.Parts["Bell_Dome"], pressed = bell.Parts["Bell_Pressed"];
        Assert.Equal((false, true), (dome.Flick!.Shown, pressed.Flick!.Shown));
        Assert.Equal(1f, pressed.Flick.TargetAt(0));
        Assert.Equal(0f, pressed.Flick.TargetAt(1));
        Assert.Contains("desk_bell_ring", pressed.Flick.States);

        GlbFile file = GlbFile.Read(File.ReadAllBytes(Path.Combine(Root, dome.File)));
        ModelMeshData rest = ModelMesh.Build(file, bell, dome, 2, 2.5f, .75f), down = ModelMesh.Build(file, bell, pressed, 2, 2.5f, .75f);
        Assert.Equal(rest.Positions.Length, down.Positions.Length);
        // only the plunger moves, straight down, by the shape key's 23 mm (the fit's scale is 1)
        var moved = Enumerable.Range(0, rest.Positions.Length).Where(i => rest.Positions[i] != down.Positions[i]).ToArray();
        Assert.InRange(moved.Length, 1, rest.Positions.Length / 2);
        Assert.All(moved, i => Assert.Equal(-0.023f, down.Positions[i].Y - rest.Positions[i].Y, 3));
        Assert.All(moved, i => Assert.Equal((rest.Positions[i].X, rest.Positions[i].Z), (down.Positions[i].X, down.Positions[i].Z)));
    }
}
