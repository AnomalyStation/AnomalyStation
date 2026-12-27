using System.IO;
using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Server.Tests.Client.Interaction;
using Anomaly.Shapes;

namespace Anomaly.Server.Tests.Client.Play;

public sealed class GatewayModelTests
{
    [Fact]
    public void SpritePaddingIsRemovedBeforeYawWithoutLosingExtraPixels()
    {
        Assert.Equal(ChunkPlanner.MaxGroundOffset, ModelMesh.GatewayShift(-32), 5);
        Assert.Equal(.125f, ModelMesh.GatewayShift(-30) - ChunkPlanner.MaxGroundOffset, 5);
        Assert.Equal(-.125f, ModelMesh.GatewayShift(-34) - ChunkPlanner.MaxGroundOffset, 5);
    }

    [Fact]
    public void ClearanceIncludesBothSidesOfTurnedRimAndCapsAtThreeTiles()
    {
        float Height(float yaw, Func<int, int, int, bool> open) => 5 * ModelMesh.GatewayScale(9, 9, 1, 0, yaw, 2, open);
        Assert.Equal(1.95f, Height(0, (_, _, _) => false), 4);
        Assert.Equal(3.95f, Height(0, (_, _, z) => z == 1), 4);
        Assert.Equal(5.95f, Height(0, (_, _, _) => true), 4);
        foreach (int edge in new[] { 4, 6 })
        {
            Assert.Equal(1.95f, Height(0, (x, _, _) => x != edge), 4);
            Assert.Equal(1.95f, Height(MathF.PI / 2, (_, y, _) => y != edge), 4);
        }
        Assert.Equal(2.25f, 5 * ModelMesh.GatewayScale(9, 9, 1, .2f, 0, 2.5f, (_, _, _) => false), 4);
    }

