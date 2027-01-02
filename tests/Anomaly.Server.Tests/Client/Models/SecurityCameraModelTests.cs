using System.IO;
using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared.Models;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>
/// The security camera's models are one mesh per frame of tg's sweep (ModelPart.AnimFrame): each frame of the camera state has its body and its light, and an
/// EMPed camera is the off body with the sparks of camera_emp's four frames.
/// </summary>
public sealed class SecurityCameraModelTests
{
    private static string Root => Path.GetDirectoryName(ModelCatalog.Locate()!)!;

    private static ModelCatalog Catalog => ModelCatalog.Parse(File.ReadAllText(Path.Combine(Root, ModelCatalog.FileName)));

    [Fact]
    public void AnEnabledCameraHasABodyAndALightForEachFrameOfItsSweep()
    {
        ModelEntry on = Catalog.Find("icons/obj/machines/camera.dmi", "camera");
        Assert.Equal("security_camera_on", on?.Id);
        Assert.Equal(Enumerable.Range(0, 7), on.Parts.Values.Where(p => p.Name == "model" || p.Name.StartsWith("Body_")).Select(p => p.AnimFrame).Order());
        Assert.Equal(Enumerable.Range(0, 7), on.Parts.Values.Where(p => p.Name.StartsWith("Light_")).Select(p => p.AnimFrame).Order());
        Assert.All(on.Parts.Values, p => Assert.Null(p.AnimState));
    }

    // The lamps around keep the shadow of the frame they drew while the camera sweeps on (ChunkBatch.SetModelTransform's plays), as long as no frame stands
    // out from the first by more than the lamps' shadows forgive: a tenth of a metre, LightLayer.LampShadowBias. An X-ray camera's last two frames do, by
    // two pixels, so those two tell the lamps (MapRenderer.NoteFramesStandingOut).
    [Theory]
    [InlineData("security_camera_on", new int[0])]
    [InlineData("security_camera_in_use", new int[0])]
    [InlineData("security_camera_xray_on", new[] { 5, 6 })]
    [InlineData("security_camera_xray_in_use", new[] { 5, 6 })]
    public void OnlyAnXrayCamerasLastTwoFramesStandOutOfThePlaceItsSweepFills(string id, int[] standingOut)
    {
        ModelEntry camera = Catalog.Entries.Single(e => e.Id == id);
        var boxes = camera.Parts.Values.Where(p => !p.Name.StartsWith("Light_")).ToDictionary(part => part.AnimFrame, part =>
        {
            Vector3[] at = ModelMesh.Build(GlbFile.Read(File.ReadAllBytes(Path.Combine(Root, part.File))), camera, part, 2f, 2f, 0.75f).Positions;
            return (Min: at.Aggregate(Vector3.Min), Max: at.Aggregate(Vector3.Max));
        });
        Assert.Equal(Enumerable.Range(0, 7), boxes.Keys.Order());
        Assert.Equal(standingOut, boxes.Where(b => ModelMesh.StandsOut(b.Value, boxes[0], 0.1f)).Select(b => b.Key).Order());
    }

    [Fact]
    public void AnEmpedCameraIsTheOffBodyWithItsSparksFrames()
    {
        ModelEntry emp = Catalog.Find("icons/obj/machines/camera.dmi", "camera_off", new[] { "camera_emp" });
        Assert.Equal("security_camera_emp", emp?.Id);
        Assert.Equal(-1, emp.Parts["model"].AnimFrame);
        Assert.Equal(new[] { 0, 1, 2, 3 }, emp.Parts.Values.Where(p => p.Name.StartsWith("Light_")).Select(p => p.AnimFrame).Order());
        Assert.All(emp.Parts.Values.Where(p => p.Name.StartsWith("Light_")), p => Assert.Equal("camera_emp", p.AnimState));
        Assert.Equal("security_camera_off", Catalog.Find("icons/obj/machines/camera.dmi", "camera_off")?.Id);
    }
}
