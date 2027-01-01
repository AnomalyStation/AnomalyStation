using System.Numerics;
using Anomaly.Protocol;
using Anomaly.Shapes;

namespace Anomaly.Client.Shared;

// Owner: M4a P7 (client interaction). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).
// docs/ai/specs/interaction.md 4.1: one pick function for the highlight, the crosshair, the radial and the click.

/// <summary>
/// What the world pick needs from the renderers (interaction.md 4.1): the map's cells and the shapes standing in them. The Godot adapters
/// (<c>MapRenderer</c>, <c>EntityLayer</c>) make the shapes from what they draw; the tests make them up.
/// </summary>
public interface IPickWorld
{
    /// <summary>The first and the last tile of a level both ways: a ray ends where the level does.</summary>
    (int West, int South, int East, int North) Bounds(int z);

    /// <summary>The number of the map's levels.</summary>
    int Levels { get; }

    /// <summary>The height of the walls and the ceiling (D119).</summary>
    double WallHeight { get; }

    /// <summary>True for a closed turf (a wall): it stops the ray, and its face is a hit.</summary>
    bool IsWallCell(int x, int y, int z);

    /// <summary>True when the open cell has a ceiling over it (space gets none, D116).</summary>
    bool HasCeiling(int x, int y, int z);

    /// <summary>The shapes of things that move (mobs, thrown and carried items): all of them, or those near <paramref name="ray"/>.</summary>
    void CollectMoving(in PickRay ray, List<PickShape> into);

    /// <summary>The shapes of the static things in cell (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>): batched props and pieces.</summary>
    void CollectStatic(int x, int y, int z, List<PickShape> into);

    /// <summary>D325: how far a level's floor is over the floor of the level it stands on.</summary>
    double LevelHeight => WallHeight;

    /// <summary>D325: true when the open cell's floor is open space over a level linked under it: a ray goes on down into that level.</summary>
    bool OpenBelow(int x, int y, int z) => false;

    /// <summary>True when the view does not draw the open cell's floor (a roof under the far camera): a ray passes through it as through open space.</summary>
    bool FloorHidden(int x, int y, int z) => false;

    /// <summary>D325: true when a level stands on <paramref name="z"/>: the turf over the cell is its ceiling.</summary>
    bool LevelAbove(int x, int y, int z) => false;

    /// <summary>True for a tile that a floor can be built on: space, or the open space between two decks.</summary>
    bool IsEmpty(int x, int y, int z) => false;
}

/// <summary>
/// The world pick (interaction.md 4.1): the nearest of a billboard, a static prop, a piece, a floor, a wall or a ceiling cell along the ray
/// from the eye, stopped by the first wall (whose face is itself a hit). The server decides reach (D40); this only chooses what is under the
/// crosshair, and tg's <c>icon-x</c>/<c>icon-y</c> of the point.
/// </summary>
public sealed partial class WorldPicker : IWorldPicker
{
    /// <summary>How far the crosshair looks, in metres: as far as the server shows a client the world (<c>InterestOptions.FarTiles</c>).</summary>
    public const double Range = 128.0;

    /// <summary>tg's view radius, 7 tiles: how far off a click lands that meets nothing (open space, <see cref="PickOrCell"/>).</summary>
    public const double ViewRange = 14.0;

    // Past the nearest thing met, the walk goes on by this much: the rules that give a click to another thing of the same tile look at those too.
    private const double PastTheNearest = 2 * PickGrid.Tile;

    private readonly IPickWorld _world;
    private readonly List<PickShape> _shapes = new();
    private readonly List<PickShape> _inWall = new();
    private readonly List<PickShape>[] _moving = new List<PickShape>[256]; // what moves, by its level (levels 256 apart share a list): a ray through open space passes many levels

    public WorldPicker(IPickWorld world) => _world = world ?? throw new ArgumentNullException(nameof(world));

    /// <summary>The shape the last <see cref="Pick"/> hit (null for a cell or no hit): the highlight draws around it.</summary>
    public PickShape LastShape { get; private set; }
    public bool PickEmptyCeilings { get; set; }

