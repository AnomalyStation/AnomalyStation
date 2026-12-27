using System.Numerics;
using Anomaly.Client.Shared.World;
using Anomaly.Shapes;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>
/// DV397 (the owner, 2026-11-11): a ladder's hatch is a 1.2 x 0.6 m opening at the ladder's side of the tile, not the whole tile: the tile kit's hatch floor and
/// ceiling cover the tile but the opening, each strip with its share of the floor's picture, and the ladder models' frame lines the same opening.
/// </summary>
public sealed class LadderHatchTests
{
    private const float Wall = 2f;

    [Theory]
    [InlineData(TileKitParts.HatchFloor, 0f)]
    [InlineData(TileKitParts.HatchCeiling, Wall)]
    public void TheHatchCoversTheTileButTheOpeningWithTheFloorsPicture(int part, float height)
    {
        List<GeoQuad> strips = WorldGeometry.TileKit(Wall).Where(q => q.Part == part).ToList();
        Assert.Equal(4, strips.Count);
        float area = 0f;
        foreach (GeoQuad q in strips)
        {
            Assert.All(q.Corners, c => Assert.Equal(height, c.Y));
            area += (q.Corners.Max(c => c.X) - q.Corners.Min(c => c.X)) * (q.Corners.Max(c => c.Z) - q.Corners.Min(c => c.Z));
            // the floor's uv: u east, v south, one picture over the tile
            for (int i = 0; i < 4; i++)
                Assert.Equal(new Vector2((q.Corners[i].X + 1f) / 2f, (q.Corners[i].Z + 1f) / 2f), q.Uvs[i]);
        }
        float opening = (WorldGeometry.HatchEast - WorldGeometry.HatchWest) * (WorldGeometry.HatchNorth - WorldGeometry.HatchSouth);
        Assert.Equal(4f - opening, area, 4);
        // the opening's middle (north is -z) is open, the tile's middle is floor
        Vector2 hole = new((WorldGeometry.HatchWest + WorldGeometry.HatchEast) / 2f, -(WorldGeometry.HatchSouth + WorldGeometry.HatchNorth) / 2f);
        Assert.DoesNotContain(strips, q => Covers(q, hole));
        Assert.Contains(strips, q => Covers(q, Vector2.Zero));
    }

    private static bool Covers(GeoQuad q, Vector2 p)
        => p.X > q.Corners.Min(c => c.X) && p.X < q.Corners.Max(c => c.X) && p.Y > q.Corners.Min(c => c.Z) && p.Y < q.Corners.Max(c => c.Z);

    [Theory]
    [InlineData("ladder_down")]
    [InlineData("ladder_through")]
    public void TheLadderModelsFrameTheHatchAndLeaveItOpen(string model)
    {
        PartBoxes ladder = ShapeTable.Default.Find(model, "model");
        // the frame lies on the floor around the opening (its inner edges are the hatch's), give or take a sprite pixel
        const float pixel = 1f / 16f;
        Assert.True(ladder.Min.X < WorldGeometry.HatchWest && ladder.Max.X > WorldGeometry.HatchEast);
        Assert.True(-ladder.Max.Z < WorldGeometry.HatchSouth && -ladder.Min.Z >= WorldGeometry.HatchNorth - pixel, $"{ladder.Min} {ladder.Max} {WorldGeometry.HatchNorth}");
        // what stands up, the rails and the rungs, is along the north side: a look or a shot goes down through the hatch, and someone on the tile sees past them
        Assert.All(ladder.Boxes.Where(b => b.Max.Y > 0.07f), b => Assert.True(-b.Max.Z >= 0.75f, $"{b} stands in the opening"));
        var overTheHatch = new Vector3(0f, 1.3f, -(WorldGeometry.HatchSouth + WorldGeometry.HatchNorth) / 2f);
        Assert.False(new ShapePart(ladder, Matrix4x4.Identity).Hit(overTheHatch, -Vector3.UnitY, 3f, out _, out _));
    }
}