    [Theory]
    [InlineData(1, 0, -1)]
    [InlineData(2, 0, 1)]
    [InlineData(4, 1, 0)]
    [InlineData(8, -1, 0)]
    public void UprightRingHasFeetClearOpeningAndAlignedActiveFace(int dir, int x, int z)
    {
        string root = Path.GetDirectoryName(ModelCatalog.Locate()!)!;
        var catalog = ModelCatalog.Parse(File.ReadAllText(Path.Combine(root, ModelCatalog.FileName)));
        var gate = catalog.Find("icons/obj/machines/gateway.dmi", "portal_frame")!;
        var file = GlbFile.Read(File.ReadAllBytes(Path.Combine(root, gate.Parts["model"].File)));
        var parts = ModelRules.Choose(gate, "portal_frame", (byte)dir, 0);
        var front = new Vector3(x, 0, z);
        var right = Vector3.Cross(Vector3.UnitY, front);
        var turn = Matrix4x4.CreateRotationY(parts[0].Yaw);
        Assert.True(Vector3.Distance(front, Vector3.TransformNormal(Vector3.UnitZ, turn)) < .0001f);
        Assert.Equal(4, parts.Length);
        Assert.All(parts, p => Assert.Equal(parts[0].Yaw, p.Yaw));
        ModelMeshData Mesh(string name) => ModelMesh.Build(file, gate, gate.Parts[name], 2, 2, .75f);
        float scale = ModelMesh.GatewayScale(9, 9, 1, 0, parts[0].Yaw, 2, (_, _, level) => level == 1);
        Vector3 WorldPoint(Vector3 p) => Vector3.Transform((p + gate.Offset) * scale, turn);
        var ring = Mesh("model");
        var feet = Mesh("Ring_Support");
        var lights = Mesh("Ready_Lights_Frame_0");
        var transit = Mesh("Transit_Surface_Frame_0");
        var rim = ring.Positions.Select(WorldPoint).ToArray();
        float width = rim.Max(p => Vector3.Dot(right, p)) - rim.Min(p => Vector3.Dot(right, p));
        float height = rim.Max(p => p.Y) - rim.Min(p => p.Y);
        Assert.InRange(width, 3.79f, 3.82f);
        Assert.InRange(width / height, .98f, 1.02f);
        Assert.All(rim, p => Assert.InRange(Vector3.Dot(front, p), -.095f, .095f));
        var place = Matrix4x4.CreateTranslation(gate.Offset) * Matrix4x4.CreateScale(scale) * turn;
        ShapePart Part(string name) => new(ShapeTable.Default.Find("gateway", name), place);
        Assert.Null(ShapeTable.Default.Find("gateway", "Ring_Support")); // (the ring's shape has its feet)
        Assert.Equal(0f, Part("model").Bounds().Min.Y, 5);
        foreach (var mesh in new[] { ring, feet, lights, transit })
            Assert.All(mesh.Positions.Select(WorldPoint), p => Assert.InRange(p.Y, -.00001f, 3.951f));
        Assert.Equal(3.95f, rim.Max(p => p.Y), 4);

        Assert.True(gate.OverlayFrames);
        foreach (var (name, state) in new[] { ("Ready_Lights_Frame_0", "portal_light"), ("Transit_Surface_Frame_0", "portal_effect") })
        {
            Assert.False(gate.Parts[name].DrawnWith(Array.Empty<string>()));
            Assert.True(gate.Parts[name].DrawnWith(new[] { state }));
        }
        Assert.All(lights.Positions.Concat(transit.Positions).Select(WorldPoint),
            p => Assert.InRange(Vector3.Dot(front, p), .098f, .104f));
        foreach (var face in new[] { lights, transit })
        {
            Assert.Equal(5f / 18f, face.Uvs.Max(v => v.Y) - face.Uvs.Min(v => v.Y), 4);
            Assert.Equal(5f / 18f, face.Uvs.Max(v => v.X) - face.Uvs.Min(v => v.X), 4);
        }

        // Along the facing axis the rim is solid and the opening is not, but for the portal while it is lit.
        bool Hits(string name, float across, float y) => Part(name).Hit(4 * front + across * right + y * Vector3.UnitY, -front, 10f, out _, out _);
        float centre = 2.75f * scale;
        Assert.True(Hits("model", -2.25f * scale, centre));
        foreach (string name in new[] { "model", "Ready_Lights_Frame_0" })
            Assert.False(Hits(name, 0, centre));
        Assert.True(Hits("Transit_Surface_Frame_0", 0, centre));
        Assert.False(Hits("Transit_Surface_Frame_0", 1.8f, 3.8f));

        var world = new PickFixture { Levels = 2 };
        for (int i = 1; i <= 10; i++)
            for (int j = 1; j <= 10; j++)
            {
                world.NoCeiling.Add((i, j, 1));
                world.Open.Add((i, j, 2));
            }
        for (int level = 1; level <= 2; level++)
        {
            ShapePart rimOnDeck = Part("model") with { Place = place * Matrix4x4.CreateTranslation(9, (1 - level) * 2, -9) };
            PickShape shape = PickShape.PartsOf(42, PickSurface.StaticProp, 5, 5, level, [rimOnDeck], 2);
            for (int i = 1; i <= 10; i++)
                for (int j = 1; j <= 10; j++)
                    world.Static[(i, j, level)] = [shape];
        }
        var picker = new WorldPicker(world);
        PickHit Aim(float across, int deck, float eye, float rise)
        {
            Vector3 start = 4 * front + across * right;
            Vector3 ray = Vector3.Normalize(-4 * front + rise * Vector3.UnitY);
            return picker.Pick(new PickRay(9 + start.X, 9 - start.Z, eye, deck, ray.X, -ray.Z, ray.Y, 10), 0);
        }
        Assert.Equal(42L, Aim(-2.25f * scale, 2, centre - 2, 0).Id);
        Assert.NotEqual(42L, Aim(0, 2, centre - 2, 0).Id);
        PickHit crown = Aim(0, 1, 1, 2.8f);
        Assert.Equal(42L, crown.Id);
        Assert.Equal(2, crown.Z);
    }
}