    /// <summary>
    /// With <see cref="PickEmptyCeilings"/>, an empty ceiling under open space is picked only when no thing up there is behind it: a held item
    /// turned the ceiling on (D295), and a lamp hanging in a tall room's upper half is still its target. Alt and the map editor leave it off.
    /// </summary>
    public bool EmptyCeilingsYield { get; set; }

    // DEVIATION(DV1108): the station AI aims at drawn surfaces in camera coverage. A missed
    // ray must not fabricate a turf at eye level over the open shaft it just passed through.
    public Func<int, int, int, TargetKind, bool> AiCameraTarget { get; set; }
    public bool CeilingsHidden { get; set; }

    /// <summary>
    /// Version 119: the clickable vis_contents child of an entity (its id) with an opaque pixel at a point of the entity's picture (tg's icon
    /// pixel, 1 at the icon square's lower left), topmost first; 0 for none. A model's box gives its face's pixel (the top face as seen from
    /// above, east x and north y), which stands for the sprite's. Null: no children are tried.
    /// </summary>
    public Func<long, int, int, long> VisChildAt { get; set; }

    private bool CeilingAt(int x, int y, int z)
        => AiCameraTarget == null ? PickEmptyCeilings || _world.HasCeiling(x, y, z)
            : !CeilingsHidden && _world.HasCeiling(x, y, z);

    private PickHit Covered(PickHit hit)
    {
        if (AiCameraTarget == null || !hit.IsHit || AiCameraTarget(hit.X, hit.Y, hit.Z, hit.Kind))
            return hit;
        LastShape = null;
        return PickHit.None;
    }

    /// <summary>
    /// DV356: while the T-ray shows what is inside the walls, the flat things in the wall cell the ray hits (the pipes, valves and meters tg draws over
    /// the wall) are picked through the wall's face or top, up to where the ray leaves the cell; the wall itself is the hit when the ray misses them.
    /// </summary>
    public bool SeeIntoWalls { get; set; }

    /// <summary>
    /// The tile of the seat the own mob is buckled to (0, 0, 0: none). The eye sits inside the seat's model, so its boxes (a wing chair's wing, an
    /// armrest) stood across the view of what is beside it: a model on this tile gives the click to the next thing of another tile or on a wall the ray meets
    /// past it (the piano beside the chair), and keeps it otherwise (looking down at the seat, whose click unbuckles).
    /// </summary>
    public (int X, int Y, int Z) SeatTile { get; set; }

    /// <inheritdoc />
    public PickHit Pick(in PickRay ray, long exclude, bool entitiesOnly = false)
    {
        PickRay own = OnOwnLevel(ray);
        PickHit hit = Pick(own, exclude, 0, entitiesOnly, 0);
        if (SeatTile == default || LastShape is not { Parts: not null } seat || (seat.TileX, seat.TileY, seat.TileZ) != SeatTile)
            return Covered(hit);
        // only a thing of another tile: what lies under the seat on its own tile never takes the click from it (a click on the seat unbuckles)
        PickHit past = Pick(own, exclude, seat.EntityId, true, 0);
        if (past.IsHit && ((past.X, past.Y, past.Z) != SeatTile || LastShape is { OnWall: true }))
            return Covered(past);
        LastShape = seat;
        return Covered(hit);
    }

    // DEVIATION(DV976): the server marks a residue's appearance for this viewer using their live held item and the pile's coverage.
    // A transparent pixel already missed the residue in the first pick. A wet pixel passes a plain tool click down on the same tile.
    public PickHit SpillTarget(in PickHit surface, in PickRay ray, long exclude, ReplicaWorld replica,
        ClickButton button, ClickModifiers modifiers, bool throwing)
    {
        if (modifiers != ClickModifiers.None || button == ClickButton.Middle || throwing || surface.Kind != TargetKind.Entity
            || replica == null || !replica.TryGet(surface.Id, out ReplicaEntity entity)
            || entity.TypePath is not ("/obj/effect/decal/cleanable/mixed_spill" or "/obj/effect/decal/cleanable/powder_pile")
            || !replica.TryGetAppearance(entity.State.Appearance, out AppearanceEntry look)
            || (look.AppearanceFlags & (ushort)Anomaly.Core.DmShim.Dm.PASS_MOUSE) == 0)
            return surface;
        PickHit under = Pick(OnOwnLevel(ray with { MaxMetres = surface.Distance + PickGrid.Tile }), exclude, surface.Id, false, 0);
        if (under.Kind is TargetKind.Entity or TargetKind.Turf && (under.X, under.Y, under.Z) == (surface.X, surface.Y, surface.Z))
            return Covered(under);
        LastShape = null;
        return Covered(new PickHit(PickSurface.Floor, TargetKind.Turf, 0, surface.X, surface.Y, surface.Z, surface.Distance,
            surface.HitEast, surface.HitNorth, 0, PickGrid.PixelIn(surface.HitEast, surface.X), PickGrid.PixelIn(surface.HitNorth, surface.Y)));
    }

