using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>The outside of what stands in space, as one sees it from beyond the draw distance (docs/ai/specs/endless-space.md 3.8).</summary>
public class FarHullTests
{
    private const ushort Steel = 100, Gold = 101, Plating = 102;

    private readonly Dictionary<(int X, int Y, int Z), FarTile[]> _chunks = new();

    private static FarTile Wall(ushort side = Steel) => new(FarKind.Wall, Plating, Plating, side, side, side, side);

    private static FarTile Room(ushort side) => new(FarKind.Room, Plating, Plating, side);

    private void Put(int x, int y, int z, FarTile tile)
    {
        var block = BlockAt.Of(x, y, z);
        if (!_chunks.TryGetValue((block.X, block.Y, block.Z), out FarTile[] tiles))
            _chunks.Add((block.X, block.Y, block.Z), tiles = new FarTile[BlockAt.Cells]);
        tiles[BlockAt.CellOf(x, y)] = tile;
    }

    private FarMesh MeshAt(int x, int y, int z)
    {
        var block = BlockAt.Of(x, y, z);
        return FarHull.MeshOf(FarPiece.Of((block.X, block.Y, block.Z)), _chunks);
    }

    [Fact]
    public void A_wall_alone_shows_its_six_sides_outward()
    {
        Put(5, 7, 70, Wall());
        FarMesh mesh = MeshAt(5, 7, 70);
        Assert.Equal(6, mesh.Faces);
        Assert.Equal(6, mesh.Normals.Distinct().Count());
        var middle = new Vector3(TileSpace.WorldX(5), (70 - TileSpace.GroundLevel) * TileSpace.LevelHeight + 1f, TileSpace.WorldZ(7));
        for (int face = 0; face < mesh.Faces; face++)
        {
            (Vector3 a, Vector3 b, Vector3 c, Vector3 normal) = (mesh.Corners[face * 4], mesh.Corners[face * 4 + 1], mesh.Corners[face * 4 + 2], mesh.Normals[face * 4]);
            Assert.True(Vector3.Dot(Vector3.Normalize(Vector3.Cross(b - a, c - a)), normal) > 0.99f, $"face {face} is wound counter-clockwise from outside");
            Assert.InRange(Vector3.Dot(a - middle, normal), 0.99f, 1.02f);
        }
        Assert.InRange((mesh.Greatest - mesh.Least).X, 2f, 2.1f);
    }

    [Theory]
    [InlineData(5, 1, 1)]
    [InlineData(1, 5, 1)]
    [InlineData(3, 4, 2)]
    public void Neighbours_of_one_picture_are_one_face(int east, int north, int up)
    {
        for (int x = 0; x < east; x++)
            for (int y = 0; y < north; y++)
                for (int z = 0; z < up; z++)
                    Put(3 + x, 3 + y, 70 + z, Wall());
        FarMesh mesh = MeshAt(3, 3, 70);
        Assert.Equal(6, mesh.Faces);
        for (int face = 0; face < 6; face++)
        {
            Vector3 normal = Vector3.Abs(mesh.Normals[face * 4]);
            (float along, float high) = normal.Y > 0.5f ? (east, north) : (normal.X > 0.5f ? north : east, up);
            float widest = mesh.Uvs.Skip(face * 4).Take(4).Max(uv => uv.X), highest = mesh.Uvs.Skip(face * 4).Take(4).Max(uv => uv.Y);
            Assert.InRange(widest, along, along + 0.1f); // the picture repeats on every tile
            Assert.InRange(highest, high, high + 0.1f);
        }
    }

    [Fact]
    public void Another_picture_is_a_face_of_its_own()
    {
        Put(3, 3, 70, Wall());
        Put(4, 3, 70, Wall(Gold));
        Put(5, 3, 70, Wall());
        FarMesh mesh = MeshAt(3, 3, 70);
        Assert.Equal(1 + 1 + 3 + 3 + 1 + 1, mesh.Faces); // one roof, one underside, three on both long sides, the ends
        Assert.Equal(2, mesh.Pictures.Count(p => p == Gold));
    }

