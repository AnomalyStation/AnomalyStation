using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Protocol;
using Anomaly.Shapes;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>What the client takes the tiles of its map for when it draws them from beyond the draw distance (docs/ai/specs/endless-space.md 3.8).</summary>
public class FarTilesTests
{
    private const ushort Plating = 50, Steel = 51, Tiled = 52;
    private const int Space = 0, Wall = 1, Floor = 2, GlassFloor = 3, Hole = 4;
    private const ushort Shut = 0, Through = 1, Pane = 2, Machine = 3, Grille = 4;
    private const int X = 49, Y = 49; // the first tile of a block
    private static readonly TileState Plain = new(Space, 7, 0, 0, Through, false);

    private static TileState Turf(int type, ushort shape = Shut, ushort flags = 0) => new(type, 9, flags, 0, shape, flags != 0);

    // A grid of six levels: the tiles given stand in blocks on its levels 5 and 6, all the rest is space. Those on the levels given have a ceiling of their own.
    private static FarTiles TilesOf(Dictionary<(int X, int Y, int Z), TileState> tiles, params int[] ceilings)
    {
        var map = new MapGrid { Tick = 5, Width = 20, Height = 20, Levels = 6, Plain = Plain };
        map.TurfTypes.AddRange(["/turf/open/space/basic", "/turf/closed/wall", "/turf/open/floor/iron", "/turf/open/floor/glass", "/turf/open/openspace"]);
        map.Shapes.AddRange([new WalkTile([], through: true), new WalkTile([new WalkBox(-128, -8, 128, 8, 0, 256)]), new WalkTile([new WalkBox(-120, -120, 120, 120, 100, 130, PASSMACHINE)]),
            new WalkTile([new WalkBox(-120, -120, 120, 120, 0, 256, PASSGRILLE)])]);
        var grid = new TileGrid(2, 6, 4, 4, -40, -40, 60, 60);
        map.Grids.Add(grid);
        map.Blocks.AddRange([BlockAt.Of(X, Y, 5), BlockAt.Of(X, Y, 6)]);
        List<TileState> all = [.. Enumerable.Repeat(Turf(Wall, Shut, CellFlags.Opaque), 2 * 400)];
        foreach (BlockAt block in map.Blocks)
            all.AddRange(Enumerable.Range(0, BlockAt.Cells).Select(i => tiles.GetValueOrDefault(block.At(i), Plain)));
        ProtocolV145Tests.Fill(map, all);
        foreach (int level in ceilings)
            map.Ceilings.Add(new(X, Y, level, CeilingState.Of(CeilingState.Plating)));
        return new FarTiles(ProtocolV145Tests.ReplicaOf(map), grid, Plating);
    }

    private static FarTile TileOf(FarTiles tiles, int z, params FarFace[] faces)
    {
        var block = BlockAt.Of(X, Y, z);
        return tiles.Of((block.X, block.Y, block.Z), faces)[BlockAt.CellOf(X, Y)];
    }

    private static FarFace Face(int z, TileShape shape, ushort picture, int type = Floor, HullFace hull = HullFace.None, string ceiling = CeilingState.Plating)
        => new(new TileCell(X, Y, z, shape, TableRef.None, type) { Hull = hull, Ceiling = shape == TileShape.Ceiling ? CeilingState.Of(ceiling) : default }, picture);

    [Fact]
    public void A_glass_roof_is_seen_as_glass_and_another_by_its_plating()
    {
        FarTiles tiles = TilesOf(new() { [(X, Y, 5)] = Turf(Floor) });
        FarTile solid = TileOf(tiles, 5, Face(5, TileShape.Ceiling, Tiled), Face(5, TileShape.Ceiling, Steel, hull: HullFace.Roof), Face(5, TileShape.Floor, Tiled));
        Assert.Equal(new FarTile(FarKind.Room, Steel, Plating, FarPicture.Opening), solid);
        FarTile glass = TileOf(tiles, 5, Face(5, TileShape.Ceiling, Tiled, ceiling: "/turf/open/floor/glass"), Face(5, TileShape.Floor, Tiled));
        Assert.Equal(solid with { Top = FarPicture.Glass }, glass);
    }