    // D325: a ray whose eye is over its level's ceiling (the third-person camera, the free one) starts in the linked level the eye is in, so the walls and floors
    // there are seen: from the level of the own mob it passed under them and hit the top of the lowest wall of a stack (the owner, 2026-11-10)
    private PickRay OnOwnLevel(PickRay ray)
    {
        double level = _world.LevelHeight;
        int x = PickGrid.CellOf(ray.OriginEast), y = PickGrid.CellOf(ray.OriginNorth);
        for (int guard = 0; guard < _world.Levels; guard++)
        {
            if (ray.OriginUp >= level && ray.Z < _world.Levels && _world.LevelAbove(x, y, ray.Z))
                ray = ray with { Z = ray.Z + 1, OriginUp = ray.OriginUp - level };
            else if (ray.OriginUp < 0 && ray.Z > 1 && _world.LevelAbove(x, y, ray.Z - 1))
                ray = ray with { Z = ray.Z - 1, OriginUp = ray.OriginUp + level };
            else
                break;
        }
        return ray;
    }

    // nothingAbove: a level below this one already looked for things on this level and those over it, and there are none (EmptyCeilingsYield)
    private PickHit Pick(in PickRay ray, long exclude, long skip, bool entitiesOnly, int depth, bool nothingAbove = false)
    {
        if (depth == 0)
            CollectMoving(ray);
        PickHit hit = PickGeometry(ray, exclude, skip, entitiesOnly, depth, nothingAbove);
        if (hit.Surface != PickSurface.Floor && LastShape is not { BelowPowder: true })
            return hit;
        // DEVIATION(DV983): the whole tile is covered at the threshold, including holes in the flour icon.
        foreach (PickShape shape in _shapes)
        {
            if (!shape.CoversFloor || (shape.TileX, shape.TileY, shape.TileZ) != (hit.X, hit.Y, hit.Z) || Skipped(shape, exclude, skip)) continue;
            LastShape = shape;
            return hit with { Surface = shape.Surface, Kind = TargetKind.Entity, Id = shape.EntityId,
                IconX = PickGrid.PixelIn(hit.HitEast, hit.X), IconY = PickGrid.PixelIn(hit.HitNorth, hit.Y), Picture = null };
        }
        return hit;
    }

    private void CollectMoving(in PickRay ray)
    {
        _shapes.Clear();
        _world.CollectMoving(ray, _shapes);
        foreach (List<PickShape> level in _moving)
            level?.Clear();
        foreach (PickShape shape in _shapes)
            (_moving[shape.TileZ & 255] ??= new List<PickShape>()).Add(shape);
    }

