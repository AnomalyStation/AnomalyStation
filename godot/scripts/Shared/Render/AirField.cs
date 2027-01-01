using System;
using System.Collections.Generic;
using System.Numerics;

namespace Anomaly.Client.Shared.Render;

/// <summary>What the air's way asks of the map: tiles from 1 on, levels from 1 on.</summary>
public interface IAirMap
{
    /// <summary>Whether something fixed stands on the tile and air cannot pass.</summary>
    bool IsSolid(int x, int y, int z);

    /// <summary>Whether the tile has a floor.</summary>
    bool IsFloored(int x, int y, int z);

    /// <summary>Whether the tile has a ceiling.</summary>
    bool IsCovered(int x, int y, int z);

    /// <summary>Whether the tile is open space.</summary>
    bool IsSpace(int x, int y, int z);
}

/// <summary>
/// The wind of the tiles around the player as one smooth field, and the lines that air follows in it. The wind is known in the middles of the tiles; between them it is blended.
/// A line has some inertia, so it takes its turns in arcs; it is drawn to where the wind beside it is stronger, so lines from many tiles run together on their way to a hole, fill all
/// of the opening and fan out again in space; it keeps off walls and goes from level to level where there is no floor.
/// <para>Places are (x east, y north, h up) in tiles, but h in levels: 1 is the floor of level 1, 2.5 the middle of level 2.</para>
/// </summary>
public sealed class AirField(IAirMap map)
{
    /// <summary>Tiles from one point of a line to the next.</summary>
    public const float Step = 0.12f;

    private const int MostPoints = 180;
    private const float Turn = 0.22f; // how much of the wind's own way a line takes on in a step
    private const float Widest = 0.36f; // tiles from the middle of an opening to its outermost lines

    private readonly Dictionary<(int X, int Y, int Z), Flow> _flows = new();

    /// <summary>A tile's wind: where to (length 1; z up) and how strong.</summary>
    public readonly record struct Flow(Vector3 Way, float Kpa);

    /// <summary>One point of a line, how strong the wind is there (kPa) and when the air is there, in seconds from the line's start.</summary>
    public readonly record struct Point(Vector3 At, float Kpa, float Time);

    /// <summary>The tiles that have a wind.</summary>
    public IReadOnlyDictionary<(int X, int Y, int Z), Flow> Flows => _flows;

    /// <summary>A level's height in tiles.</summary>
    public float LevelTiles { get; set; } = 1f;

    public void Clear() => _flows.Clear();

    /// <summary>Sets a tile's wind; none under 0 kPa.</summary>
    public void Set(int x, int y, int z, Vector3 way, float kpa)
    {
        if (kpa > 0f) _flows[(x, y, z)] = new Flow(way, kpa);
        else _flows.Remove((x, y, z));
    }

    /// <summary>How fast air goes, tiles per second: with the root of the pressure difference, as its push does.</summary>
    public static float SpeedOf(float kpa) => 0.3f + 0.42f * MathF.Sqrt(kpa);

    /// <summary>
    /// The wind at a place: its way (length 1, or zero), its strength, and how far beside the place the middle of the stronger wind is. A tile without a wind counts as calm: it says
    /// nothing about the way, but the wind is weaker toward it.
    /// </summary>
    public (Vector3 Way, float Kpa, Vector3 Beside) At(Vector3 at)
    {
        int x0 = (int)MathF.Floor(at.X), y0 = (int)MathF.Floor(at.Y), level = (int)MathF.Floor(at.Z);
        float tx = at.X - x0, ty = at.Y - y0, over = at.Z - level - 0.5f;
        int cx = (int)MathF.Round(at.X), cy = (int)MathF.Round(at.Y), next = over > 0f ? level + 1 : level - 1;
        bool open = over > 0f ? !map.IsCovered(cx, cy, level) : !map.IsFloored(cx, cy, level);
        Vector3 way = default, middle = default;
        float roots = 0f, kpa = 0f, weights = 0f;
        for (int k = 0; k < (open ? 2 : 1); k++)
            for (int j = 0; j <= 1; j++)
                for (int i = 0; i <= 1; i++)
                {
                    int z = k == 0 ? level : next;
                    if (!_flows.TryGetValue((x0 + i, y0 + j, z), out Flow flow)) continue;
                    float w = (i == 0 ? 1f - tx : tx) * (j == 0 ? 1f - ty : ty) * (k == 0 ? 1f - MathF.Abs(over) : MathF.Abs(over));
                    float root = MathF.Sqrt(flow.Kpa) * w;
                    way += flow.Way * root;
                    middle += new Vector3(x0 + i - at.X, y0 + j - at.Y, (z + 0.5f - at.Z) * LevelTiles) * root;
                    roots += root;
                    kpa += flow.Kpa * w;
                    weights += w;
                }
        return roots > 1e-5f ? (Unit(way), kpa / weights, middle / roots) : default;
    }

