using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Interaction;

/// <summary>
/// Which empty tile a look builds on (docs/ai/specs/endless-space.md 3.4), for somebody with rods, floor tiles or a building tool in hand: a platform of 3 by 3 tiles with a wall on its
/// east side hangs in open space on level 5 of 9, and one stands on it or floats beside it.
/// </summary>
public sealed class EmptyTilePickTests
{
    private const int Deck = 5;
    private const double Hand = 2.0, Eye = 1.2;

    private static bool IsBuilt(int x, int y, int z) => z == Deck && x is >= 4 and <= 6 && y is >= 4 and <= 6;

    // The eye over the middle of a tile (or that far from it, metres), its look: a direction on the ground (degrees clockwise from north) and how far up.
    private static PickHit Look(int x, int y, int z, double yaw, double pitch, double east = 0, double north = 0, double eye = Eye, Action<PickFixture> more = null)
    {
        var world = new PickFixture { Levels = 9, IsEmptyAt = (cx, cy, cz) => !IsBuilt(cx, cy, cz) };
        for (int cz = 1; cz <= 9; cz++)
            for (int cx = 1; cx <= 10; cx++)
                for (int cy = 1; cy <= 10; cy++)
                {
                    world.NoCeiling.Add((cx, cy, cz));
                    if (!IsBuilt(cx, cy, cz))
                        world.Open.Add((cx, cy, cz));
                }
        for (int cy = 4; cy <= 6; cy++)
            world.Walls.Add((6, cy, Deck));
        more?.Invoke(world);
        (double a, double p) = (yaw * Math.PI / 180, pitch * Math.PI / 180);
        var ray = new PickRay(PickFixture.CentreOf(x) + east, PickFixture.CentreOf(y) + north, eye, z, Math.Sin(a) * Math.Cos(p), Math.Cos(a) * Math.Cos(p), Math.Sin(p), WorldPicker.Range);
        // (as with any tool in hand)
        return new WorldPicker(world) { PickEmptyCeilings = true, EmptyCeilingsYield = true }.EmptyTile(ray, exclude: 0, Hand);
    }

    private static (int, int, int) At(PickHit hit) => hit.IsHit ? (hit.X, hit.Y, hit.Z) : default;

    [Fact]
    public void From_the_edge_of_a_floor_it_is_the_empty_tile_beside_it()
    {
        // on the tile at the west edge: down past the edge, and straight ahead
        Assert.Equal((3, 5, Deck), At(Look(4, 5, Deck, yaw: 270, pitch: -45, east: -0.5)));
        Assert.Equal((3, 5, Deck), At(Look(4, 5, Deck, yaw: 270, pitch: 0, east: -0.5)));
        // from the middle of the floor the hand does not get there, and the floor itself is no empty tile
        Assert.False(Look(5, 5, Deck, yaw: 270, pitch: 0).IsHit);
        Assert.False(Look(5, 5, Deck, yaw: 270, pitch: -60).IsHit);
    }

    [Fact]
    public void At_a_wall_it_is_the_one_beside_the_face_looked_at()
    {
        Assert.Equal((7, 5, Deck), At(Look(7, 5, Deck, yaw: 270, pitch: 0)));
        Assert.Equal((7, 5, Deck), At(Look(7, 5, Deck, yaw: 270, pitch: 20)));
        // from the inside the tile before the wall is a floor
        Assert.False(Look(5, 5, Deck, yaw: 90, pitch: 0).IsHit);
        // from over it, the tile on top of the wall
        Assert.Equal((6, 5, Deck + 1), At(Look(6, 5, Deck + 1, yaw: 90, pitch: -80)));
    }

    [Fact]
    public void In_the_open_it_is_the_one_before_the_eye_overhead_or_under_the_feet()
    {
        Assert.Equal((2, 8, 3), At(Look(2, 8, 3, yaw: 0, pitch: -89)));
        Assert.Equal((2, 8, 4), At(Look(2, 8, 3, yaw: 0, pitch: 89)));
        Assert.Equal((2, 9, 3), At(Look(2, 8, 3, yaw: 0, pitch: 0)));
        Assert.Equal((3, 8, 3), At(Look(2, 8, 3, yaw: 90, pitch: -5)));
        // the eye over the next level's floor (a body that floats high in its level): that level's tiles
        Assert.Equal((2, 9, 4), At(Look(2, 8, 3, yaw: 0, pitch: 0, eye: 2.4)));
    }

    [Fact]
    public void Whatever_else_is_looked_at_takes_the_click_itself()
    {
        // somebody who floats before the eye, the floor over one's head, and the open top of a built tile, which gets a ceiling
        PickShape other = PickShape.StandingPicture(7, PickSurface.Billboard, 2, 9, 3, PickFixture.CentreOf(2), PickFixture.CentreOf(9), 0,
            SpriteRect.Of(32, 32, 0, 0), Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0);
        Assert.False(Look(2, 8, 3, yaw: 0, pitch: 0, north: 0.5, more: w => w.Moving.Add(other)).IsHit);
        Assert.False(Look(5, 5, Deck - 1, yaw: 0, pitch: 80).IsHit);
        Assert.False(Look(5, 5, Deck, yaw: 0, pitch: 80).IsHit);
        // a floor within reach, though the look meets it farther off than the hand is long; and a look over that floor does not mean the tile under one's feet
        Assert.False(Look(3, 5, Deck, yaw: 90, pitch: -31).IsHit);
        Assert.False(Look(3, 5, Deck, yaw: 90, pitch: 0).IsHit);
        Assert.Equal((3, 5, Deck), At(Look(3, 5, Deck, yaw: 90, pitch: -60)));
    }
}
