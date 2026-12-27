using System.IO;
using System.Numerics;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>
/// DV397 (the owner, 2026-11-11): a ladder's hatch is a 1.2 x 0.6 m opening at the ladder's side of the tile, not the whole tile: the tile kit's hatch floor and
/// ceiling cover the tile but the opening, each strip with its share of the floor's picture, and the ladder models' frame lines the same opening; the frame is
/// picked apart from the rails, so the rails' box does not hold the eye of someone standing on the tile.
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
    [InlineData("ladder01")]
    [InlineData("ladder11")]
    public void TheLadderModelsFrameTheHatchAndPickItApartFromTheRails(string state)
    {
        string root = Path.GetDirectoryName(ModelCatalog.Locate()!)!;
        ModelCatalog catalog = ModelCatalog.Parse(File.ReadAllText(Path.Combine(root, ModelCatalog.FileName)));
        ModelEntry entry = catalog.Find("icons/obj/structures.dmi", state)!;
        Assert.NotNull(entry);
        ModelPart part = entry.Parts.Values.Single();
        ModelMeshData data = ModelMesh.Build(GlbFile.Read(File.ReadAllBytes(Path.Combine(root, part.File))), entry, part, 2, Wall, .75f);
        Assert.NotNull(data.PickBoxes);
        Assert.Equal(2, data.PickBoxes.Count);
        (Vector3 rails, Vector3 railsMax) = data.PickBoxes[0];
        (Vector3 frame, Vector3 frameMax) = data.PickBoxes[1];
        // the frame lies on the floor around the opening (its inner edges are the hatch's)
        Assert.True(frameMax.Y < 0.05f && frame.X < WorldGeometry.HatchWest && frameMax.X > WorldGeometry.HatchEast);
        Assert.True(-frameMax.Z < WorldGeometry.HatchSouth && -frame.Z >= WorldGeometry.HatchNorth);
        // the rails stand along the north side, well north of the opening's south edge: an eye over the tile's middle or at the climbing spot is outside
        Assert.True(-railsMax.Z > 0.75f && railsMax.Y > 0.5f, $"rails from {rails} to {railsMax}");
    }

    private static PlanIndex Shaft(byte lower, byte upper)
    {
        var index = new PlanIndex();
        foreach ((string path, int z, byte dir) in new[] { ("/obj/structure/ladder", 1, lower), ("/obj/structure/ladder/crafted", 2, upper), (PlanIndex.LadderHoleType, 2, (byte)2) })
            if (dir != 255)
                index.Add(new PlanEntity(1, path, 5, 5, z, dir, TableRef.None, 0, 0, LightState.None, null));
        return index;
    }

    /// <summary>Each level's ladder has its own opening: the hole over it in its ceiling, its own hole in its floor.</summary>
    [Fact]
    public void AnOpeningIsCutWhereTheLevelsOwnLadderStands()
    {
        PlanIndex index = Shaft(4, 8);
        Assert.Equal(4, index.HatchOf(5, 5, 1, ceiling: true));
        Assert.Equal(8, index.HatchOf(5, 5, 2, ceiling: false));
        Assert.Equal(0, index.HatchOf(5, 5, 1, ceiling: false)); // the shaft's foot: no hole in its floor
        Assert.Equal(0, index.HatchOf(5, 5, 2, ceiling: true));
        Assert.Equal(0, index.HatchOf(6, 5, 2, ceiling: false));
        Assert.Equal(8, Shaft(255, 8).HatchOf(5, 5, 1, ceiling: true)); // no ladder under the hole
        Assert.Equal(2, Shaft(0, 0).HatchOf(5, 5, 2, ceiling: false));
        Assert.Equal(2, Shaft(255, 255).HatchOf(5, 5, 2, ceiling: false));
    }

    /// <summary>A ladder built on the tile of a map's ladder: the first one's side counts for as long as it stands, whatever comes, goes or turns beside it.</summary>
    [Fact]
    public void OfTwoLaddersOnATileTheFirstDecidesTheOpening()
    {
        var cell = (5, 5, 2);
        var index = new PlanIndex();
        index.Add(new PlanEntity(9, "/obj/structure/ladder/crafted", 5, 5, 2, 2, TableRef.None, 0, 0, LightState.None, null));
        index.Add(new PlanEntity(4, "/obj/structure/ladder", 5, 5, 2, 4, TableRef.None, 0, 0, LightState.None, null));
        index.Add(new PlanEntity(12, PlanIndex.LadderHoleType, 5, 5, 2, 2, TableRef.None, 0, 0, LightState.None, null));
        byte Side() => index.HatchOf(5, 5, 2, ceiling: false);
        Assert.Equal(4, Side());
        Assert.True(index.SetLadder(cell, 9, 1));
        Assert.Equal(4, Side());
        Assert.True(index.SetLadder(cell, 4, 8));
        Assert.Equal(8, Side());
        Assert.False(index.SetLadder(cell, 4, 8)); // nothing changed: nothing is cut again
        Assert.True(index.RemoveLadder(cell, 9));
        Assert.Equal(8, Side());
        Assert.True(index.SetLadder(cell, 9, 1));
        Assert.True(index.RemoveLadder(cell, 4));
        Assert.Equal(1, Side());
        Assert.True(index.RemoveLadder(cell, 9));
        Assert.False(index.RemoveLadder(cell, 9));
        Assert.Equal(2, Side());
    }

    /// <summary>The opening's turn, the model's and the rails' are one, and the server lets a shot through the same opening.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(8)]
    public void TheOpeningTheModelAndTheRailsTurnTogether(byte dir)
    {
        ModelCatalog catalog = ModelCatalog.Parse(File.ReadAllText(ModelCatalog.Locate()!));
        float turn = -MathF.PI / 2f * TileKitParts.HatchTurns(dir);
        foreach (string state in new[] { "ladder01", "ladder10", "ladder11" })
        {
            ModelPlacement placed = Assert.Single(ModelRules.Choose(catalog.Find("icons/obj/structures.dmi", state)!, state, dir, 0));
            Assert.Equal(MathF.Cos(turn), MathF.Cos(placed.Yaw), 4);
            Assert.Equal(MathF.Sin(turn), MathF.Sin(placed.Yaw), 4);
        }
        (int tx, int ty) = LadderBody.Toward(dir);
        Matrix4x4 turned = Matrix4x4.CreateRotationY(turn);
        foreach (float x in new[] { -0.9f, -0.5f, 0.1f, 0.5f, 0.9f })
        {
            foreach (float behind in new[] { -0.5f, 0.1f, 0.5f, 0.9f })
            {
                Vector3 at = Vector3.Transform(new Vector3(x, 0f, -behind), turned); // north is -z
                (double along, double back) = LadderBody.Unturned(dir, at.X, -at.Z);
                Assert.Equal((x, behind), ((float)along, (float)back), new Near());
                Assert.Equal(behind, -(at.X * tx - at.Z * ty), 4);
            }
        }
    }

    private sealed class Near : IEqualityComparer<(float, float)>
    {
        public bool Equals((float, float) a, (float, float) b) => MathF.Abs(a.Item1 - b.Item1) < 1e-4f && MathF.Abs(a.Item2 - b.Item2) < 1e-4f;

        public int GetHashCode((float, float) at) => 0;
    }
}