    private PickHit PickGeometry(in PickRay ray, long exclude, long skip, bool entitiesOnly, int depth, bool nothingAbove)
    {
        double wall = _world.WallHeight;
        double max = ray.MaxMetres;
        LastShape = null;
        if (max <= 0)
            return PickHit.None;

        // The floor and the ceiling end the ray (the eye is between them).
        double tLimit = max;
        PickSurface limitSurface = PickSurface.None;
        if (ray.DirUp < -1e-9)
        {
            double tf = -ray.OriginUp / ray.DirUp;
            if (tf > 0 && tf <= tLimit)
            {
                tLimit = tf;
                limitSurface = PickSurface.Floor;
            }
        }
        else if (ray.DirUp > 1e-9)
        {
            double tc = (wall - ray.OriginUp) / ray.DirUp;
            if (tc > 0 && tc <= tLimit)
            {
                tLimit = tc;
                limitSurface = PickSurface.Ceiling;
            }
        }

        _shapes.Clear();
        if (_moving[ray.Z & 255] is { } moving)
            _shapes.AddRange(moving);
        int met = 0;
        double nearest = max; // the nearest thing so far: nothing far behind it is looked at

        // Walk the cells along the ground track (Amanatides and Woo) until the first wall or the limit; a cell's static shapes join the candidates.
        double gx = ray.OriginEast / PickGrid.Tile + 1.0, gy = ray.OriginNorth / PickGrid.Tile + 1.0;
        double dx = ray.DirEast / PickGrid.Tile, dy = ray.DirNorth / PickGrid.Tile;
        int cx = (int)Math.Floor(gx), cy = (int)Math.Floor(gy);
        int stepX = dx > 0 ? 1 : -1, stepY = dy > 0 ? 1 : -1;
        double tNextX = Math.Abs(dx) < 1e-12 ? double.MaxValue : (dx > 0 ? cx + 1 - gx : gx - cx) / Math.Abs(dx);
        double tNextY = Math.Abs(dy) < 1e-12 ? double.MaxValue : (dy > 0 ? cy + 1 - gy : gy - cy) / Math.Abs(dy);
        double tDeltaX = Math.Abs(dx) < 1e-12 ? double.MaxValue : 1.0 / Math.Abs(dx);
        double tDeltaY = Math.Abs(dy) < 1e-12 ? double.MaxValue : 1.0 / Math.Abs(dy);
        double tEnter = 0;
        // A ray that starts outside the map (the map editor's camera beside a small map) is walked from where it enters the map's rectangle: walked from its own
        // cell it left the walk at once, and passed through every wall and thing to the floor behind them.
        bool reaches = true;
        (int west, int south, int east, int north) = _world.Bounds(ray.Z);
        if (cx < west - 1 || cy < south - 1 || cx > east + 1 || cy > north + 1)
        {
            double t0 = 0, t1 = tLimit;
            reaches = ClipToSpan(gx, dx, west - 1, east + 2, ref t0, ref t1) && ClipToSpan(gy, dy, south - 1, north + 2, ref t0, ref t1);
            if (reaches)
            {
                tEnter = t0;
                double at = t0 + 1e-6;
                cx = Math.Clamp((int)Math.Floor(gx + dx * at), west - 1, east + 1);
                cy = Math.Clamp((int)Math.Floor(gy + dy * at), south - 1, north + 1);
                if (Math.Abs(dx) >= 1e-12)
                    tNextX = ((dx > 0 ? cx + 1 : cx) - gx) / dx;
                if (Math.Abs(dy) >= 1e-12)
                    tNextY = ((dy > 0 ? cy + 1 : cy) - gy) / dy;
            }
        }
        bool wallHit = false;
        double tWall = 0, tInWall = 0;
        bool wallThroughX = false;
        bool wallTop = false;
        int wallX = 0, wallY = 0;
        int z = ray.Z;
        for (int guard = 0; reaches && guard < east - west + north - south + 10; guard++)
        {
            bool inMap = cx >= west && cy >= south && cx <= east && cy <= north;
            if (inMap)
            {
                if (_world.IsWallCell(cx, cy, z))
                {
                    // At the eye's height a wall is hit where the ray enters its cell (its face). The third-person camera hangs above
                    // the walls: a ray that enters a wall cell above the wall hits its top if it comes down to it within the cell, or
                    // passes over it.
                    double uIn = ray.OriginUp + ray.DirUp * tEnter;
                    // (a ray come up from the level below passes under the walls of this one until it rises through its open space)
                    if (tEnter > 0 && uIn <= wall && uIn >= -1e-6)
                    {
                        wallHit = true;
                        tWall = tEnter;
                        wallX = cx;
                        wallY = cy;
                        CollectInWall(cx, cy, z, Math.Min(tNextX, tNextY), ref tInWall);
                        break;
                    }
                    if (uIn > wall && ray.DirUp < -1e-9)
                    {
                        double tTop = (wall - ray.OriginUp) / ray.DirUp;
                        if (tTop <= Math.Min(Math.Min(tNextX, tNextY), tLimit))
                        {
                            wallHit = true;
                            wallTop = true;
                            tWall = tTop;
                            wallX = cx;
                            wallY = cy;
                            CollectInWall(cx, cy, z, Math.Min(tNextX, tNextY), ref tInWall);
                            break;
                        }
                    }
                }
                _world.CollectStatic(cx, cy, z, _shapes);
            }
            for (; met < _shapes.Count; met++)
                if (!Skipped(_shapes[met], exclude, skip) && _shapes[met].TileZ == z && _shapes[met].TryHit(ray, nearest, out double t, out _, out _, out _, out _, out _))
                    nearest = Math.Min(nearest, t);
            double next = Math.Min(tNextX, tNextY);
            if (next > tLimit || next > nearest + PastTheNearest || next == double.MaxValue)
                break;
            tEnter = next;
            if (tNextX < tNextY)
            {
                tNextX += tDeltaX;
                cx += stepX;
                wallThroughX = true;
            }
            else
            {
                tNextY += tDeltaY;
                cy += stepY;
                wallThroughX = false;
            }
            if (cx < west - 1 || cy < south - 1 || cx > east + 1 || cy > north + 1)
                break;
        }
        double tStop = wallHit ? Math.Min(Math.Max(tWall, tInWall), tLimit) : tLimit;

        // The nearest shape before the stop.
        PickShape best = null;
        double bestT = tStop, bestE = 0, bestN = 0, bestU = 0;
        byte bestIx = 0, bestIy = 0;
        int bestPx = 0, bestPy = 0;
        foreach (PickShape shape in _shapes)
        {
            if (Skipped(shape, exclude, skip) || shape.TileZ != z)
                continue;
            if (shape.TryHit(ray, bestT, out double t, out double e, out double n, out double u, out byte ix, out byte iy, out int px, out int py) && t <= bestT)
            {
                best = shape;
                bestT = t;
                bestE = e;
                bestN = n;
                bestU = u;
                bestIx = ix;
                bestIy = iy;
                (bestPx, bestPy) = (px, py);
            }
        }
        // A shape drawn over its tile's things (PickShape.OnTop: an item on a rack's shelf) takes the click from a nearer hit on its tile (the rack's picture),
        // as BYOND gives it to the top layer, unless a thing of another tile stands between. A piece (a windoor shut before the rack, a window) keeps it.
        // A model's box (PickShape.Yields) gives it to any other thing of its tile the ray meets, but a piece: that door or window is behind it, or it would be the nearest hit.
        // A yielding table gives it to a model's box too (what stands on its top: an item drawn from its model, a microwave); two model boxes keep the nearest.
        // Nothing yields to a thing on the floor's layers (a pipe, a blood pool under a machine): BYOND draws it under the object.
        if (best != null && !best.OnTop && (best.Surface != PickSurface.Piece || best.Yields))
        {
            PickShape top = null;
            double topT = tStop, topE = 0, topN = 0, topU = 0;
            byte topIx = 0, topIy = 0;
            int topPx = 0, topPy = 0;
            foreach (PickShape shape in _shapes)
            {
                if (!(shape.OnTop || best.Yields && !shape.OnFloor && (!shape.Yields || best.Surface == PickSurface.Piece) && shape.Surface != PickSurface.Piece && shape.EntityId != best.EntityId) || Skipped(shape, exclude, skip) || !SameTile(shape, best))
                    continue;
                if (shape.TryHit(ray, topT, out double t, out double e, out double n, out double u, out byte ix, out byte iy, out int px, out int py) && t <= topT)
                    (top, topT, topE, topN, topU, topIx, topIy, topPx, topPy) = (shape, t, e, n, u, ix, iy, px, py);
            }
            if (top != null && !OtherTileBefore(ray, best, topT, exclude, skip, z))
                (best, bestT, bestE, bestN, bestU, bestIx, bestIy, bestPx, bestPy) = (top, topT, topE, topN, topU, topIx, topIy, topPx, topPy);
        }
        if (best != null)
        {
            LastShape = best;
            long child = VisChildAt?.Invoke(best.EntityId, bestPx, bestPy) ?? 0;
            return new PickHit(best.Surface, TargetKind.Entity, best.EntityId, best.TileX, best.TileY, best.TileZ, bestT, bestE, bestN, bestU, bestIx, bestIy, (bestPx, bestPy), child);
        }
        // D325: a ray that reaches the floor over open space goes on into the level below, one that reaches a cell with no ceiling under a level into the level
        // above (through its open space) or hits that level's turf, whose underside is the ceiling (the owner: hovering, examining and pointing see the other levels)
        if (!(wallHit && tWall <= tLimit) && limitSurface != PickSurface.None && depth < _world.Levels)
        {
            double e = ray.OriginEast + ray.DirEast * tLimit, n = ray.OriginNorth + ray.DirNorth * tLimit;
            int fx = PickGrid.CellOf(e), fy = PickGrid.CellOf(n);
            if (fx >= west && fy >= south && fx <= east && fy <= north && !_world.IsWallCell(fx, fy, z))
            {
                // a roof seen from above: the ceiling of the cell under it
                if (limitSurface == PickSurface.Floor && z > 1 && !CeilingsHidden && _world.OpenBelow(fx, fy, z) && !_world.IsWallCell(fx, fy, z - 1) && _world.HasCeiling(fx, fy, z - 1))
                    return entitiesOnly ? PickHit.None
                        : new PickHit(PickSurface.Ceiling, TargetKind.Ceiling, 0, fx, fy, z - 1, tLimit, e, n, wall, PickGrid.PixelIn(e, fx), PickGrid.PixelIn(n, fy));
                if (limitSurface == PickSurface.Floor && z > 1 && (_world.OpenBelow(fx, fy, z) || _world.FloorHidden(fx, fy, z)))
                    return Pick(ray with { Z = z - 1, OriginUp = ray.OriginUp + _world.LevelHeight }, exclude, skip, entitiesOnly, depth + 1);
                // (a ceiling tool wants the empty ceiling itself, not what is above it: on a lower level the pick went on up to the next level's turf)
                // (once for all the levels over this one: in open space the ray goes up through a hundred)
                if (limitSurface == PickSurface.Ceiling && z < _world.Levels && EmptyCeilingsYield && !entitiesOnly && !nothingAbove && AiCameraTarget == null
                    && !_world.HasCeiling(fx, fy, z) && _world.LevelAbove(fx, fy, z) && _world.OpenBelow(fx, fy, z + 1))
                {
                    PickHit above = Pick(ray with { Z = z + 1, OriginUp = ray.OriginUp - _world.LevelHeight }, exclude, skip, true, depth + 1);
                    if (above.IsHit)
                        return above;
                    nothingAbove = true;
                }
                if (limitSurface == PickSurface.Ceiling && z < _world.Levels && !CeilingAt(fx, fy, z) && _world.LevelAbove(fx, fy, z))
                {
                    if (_world.OpenBelow(fx, fy, z + 1) || _world.FloorHidden(fx, fy, z + 1))
                        return Pick(ray with { Z = z + 1, OriginUp = ray.OriginUp - _world.LevelHeight }, exclude, skip, entitiesOnly, depth + 1, nothingAbove);
                    if (!entitiesOnly)
                        return new PickHit(_world.IsWallCell(fx, fy, z + 1) ? PickSurface.Wall : PickSurface.Floor, TargetKind.Turf, 0, fx, fy, z + 1, tLimit, e, n, 0,
                            PickGrid.PixelIn(e, fx), PickGrid.PixelIn(n, fy));
                }
            }
        }
        if (entitiesOnly)
            return PickHit.None;

        // Else the cell the ray ended in: a wall face, the floor or the ceiling.
        if (wallHit && tWall <= tLimit)
        {
            double e = ray.OriginEast + ray.DirEast * tWall, n = ray.OriginNorth + ray.DirNorth * tWall, u = ray.OriginUp + ray.DirUp * tWall;
            byte ix = wallTop ? PickGrid.PixelIn(e, wallX) : wallThroughX ? PickGrid.PixelIn(n, wallY) : PickGrid.PixelIn(e, wallX);
            byte iy = wallTop ? PickGrid.PixelIn(n, wallY) : (byte)Math.Clamp((int)Math.Ceiling(u / wall * 32.0), 1, 32);
            return new PickHit(PickSurface.Wall, TargetKind.Turf, 0, wallX, wallY, z, tWall, e, n, u, ix, iy);
        }
        if (limitSurface != PickSurface.None)
        {
            double e = ray.OriginEast + ray.DirEast * tLimit, n = ray.OriginNorth + ray.DirNorth * tLimit;
            int fx = PickGrid.CellOf(e), fy = PickGrid.CellOf(n);
            if (fx < west || fy < south || fx > east || fy > north || _world.IsWallCell(fx, fy, z))
                return PickHit.None;
            if (limitSurface == PickSurface.Ceiling && !CeilingAt(fx, fy, z))
                return PickHit.None;
            return new PickHit(limitSurface, limitSurface == PickSurface.Ceiling ? TargetKind.Ceiling : TargetKind.Turf, 0, fx, fy, z, tLimit, e, n, limitSurface == PickSurface.Floor ? 0 : wall, PickGrid.PixelIn(e, fx), PickGrid.PixelIn(n, fy));
        }
        return PickHit.None;
    }