    [Fact]
    public void Of_a_room_one_sees_the_window_the_roof_and_the_underside()
    {
        for (int x = 3; x <= 5; x++)
            for (int y = 3; y <= 5; y++)
                Put(x, y, 70, (x, y) == (4, 3) ? Room(FarPicture.Glass) : (x, y) == (4, 4) ? Room(FarPicture.Opening) : Wall());
        FarMesh mesh = MeshAt(3, 3, 70);
        Assert.Equal(1, mesh.Pictures.Count(p => p == FarPicture.Glass));
        Assert.Equal(new Vector3(0, 0, 1), mesh.Normals[mesh.Pictures.IndexOf(FarPicture.Glass) * 4]); // to the south
        Assert.DoesNotContain(FarPicture.Opening, mesh.Pictures);
        Assert.Equal(2, mesh.Pictures.Count(p => p == Plating));
        Assert.Equal(5, mesh.Pictures.Count(p => p == Steel)); // two beside the window, and three sides
    }

    // A hall of three levels: a floor with a window, an opening over it and another under the roof, each with a window.
    [Fact]
    public void A_hall_is_a_room_on_all_its_levels()
    {
        Put(3, 3, 70, new FarTile(FarKind.Deck, Gold, Plating, FarPicture.Glass));
        Put(3, 3, 71, new FarTile(FarKind.Hole, South: FarPicture.Glass));
        Put(3, 3, 72, new FarTile(FarKind.Room, Steel, South: FarPicture.Glass));
        FarMesh mesh = MeshAt(3, 3, 70);
        Assert.DoesNotContain(Gold, mesh.Pictures);
        Assert.Equal(4, mesh.Pictures.Count(p => p == FarPicture.Glass)); // each of the sides as one
        float[] heights = [.. mesh.Corners.Skip(mesh.Pictures.IndexOf(FarPicture.Glass) * 4).Take(4).Select(c => c.Y)];
        Assert.InRange(heights.Max() - heights.Min(), 3 * TileSpace.LevelHeight, 3 * TileSpace.LevelHeight + 0.1f);
        Assert.Equal((1, 1), (mesh.Pictures.Count(p => p == Steel), mesh.Pictures.Count(p => p == Plating))); // the roof and the underside

        // with its roof gone the floor lies open, and there is nothing at the sides
        Put(3, 3, 72, new FarTile(FarKind.Hole, South: FarPicture.Glass));
        mesh = MeshAt(3, 3, 70);
        Assert.Equal([Gold, Plating], mesh.Pictures);
    }

    [Fact]
    public void The_windows_and_doors_come_alone_for_where_the_things_are_not_known()
    {
        Put(3, 3, 70, Room(FarPicture.Glass));
        Put(5, 3, 70, Room(FarPicture.Door));
        Put(7, 3, 70, new FarTile(FarKind.Room, FarPicture.Glass, FarPicture.Glass, FarPicture.Opening)); // (its roof is the map's own)
        FarMesh openings = FarHull.OpeningsOf(MeshAt(3, 3, 70));
        Assert.Equal((4, 4, 4, 12), (openings.Pictures.Count(p => p == FarPicture.Glass), openings.Pictures.Count(p => p == FarPicture.Door), openings.Pictures.Count(p => p == FarPicture.Opening),
            openings.Faces));
        Assert.All(openings.Normals, n => Assert.Equal(0f, n.Y));
        Assert.Equal((48, 48, 48), (openings.Corners.Count, openings.Normals.Count, openings.Uvs.Count));
    }

