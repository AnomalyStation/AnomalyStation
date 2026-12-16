using System;
using System.IO;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>
/// Sandbags and hedges are joining kits, as tables are, and the catalog's one-model-for-many-states entries read their live-frame switch.
/// </summary>
public sealed class SandbagPieceTests
{
    private static string Root => Path.GetDirectoryName(ModelCatalog.Locate()!)!;
    private static ModelCatalog Catalog => ModelCatalog.Parse(File.ReadAllText(Path.Combine(Root, ModelCatalog.FileName)));

    [Theory]
    [InlineData("sandbags-0", "single", 0)]
    [InlineData("sandbags-4", "end", 0)] // east
    [InlineData("sandbags-12", "straight", 0)] // east and west
    [InlineData("sandbags-3", "straight", 1)] // north and south
    [InlineData("sandbags-5", "cornerOpen", 0)] // north and east: an L
    [InlineData("sandbags-21", "corner", 0)] // the same with its north-east diagonal: a block's corner
    [InlineData("sandbags-255", "center", 0)]
    public void SandbagsPickAndTurnAModuleOfTheirKit(string state, string part, int turns)
    {
        ModelEntry kit = Catalog.Find("icons/obj/smooth_structures/sandbags.dmi", state);
        Assert.Equal("sandbags", kit?.Id);
        ModelPlacement placed = Assert.Single(ModelRules.Choose(kit, state, 0, 0));
        Assert.Equal(part, placed.Part);
        Assert.Equal(turns * MathF.PI / 2f, placed.Yaw, 4);
    }

    [Theory]
    [InlineData("hedge-0", "single", 0)]
    [InlineData("hedge-12", "straight", 0)]
    [InlineData("hedge-3", "straight", 1)]
    [InlineData("hedge-21", "corner", 0)]
    [InlineData("hedge-255", "center", 0)]
    public void HedgesJoinAsTheSandbagsDo(string state, string part, int turns)
    {
        ModelEntry kit = Catalog.Find("icons/obj/smooth_structures/hedge.dmi", state);
        Assert.Equal("hedge", kit?.Id);
        ModelPlacement placed = Assert.Single(ModelRules.Choose(kit, state, 0, 0));
        Assert.Equal(part, placed.Part);
        Assert.Equal(turns * MathF.PI / 2f, placed.Yaw, 4);
    }

    [Fact]
    public void ABonfiresGrillIsAModelOfItsOwnLeftOutOfItsPicture()
    {
        ModelEntry bonfire = Catalog.Find("icons/obj/service/hydroponics/equipment.dmi", "bonfire_on_fire", new[] { "bonfire_grill" });
        Assert.Equal("bonfire", bonfire?.Id);
        Assert.Equal(new[] { "bonfire_grill" }, bonfire.ModelOverlays);
        Assert.Equal(new[] { "bonfire_grill" }, bonfire.Parts["Grill"].Overlays);
        Assert.Equal(new[] { "bonfire_rod" }, bonfire.Parts["Stake"].Overlays);
    }

    [Fact]
    public void AMarkerBeaconOfAnyColourIsOneLiveModel()
    {
        ModelEntry beacon = Catalog.Find("icons/obj/mining.dmi", "markerteal-on");
        Assert.Equal("marker_beacon", beacon?.Id);
        Assert.True(beacon.LiveAnyState);
        Assert.False(Catalog.Find("icons/obj/pipes_n_cables/hydrochem/plumbers.dmi", "buffer_red")!.LiveAnyState); // a variant of its frame's state already
        Assert.Equal("icons/obj/smooth_structures/platform/window_frame_normal.dmi",
            Catalog.Find("icons/obj/smooth_structures/platform/window_frame_wood.dmi", "window_frame_wood-5")?.FrameSheet);
    }
}