    // The part of a ray's way (t0 to t1) on which one of its grid coordinates is inside from..to; false when there is none.
    private static bool ClipToSpan(double origin, double step, double from, double to, ref double t0, ref double t1)
    {
        if (Math.Abs(step) < 1e-12)
            return origin >= from && origin < to;
        double a = (from - origin) / step, b = (to - origin) / step;
        (t0, t1) = (Math.Max(t0, Math.Min(a, b)), Math.Min(t1, Math.Max(a, b)));
        return t0 <= t1;
    }

    // DV356: the wall cell's flat things join the candidates, and the ray may reach them until it leaves the cell (tExit).
    private void CollectInWall(int x, int y, int z, double tExit, ref double tInWall)
    {
        if (!SeeIntoWalls)
            return;
        _inWall.Clear();
        _world.CollectStatic(x, y, z, _inWall);
        foreach (PickShape shape in _inWall)
        {
            if (shape.Kind != PickShapeKind.Flat)
                continue;
            _shapes.Add(shape);
            tInWall = tExit;
        }
    }

    private static bool Skipped(PickShape shape, long exclude, long skip) => shape.EntityId == exclude || skip != 0 && shape.EntityId == skip;

    private static bool SameTile(PickShape a, PickShape b) => a.TileX == b.TileX && a.TileY == b.TileY && a.TileZ == b.TileZ;

