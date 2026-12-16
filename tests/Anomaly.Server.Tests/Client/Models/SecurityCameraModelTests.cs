using System.IO;
using System.Linq;
using Anomaly.Client.Shared.Models;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>
/// The security camera's models are one mesh per frame of tg's sweep (ModelPart.AnimFrame): each frame of the camera state has its body and its light, and an
/// EMPed camera is the off body with the sparks of camera_emp's four frames.
/// </summary>
public sealed class SecurityCameraModelTests
{
    private static ModelCatalog Catalog => ModelCatalog.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(ModelCatalog.Locate()!)!, ModelCatalog.FileName)));

    [Fact]
    public void AnEnabledCameraHasABodyAndALightForEachFrameOfItsSweep()
    {
        ModelEntry on = Catalog.Find("icons/obj/machines/camera.dmi", "camera");
        Assert.Equal("security_camera_on", on?.Id);
        Assert.Equal(Enumerable.Range(0, 7), on.Parts.Values.Where(p => p.Name == "model" || p.Name.StartsWith("Body_")).Select(p => p.AnimFrame).Order());
        Assert.Equal(Enumerable.Range(0, 7), on.Parts.Values.Where(p => p.Name.StartsWith("Light_")).Select(p => p.AnimFrame).Order());
        Assert.All(on.Parts.Values, p => Assert.Null(p.AnimState));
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