    /// <summary>
    /// The line of the air that starts at <paramref name="at"/>, added to <paramref name="line"/> (emptied first). Past the last tile with a wind it runs on for <paramref name="coast"/>
    /// tiles, and sinks where the floor is gone. <paramref name="drift"/> sways it a little; lines that start near each other at the same drift sway together.
    /// </summary>
    public void Trace(Vector3 at, float drift, float coast, List<Point> line)
    {
        line.Clear();
        Follow(at, drift, coast, line);
        for (int pass = 0; pass < 3; pass++) // rounds off what bends are left between two tiles and at corners
        {
            Vector3 before = line.Count > 0 ? line[0].At : default;
            for (int i = 1; i < line.Count - 1; i++)
            {
                Vector3 here = line[i].At;
                line[i] = line[i] with { At = (before + 2f * here + line[i + 1].At) / 4f };
                before = here;
            }
        }
    }

    private void Follow(Vector3 at, float drift, float coast, List<Point> line)
    {
        (Vector3 way, float kpa, Vector3 beside) = At(at);
        Vector3 dir = way;
        float time = 0f, last = kpa;
        bool outside = false; // past a tile of space with a wind, or up through a hole: the way out led through a wall or a roof
        (int startX, int startY, int level) = CellOf(at);
        // Its place in a stream: as far from the middle of a tile as in its first one, on the side it comes from. Lines from everywhere are spread over an opening that way.
        Vector3 place = Vector3.Min(Vector3.Abs(at - new Vector3(startX, startY, level + 0.5f)), new Vector3(Widest)), side = default;
        while (dir != default && line.Count < MostPoints)
        {
            line.Add(new Point(at, last, time));
            (int x, int y, int z) = CellOf(at);
            bool space = map.IsSpace(x, y, z);
            Vector3 middle = new(x, y, z + 0.5f), off = at - middle;
            side = new Vector3(SideOf(off.X, place.X, side.X), SideOf(off.Y, place.Y, side.Y), SideOf(off.Z, place.Z, side.Z));
            (way, kpa, beside) = At(space ? at : middle + Within(off, place));
            if (kpa <= 0f)
            {
                coast -= Step;
                if (coast <= 0f) return;
                way = dir;
                last *= 0.94f;
            }
            else
                last += (kpa - last) * 0.4f;
            bool wind = _flows.ContainsKey((x, y, z)), down = space && !wind && !outside && z <= level && IsHoleInFloor(x, y, z);
            outside |= space && (wind || z > level);
            level = z;
            if (down)
                way = way * 0.3f - Vector3.UnitZ;
            else if (kpa > 0f)
            {
                Vector3 toward = beside * (space ? -0.9f : 0.35f + Math.Min(kpa / 60f, 1.2f));
                if (!space) toward += (side * place - off) * Narrow(x, y, z) * 1.5f;
                way += toward - way * Vector3.Dot(toward, way) // only across the way
                    + Sway(at, drift) * (space ? 0.3f : 0.22f);
            }
            dir = Unit(Vector3.Lerp(dir, Unit(Along(at, Unit(way), 0.45f)), down ? 2f * Turn : Turn));
            Vector3 step = Along(at, dir, 0.2f) * Step;
            if (step.LengthSquared() < Step * Step * 0.01f) return; // held up in a corner
            at += new Vector3(step.X, step.Y, step.Z / LevelTiles);
            dir = Unit(step);
            time += step.Length() / SpeedOf(last);
        }
    }

    // Where in a tile a line feels the wind: up to its place on either side of the middle as in the middle, and from there on to the edge as everywhere. The wind of the tiles beside
    // it, which blows inward before an opening, brings it as near as its place and no nearer.
    private static Vector3 Within(Vector3 off, Vector3 place)
    {
        return new Vector3(One(off.X, place.X), One(off.Y, place.Y), One(off.Z, place.Z));

        static float One(float off, float place) => MathF.CopySign(0.5f * MathF.Max(MathF.Abs(off) - place, 0f) / (0.5f - place), off);
    }

