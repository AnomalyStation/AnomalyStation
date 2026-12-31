using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// The tile that is built on next (docs/ai/specs/endless-space.md 3.4). A look into emptiness meets nothing one could click, so whoever holds a thing to build with aims at a tile that
// the client picks and outlines (BuildGhost).

public sealed partial class WorldPicker
{
    // How much farther off than its nearest point a look may meet a tile (metres): its diagonal.
    private const double Diagonal = 2.9;

    /// <summary>
    /// The empty tile (<see cref="IPickWorld.IsEmpty"/>) that a look from the own eye builds on, as far as a hand reaches (metres): the first whose floor the look goes through, from
    /// above or from below; else, at a wall, the one beside the face looked at; else the farthest one along the look that the hand still gets to. None when that one is built on, or when
    /// the look meets a thing, a floor or a ceiling that the hand gets to: those take the click themselves.
    /// </summary>
    public PickHit EmptyTile(PickRay eye, long exclude, double hand)
    {
        PickShape last = LastShape;
        PickHit met = Pick(eye with { MaxMetres = hand + Diagonal }, exclude);
        if (!InReach((float)hand, eye.OriginEast, eye.OriginNorth, eye.OriginUp, eye.Z, met, LastShape))
            met = PickHit.None;
        LastShape = last;
        eye = OnOwnLevel(eye);
        if (Math.Abs(eye.DirUp) > 1e-9)
        {
            bool down = eye.DirUp < 0;
            double t = (down ? eye.OriginUp : _world.LevelHeight - eye.OriginUp) / Math.Abs(eye.DirUp);
            if (t <= (met.IsHit ? Math.Min(met.Distance + 1e-3, hand) : hand))
            {
                PickHit crossed = TileAt(eye, t, down ? eye.Z : eye.Z + 1);
                return _world.IsEmpty(crossed.X, crossed.Y, crossed.Z) && (down || _world.IsEmpty(crossed.X, crossed.Y, eye.Z)) ? crossed : PickHit.None;
            }
        }
        if (met.Surface == PickSurface.Wall)
        {
            (int x, int y, int z) = PickGrid.InFront(met, eye.DirEast, eye.DirNorth, eye.DirUp, _world.LevelHeight);
            PickHit beside = met with { Surface = PickSurface.Floor, X = x, Y = y, Z = z, HitUp = 0, IconX = 16, IconY = 16 };
            return CanReach(beside) && _world.IsEmpty(x, y, z) ? beside : PickHit.None;
        }
        if (met.IsHit)
            return PickHit.None;
        for (double t = hand; t >= 0; t -= 0.1)
        {
            if (TileAt(eye, t, eye.Z) is var ahead && CanReach(ahead))
                return _world.IsEmpty(ahead.X, ahead.Y, ahead.Z) ? ahead : PickHit.None;
        }
        return PickHit.None;

        bool CanReach(in PickHit tile) => InReach((float)hand, eye.OriginEast, eye.OriginNorth, eye.OriginUp, eye.Z, tile);
    }

    // The tile of a level that a ray is over (or under) after so many metres.
    private static PickHit TileAt(in PickRay ray, double t, int z)
    {
        double e = ray.OriginEast + ray.DirEast * t, n = ray.OriginNorth + ray.DirNorth * t;
        int x = PickGrid.CellOf(e), y = PickGrid.CellOf(n);
        return new PickHit(PickSurface.Floor, TargetKind.Turf, 0, x, y, z, t, e, n, 0, PickGrid.PixelIn(e, x), PickGrid.PixelIn(n, y));
    }
}