    // True when a shape of another tile than tile's is hit before t.
    private bool OtherTileBefore(in PickRay ray, PickShape tile, double t, long exclude, long skip, int z)
    {
        foreach (PickShape shape in _shapes)
        {
            if (Skipped(shape, exclude, skip) || shape.TileZ != z || SameTile(shape, tile))
                continue;
            if (shape.TryHit(ray, t, out double hit, out _, out _, out _, out _, out _) && hit < t)
                return true;
        }
        return false;
    }

    /// <summary>Distance along an orbit camera's ray to the plane through the character's eye.</summary>
    public static double CameraLead(in PickRay ray, double eyeEast, double eyeNorth, double eyeUp)
        => Math.Max(0, (eyeEast - ray.OriginEast) * ray.DirEast + (eyeNorth - ray.OriginNorth) * ray.DirNorth + (eyeUp - ray.OriginUp) * ray.DirUp);

    /// <summary>
    /// The pick of a click, a throw and a point: <see cref="Pick"/>, and where the ray meets nothing the floor cell it goes down to, or the cell <see cref="ViewRange"/>
    /// along it past <paramref name="lead"/> (how far before the eye the ray starts, <see cref="CameraLead"/>): a space turf over the starfield. BYOND's screen
    /// always has a turf under the mouse, and tg's ranged items need one: an extinguisher sprays toward it and pushes its weightless user the other way.
    /// </summary>
    public PickHit PickOrCell(in PickRay ray, long exclude, double lead = 0)
    {
        PickHit hit = Pick(ray, exclude);
        if (hit.IsHit || AiCameraTarget != null)
            return hit;
        double t = lead + ViewRange;
        if (ray.DirUp < -1e-9)
        {
            double tf = -ray.OriginUp / ray.DirUp;
            if (tf > 0 && tf < t)
                t = tf;
        }
        double e = ray.OriginEast + ray.DirEast * t, n = ray.OriginNorth + ray.DirNorth * t;
        (int west, int south, int east, int north) = _world.Bounds(ray.Z);
        int x = Math.Clamp(PickGrid.CellOf(e), west, east), y = Math.Clamp(PickGrid.CellOf(n), south, north);
        // a wall cell the ray passed over (it rose out of the level before it) is still the click's turf: a gun fires along the aim whatever the target
        return new PickHit(_world.IsWallCell(x, y, ray.Z) ? PickSurface.Wall : PickSurface.Floor, TargetKind.Turf, 0, x, y, ray.Z, t, e, n, 0, PickGrid.PixelIn(e, x), PickGrid.PixelIn(n, y));
    }