    // The side of the middle a line is on, as long as it has not been farther out than its place on the other one.
    private static float SideOf(float off, float place, float side) => side == 0f || MathF.Abs(off) > place ? MathF.Sign(off) : side;

    // How much weaker the wind is on both sides of a tile, along each axis: 0 in the open, 1 between two walls.
    private Vector3 Narrow(int x, int y, int z)
    {
        float here = Kpa(x, y, z);
        if (here <= 0f) return default;
        return new Vector3(
            One(Kpa(x - 1, y, z), Kpa(x + 1, y, z)),
            One(Kpa(x, y - 1, z), Kpa(x, y + 1, z)),
            One(map.IsFloored(x, y, z) ? 0f : Kpa(x, y, z - 1), map.IsCovered(x, y, z) ? 0f : Kpa(x, y, z + 1)) * LevelTiles);

        float One(float before, float after) => MathF.Max(1f - MathF.Max(before, after) / here, 0f);
    }

    private float Kpa(int x, int y, int z) => _flows.TryGetValue((x, y, z), out Flow flow) ? flow.Kpa : 0f;

    private static (int X, int Y, int Z) CellOf(Vector3 at) => ((int)MathF.Round(at.X), (int)MathF.Round(at.Y), (int)MathF.Floor(at.Z));

    // A tile that lets air through even though something stands on it (a grille, a broken window) has a wind.
    private bool Blocked(int x, int y, int z) => !_flows.ContainsKey((x, y, z)) && map.IsSolid(x, y, z);

    // A space tile with a floor beside it on two sides or more: the air goes down through it.
    private bool IsHoleInFloor(int x, int y, int z) =>
        (Floor(x + 1, y, z) ? 1 : 0) + (Floor(x - 1, y, z) ? 1 : 0) + (Floor(x, y + 1, z) ? 1 : 0) + (Floor(x, y - 1, z) ? 1 : 0) >= 2;

    private bool Floor(int x, int y, int z) => map.IsFloored(x, y, z) && !map.IsSolid(x, y, z);

    // The way past walls, floors and ceilings: the nearer one is, from keepOff tiles on, the less of the way into it is left.
    private Vector3 Along(Vector3 at, Vector3 dir, float keepOff)
    {
        (int x, int y, int z) = CellOf(at);
        int sx = Math.Sign(dir.X), sy = Math.Sign(dir.Y);
        float roomX = 0.5f - (at.X - x) * sx, roomY = 0.5f - (at.Y - y) * sy, up = at.Z - z;
        bool wallX = sx != 0 && Blocked(x + sx, y, z), wallY = sy != 0 && Blocked(x, y + sy, z);
        if (wallX) dir.X *= Left(roomX);
        if (wallY) dir.Y *= Left(roomY);
        if (!wallX && !wallY && sx != 0 && sy != 0 && Blocked(x + sx, y + sy, z)) // an outer corner: round it on the side that is nearer
        {
            if (roomX > roomY) dir.X *= Left(MathF.Max(roomX, roomY));
            else dir.Y *= Left(MathF.Max(roomX, roomY));
        }
        if (dir.Z < 0f && map.IsFloored(x, y, z)) dir.Z *= Left(up * LevelTiles);
        if (dir.Z > 0f && map.IsCovered(x, y, z)) dir.Z *= Left((1f - up) * LevelTiles);
        return dir;

        float Left(float room) => Math.Clamp((room - 0.04f) / keepOff, 0f, 1f);
    }

    // A slow swirl of the air, the same for lines that are close.
    private static Vector3 Sway(Vector3 at, float drift) => new(
        MathF.Sin(at.Y * 2.1f + drift) + 0.6f * MathF.Sin(at.Z * 5.3f - at.Y * 3.7f + drift * 1.7f),
        MathF.Sin(at.X * 2.3f - drift * 1.3f) + 0.6f * MathF.Sin(at.Z * 4.7f + at.X * 3.9f + drift),
        0.7f * MathF.Sin(at.X * 1.9f + at.Y * 1.6f + drift * 0.8f));

    private static Vector3 Unit(Vector3 v) => v.LengthSquared() > 1e-9f ? Vector3.Normalize(v) : default;
}