    [Fact]
    public void A_deck_shows_its_floor_and_the_walls_round_it()
    {
        Put(3, 3, 70, Wall());
        Put(4, 3, 70, new FarTile(FarKind.Deck, Gold, Plating));
        FarMesh mesh = MeshAt(3, 3, 70);
        int floor = mesh.Pictures.IndexOf(Gold);
        Assert.Equal(Vector3.UnitY, mesh.Normals[floor * 4]);
        Assert.Equal((70 - TileSpace.GroundLevel) * TileSpace.LevelHeight, mesh.Corners[floor * 4].Y);
        Assert.Contains(Enumerable.Range(0, mesh.Faces), i => mesh.Pictures[i] == Steel && mesh.Normals[i * 4] == Vector3.UnitX);
    }

    [Fact]
    public void Nothing_is_drawn_between_two_pieces_or_two_levels()
    {
        foreach ((int x, int z) in new[] { (32, 63), (33, 63), (32, 64), (33, 64) })
            Put(x, 3, z, Wall());
        foreach ((int x, int z) in new[] { (32, 63), (33, 63), (32, 64), (33, 64) })
        {
            FarMesh mesh = MeshAt(x, 3, z);
            Assert.Equal(4, mesh.Faces); // the north and the south, one end, and the top or the underside
            Assert.DoesNotContain(x == 32 ? Vector3.UnitX : -Vector3.UnitX, mesh.Normals);
            Assert.DoesNotContain(z == 63 ? Vector3.UnitY : -Vector3.UnitY, mesh.Normals);
        }
    }

    [Fact]
    public void A_lattice_and_its_panel_are_seen_from_both_sides()
    {
        Put(3, 3, 70, new FarTile(FarKind.Lattice));
        Put(4, 3, 70, new FarTile(FarKind.Lattice, FarPicture.Panel));
        FarMesh mesh = MeshAt(3, 3, 70);
        Assert.Equal(2, mesh.Pictures.Count(p => p == FarPicture.Lattice));
        Assert.Equal(2, mesh.Pictures.Count(p => p == FarPicture.Panel));
    }

    [Theory]
    [InlineData(10, 400, 1f)]  // a hut
    [InlineData(10, 580, 0f)]
    [InlineData(50, 2300, 1f)] // a ruin
    [InlineData(400, 3000, 1f)]
    [InlineData(400, 20, 1f)]
    public void What_would_look_too_small_is_left_out(float width, float distance, float share) => Assert.Equal(share, FarHull.ShareOf(width, distance));

    [Fact]
    public void What_is_nearer_across_the_end_of_space_is_drawn_there()
    {
        var round = new Vector3(8000, 8000, 8000);
        Assert.Equal(Vector3.Zero, FarHull.Nearest(new(-1900, 0, 0), new(1900, 0, 0), round));
        Assert.Equal(new Vector3(8000, 0, 0), FarHull.Nearest(new(-1900, 0, 0), new(3900, 0, 0), round));
        Assert.Equal(new Vector3(0, -8000, 0), FarHull.Nearest(new(0, 1500, 0), new(0, -3500, 0), round));
        // one who flies out at an end comes in as many tiles further back as RoundOf says
        var grid = new TileGrid(1, 4002, 2001, 2002, -1872, -1872, 2127, 2127);
        Assert.Equal(new Vector3(2 * 3998, 2 * 4000, 2 * 3998), FarHull.RoundOf(grid));
    }

    [Fact]
    public void Pieces_that_touch_are_one_structure()
    {
        List<List<FarPiece>> structures = FarHull.Structures([new(0, 0, 62), new(1, 1, 62), new(1, 1, 63), new(4, 1, 62), new(-9, 0, 40)]);
        Assert.Equal([3, 1, 1], structures.Select(s => s.Count).OrderDescending());
    }

    [Fact]
    public void The_pictures_numbers_lead_back_to_their_layers()
    {
        foreach ((int page, int layer) in new[] { (0, 0), (0, 2039), (3, 17), (30, 2047) })
            Assert.Equal((page, layer), FarPicture.PlaceOf(FarPicture.Of(page, layer)));
        Assert.Equal(FarPicture.None, FarPicture.Of(0, -1));
        Assert.True(FarPicture.Of(0, 0) > FarPicture.Panel);
    }
}