    /// <summary>
    /// <see cref="PickOrCell"/> for what is fired or thrown at the third person's crosshair: what the ray meets nearer than <paramref name="lead"/> stands between the camera
    /// and the shooter, who would fire backwards at it, so it is passed over.
    /// </summary>
    public PickHit PickAhead(in PickRay ray, long exclude, double lead)
    {
        PickHit hit = PickOrCell(ray, exclude, lead);
        if (!hit.IsHit || hit.Distance >= lead)
            return hit;
        hit = PickOrCell(ray with
        {
            OriginEast = ray.OriginEast + ray.DirEast * lead,
            OriginNorth = ray.OriginNorth + ray.DirNorth * lead,
            OriginUp = ray.OriginUp + ray.DirUp * lead,
            MaxMetres = ray.MaxMetres - lead,
        }, exclude);
        return hit.IsHit ? hit with { Distance = hit.Distance + lead } : hit;
    }

    /// <summary>
    /// The reach mirror of the crosshair (DV2004): whether the nearest point of what was hit (<paramref name="shape"/>; null for a floor, a wall or a ceiling) is
    /// within a hand's reach (<c>OwnState.HandReach</c>) of the eye (metres east, north and up from the floor of level <paramref name="z"/>), on whatever level it is. It never stops a click;
    /// the server decides, and looks for what is in the way too.
    /// </summary>
    public static bool InReach(float hand, double east, double north, double up, int z, in PickHit hit, PickShape shape = null)
        => Nearest(east, north, up, z, hit, shape, out _) <= hand;