    [Fact]
    public void Open_space_under_a_deck_is_no_room_and_the_deck_has_an_underside()
    {
        FarTiles tiles = TilesOf(new() { [(X, Y, 6)] = Turf(Floor) });
        Assert.Equal(default, TileOf(tiles, 5, Face(5, TileShape.Ceiling, Plating, Space)));
        Assert.Equal(new FarTile(FarKind.Deck, Tiled, Plating, FarPicture.Opening), TileOf(tiles, 6, Face(6, TileShape.Floor, Tiled)));
        Assert.Equal(new FarTile(FarKind.Deck, FarPicture.Glass, FarPicture.Glass, FarPicture.Opening), TileOf(tiles, 6, Face(6, TileShape.Floor, Tiled, GlassFloor)));
    }

    // The floor of a hall and the opening over it: what closes their sides is known, for the one who finds the roof (FarHull.MeshOf).
    [Fact]
    public void A_window_in_the_lower_part_of_a_hall_is_known()
    {
        FarTiles tiles = TilesOf(new() { [(X, Y, 5)] = Turf(Floor, Pane), [(X, Y, 6)] = Turf(Hole, Pane) }, 6);
        Assert.Equal(new FarTile(FarKind.Deck, Tiled, Plating, FarPicture.Glass), TileOf(tiles, 5, Face(5, TileShape.Floor, Tiled)));
        Assert.Equal(new FarTile(FarKind.Hole, South: FarPicture.Glass), TileOf(tiles, 6));
        Assert.Equal(new FarTile(FarKind.Room, Steel, South: FarPicture.Glass), TileOf(tiles, 6, Face(6, TileShape.Ceiling, Steel, Hole)));
        Assert.Equal(new FarTile(FarKind.Hole, South: FarPicture.Glass), tiles.Changed(new FarTile(FarKind.Hole, South: FarPicture.Door), X, Y, 6));
    }

    [Theory]
    [InlineData(Shut, CellFlags.Opaque, FarPicture.Door)]
    [InlineData(Pane, 0, FarPicture.Glass)]
    [InlineData(Shut, 0, FarPicture.Opening)]
    public void The_side_of_a_room_shows_what_closes_it(ushort shape, ushort flags, ushort seen)
    {
        FarTiles tiles = TilesOf(new() { [(X, Y, 5)] = Turf(Floor, shape, flags) });
        FarTile room = TileOf(tiles, 5, Face(5, TileShape.Ceiling, Plating), Face(5, TileShape.Floor, Tiled));
        Assert.Equal(seen, room.South);
        Assert.Equal(room, tiles.Changed(room with { South = FarPicture.Door }, X, Y, 5));
    }

    [Fact]
    public void Open_space_one_does_not_fall_through_has_a_lattice_or_a_panel()
    {
        FarTile At(TileState tile, int under = Space) => TileOf(TilesOf(new() { [(X, Y, 6)] = tile, [(X, Y, 5)] = Turf(under, under == Space ? Through : Shut) }), 6);
        Assert.Equal(FarKind.Space, At(Turf(Space, Through)).Kind);
        Assert.Equal(new FarTile(FarKind.Lattice), At(Turf(Space)));
        Assert.Equal(new FarTile(FarKind.Lattice), At(Turf(Space, Grille)));
        Assert.Equal(new FarTile(FarKind.Lattice, FarPicture.Panel), At(Turf(Space, Machine)));
        Assert.Equal(FarKind.Space, At(Turf(Space), Floor).Kind); // it is the floor under it that holds one
    }

    [Fact]
    public void A_wall_has_a_picture_for_each_side()
    {
        FarTiles tiles = TilesOf(new() { [(X, Y, 5)] = Turf(Wall, Shut, CellFlags.Opaque) });
        FarFace wall = Face(5, TileShape.Wall, Tiled, Wall) with { South = 61, East = 62, North = 63, West = 64 };
        Assert.Equal(new FarTile(FarKind.Wall, Tiled, Plating, 61, 62, 63, 64), TileOf(tiles, 5, wall));
        Assert.Equal(new FarTile(FarKind.Wall, Steel, Plating, 61, 62, 63, 64), TileOf(tiles, 5, wall, Face(5, TileShape.Wall, Steel, Wall, HullFace.Roof)));
    }
}