    /// <summary>
    /// How far off that nearest point is, metres (infinity when nothing was hit), and where: metres east, up from the floor of level <paramref name="z"/>, and south.
    /// </summary>
    public static double Nearest(double east, double north, double up, int z, in PickHit hit, PickShape shape, out Vector3 at)
    {
        at = default;
        if (!hit.IsHit || hit.Kind == TargetKind.Screen)
            return double.PositiveInfinity;
        float level = (z - hit.Z) * TileSpace.LevelHeight; // (the hit and its shape are over the floor of theirs)
        up += level;
        var eye = new Vector3((float)east, (float)up, (float)-north);
        double metres = double.PositiveInfinity;
        if (shape?.Parts is { } parts)
        {
            foreach (ShapePart part in parts)
                if (part.Nearest(eye) is var point && Vector3.Distance(eye, point) is var away && away < metres)
                    (metres, at) = (away, point);
        }
        else
        {
            (double e, double n, double u) = shape switch
            {
                null => (Math.Clamp(east, (hit.X - 1) * PickGrid.Tile, hit.X * PickGrid.Tile), Math.Clamp(north, (hit.Y - 1) * PickGrid.Tile, hit.Y * PickGrid.Tile),
                    Math.Clamp(up, hit.Surface == PickSurface.Ceiling ? TileSpace.LevelHeight : 0, hit.Surface == PickSurface.Floor ? 0 : TileSpace.LevelHeight)),
                { Kind: PickShapeKind.Box } => (Math.Clamp(east, shape.MinEast, shape.MaxEast), Math.Clamp(north, shape.MinNorth, shape.MaxNorth), Math.Clamp(up, shape.MinUp, shape.MaxUp)),
                // a picture: what is seen of it up to the crosshair's height
                _ => (Math.Clamp(east, shape.East - 0.25, shape.East + 0.25), Math.Clamp(north, shape.North - 0.25, shape.North + 0.25), Math.Clamp(up, Math.Min(shape.Up, hit.HitUp), Math.Max(shape.Up, hit.HitUp))),
            };
            at = new Vector3((float)e, (float)u, (float)-n);
            metres = Math.Sqrt((e - east) * (e - east) + (n - north) * (n - north) + (u - up) * (u - up));
        }
        at.Y -= level;
        return metres;
    }
}
