using System.Globalization;
using System.IO;
using System.Linq;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Server.Tests.Integration;
using Anomaly.Server.Tests.M3Maps.R4;
using Anomaly.Shapes;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;

namespace Anomaly.Server.Tests.Shapes;

/// <summary>
/// The passage check (docs/ai/specs/real-3d.md, section 5.1): a body walks over a whole map twice, by the old rule (a tile lets one through or not) and by the walk
/// shapes, and every place that opens or closes is listed in <c>build/passages/</c>. A person: with the doors shut no room may open, with the doors open nothing may
/// close (a corner of a tile or two that furniture closed off is no room: one squeezes past a locker into it). A crate: where a chair or a bed would close its only way.
/// </summary>
public class PassageTests(ITestOutputHelper output)
{
    private const int Person = 45, Crate = 96; // radius in subunits: 0.35 m, and a crate that still passes a one-tile door

    private const float Room = 12f; // m2: three tiles

    [MetaServerTheory]
    [InlineData("metastation")]
    [InlineData("metastation_tall")]
    public void The_shapes_neither_open_nor_close_a_way(string map)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7, TimeoutSteps = 20000 }, MapJoinTests.MapConfig(map, MetaServer.Folder(), noInterest: true), strict: false);
        w.Run(20);
        var report = new List<string>();
        int opened = 0, closed = 0;
        using (w.World.Enter())
        {
            for (int z = 1; z <= MapView.Levels(w.World); z++)
            {
                if (!MapView.CellsOf(w.World).HasField(z))
                    continue; // the open space under and over the station
                var level = new Level(w.World, z);
                if (level.Empty)
                    continue;
                List<string> corners = new();
                List<string> opens = Changes(level.Field(Person, byShapes: false, doorsOpen: false), level.Field(Person, byShapes: true, doorsOpen: false), level, corners);
                List<string> closes = Changes(level.Field(Person, byShapes: true, doorsOpen: true), level.Field(Person, byShapes: false, doorsOpen: true), level);
                List<string> crates = Changes(level.Field(Crate, byShapes: true, doorsOpen: true, chairs: true), level.Field(Crate, byShapes: true, doorsOpen: true), level);
                (opened, closed) = (opened + opens.Count, closed + closes.Count);
                report.Add($"Level {z}: {opens.Count} places open to a person, {closes.Count} close; chairs and beds close {crates.Count} ways of a crate");
                report.AddRange(opens.Select(p => "  opens: " + p).Concat(closes.Select(p => "  closes: " + p)).Concat(corners.Select(p => "  corner: " + p)).Concat(crates.Select(p => "  crate: " + p)));
            }
        }
        string folder = Path.Combine(MetaServer.Folder(), "..", "build", "passages");
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, map + ".txt"), report);
        foreach (string line in report.Where(l => l.StartsWith("Level")))
            output.WriteLine(line);
        Assert.True(opened + closed == 0, string.Join(Environment.NewLine, report.Where(l => !l.StartsWith("  crate") && !l.StartsWith("  corner")).Take(60)));
    }

    // The places where `more` is free, `less` is shut, and which join two regions of `less` (each a quarter of a square metre or more). Those that join no two rooms go
    // to `corners`, when that is given.
    private static List<string> Changes(Field less, Field more, Level level, List<string> corners = null)
    {
        var places = new List<string>();
        int[] regions = less.Regions(out int[] sizes);
        Span<int> around = stackalloc int[4];
        foreach (List<int> gap in more.Clusters(less))
        {
            var sides = new HashSet<int>();
            foreach (int point in gap)
                foreach (int beside in around[..less.Beside(point, around)])
                    if (regions[beside] is > 0 and var region && sizes[region] >= 64)
                        sides.Add(region);
            if (sides.Count < 2)
                continue;
            (int x, int y) = less.TileOf(gap[gap.Count / 2]);
            (corners != null && sides.Count(s => sizes[s] / 256f >= Room) < 2 ? corners : places).Add(string.Create(CultureInfo.InvariantCulture, $"({x}, {y}, {level.Z}) joins {sides.Count} regions of {string.Join(", ", sides.Select(s => $"{sizes[s] / 256f:0.#} m2").Take(6))}: {level.Things(x, y)}"));
        }
        return places;
    }

    /// <summary>One level's obstacles by both rules.</summary>
    private sealed class Level(World on, int z)
    {
        private readonly ShapeIndex _index = ShapeIndex.Of(on);
        private readonly int _width = MapView.Width(on), _height = MapView.Height(on);

        public int Z => z;

        /// <summary>Whether hardly anything stands on it (a level of space).</summary>
        public bool Empty
        {
            get
            {
                int solid = 0;
                for (int x = 1; x <= _width && solid < 100; x++)
                    for (int y = 1; y <= _height; y++)
                        solid += _index.At(x, y, z).Count(s => s.Stops == Stops.Everybody);
                return solid < 100;
            }
        }

        public Field Field(int radius, bool byShapes, bool doorsOpen, bool chairs = false)
        {
            var field = new Field(_width, _height);
            var seen = new HashSet<ShapeIndex.Solid>();
            for (int x = 1; x <= _width; x++)
                for (int y = 1; y <= _height; y++)
                {
                    turf cell = MapView.TurfAt(on, x, y, z);
                    if (Dm.truthy(cell.density))
                    {
                        field.Close(WalkShapes.Block(x, y), radius);
                        continue;
                    }
                    if (!byShapes)
                        ByTiles(field, cell, x, y, radius, doorsOpen);
                    else
                        foreach (ShapeIndex.Solid solid in _index.At(x, y, z))
                            if (seen.Add(solid) && (solid.Stops == Stops.Everybody || chairs && solid.Stops == Stops.Things))
                                foreach (ShapeBox box in doorsOpen && solid.Thing is obj_machinery_door door ? Opened(door) : solid.Walk)
                                    field.Close(box, radius);
                }
            return field;
        }

        private static void ByTiles(Field field, turf cell, int x, int y, int radius, bool doorsOpen)
        {
            foreach (obj thing in Dm.each<obj>(cell))
            {
                bool stops = Dm.truthy(thing.density) || thing is obj_structure_plasticflaps; // (a person who stands does not get through flaps, dense or not)
                if (thing is obj_vehicle_sealed_mecha || LocomotionSeam.RidesFree(thing) || !stops || doorsOpen && thing is obj_machinery_door)
                    continue;
                ShapeBox tile = WalkShapes.Block(x, y);
                if (!LocomotionSeam.BlocksFace(thing))
                {
                    // (what is wider than a tile, like the gateway, stands on all that it covers)
                    (int west, int south) = (x + (int)MathF.Floor(thing.bound_x / 32), y + (int)MathF.Floor(thing.bound_y / 32));
                    for (int tx = west; tx < west + MathF.Ceiling(thing.bound_width / 32); tx++)
                        for (int ty = south; ty < south + MathF.Ceiling(thing.bound_height / 32); ty++)
                            field.Close(WalkShapes.Block(tx, ty), radius);
                    if (thing.bound_width <= 32 && thing.bound_height <= 32)
                        return;
                    continue;
                }
                int dir = (int)thing.dir;
                if ((dir & 1) != 0) field.Close(tile with { Z1 = tile.Z0 }, radius);
                if ((dir & 2) != 0) field.Close(tile with { Z0 = tile.Z1 }, radius);
                if ((dir & 4) != 0) field.Close(tile with { X0 = tile.X1 }, radius);
                if ((dir & 8) != 0) field.Close(tile with { X1 = tile.X0 }, radius);
            }
        }

        private List<ShapeBox> Opened(obj_machinery_door door)
        {
            var boxes = new List<ShapeBox>();
            AtomShapes.WalkOpened(on, door, boxes);
            return boxes;
        }

        // What stands on the tile and around it, each with its boxes (metres from the tile's middle: west to east, south to north).
        public string Things(int x, int y)
        {
            var seen = new HashSet<ShapeIndex.Solid>();
            var lines = new List<string>();
            for (int ty = y + 1; ty >= y - 1; ty--)
                for (int tx = x - 1; tx <= x + 1; tx++)
                {
                    if (Dm.truthy(MapView.TurfAt(on, tx, ty, z)?.density))
                        lines.Add($"wall at ({tx}, {ty})");
                    foreach (ShapeIndex.Solid s in _index.At(tx, ty, z))
                        if (s.Stops != Stops.Nobody && seen.Add(s))
                            lines.Add($"{DmTypes.PathOf(s.Thing.GetType())} at ({s.Thing.x}, {s.Thing.y}) [{s.Stops}] " + string.Join(", ", s.Walk.Select(b => string.Create(CultureInfo.InvariantCulture,
                                $"{b.Min.X - (x - 0.5f) * 2:0.##}..{b.Max.X - (x - 0.5f) * 2:0.##} x {-b.Max.Z - (y - 0.5f) * 2:0.##}..{-b.Min.Z - (y - 0.5f) * 2:0.##} up to {b.Max.Y:0.##}"))));
                }
            return string.Concat(lines.Select(l => Environment.NewLine + "      " + l));
        }
    }

    /// <summary>Where the centre of a body can be: points a sprite pixel apart, over a whole level.</summary>
    private sealed class Field(int width, int height)
    {
        private const int Apart = 8, PerTile = 256 / Apart;

        private readonly int _wide = width * PerTile + 1, _high = height * PerTile + 1;
        private readonly bool[] _shut = new bool[(width * PerTile + 1) * (height * PerTile + 1)];

        public void Close(in ShapeBox box, int radius)
        {
            int south = -box.Z1, north = -box.Z0;
            for (int py = Math.Max(0, (south - radius) / Apart); py < _high && py * Apart < north + radius; py++)
                for (int px = Math.Max(0, (box.X0 - radius) / Apart); px < _wide && px * Apart < box.X1 + radius; px++)
                {
                    int dx = Math.Max(0, Math.Max(box.X0 - px * Apart, px * Apart - box.X1)), dy = Math.Max(0, Math.Max(south - py * Apart, py * Apart - north));
                    if (dx * dx + dy * dy < radius * radius)
                        _shut[py * _wide + px] = true;
                }
        }

        public (int X, int Y) TileOf(int point) => (Math.Min(width, point % _wide / PerTile + 1), Math.Min(height, point / _wide / PerTile + 1));

        public int Beside(int point, Span<int> into)
        {
            int x = point % _wide, y = point / _wide, count = 0;
            if (x > 0) into[count++] = point - 1;
            if (x < _wide - 1) into[count++] = point + 1;
            if (y > 0) into[count++] = point - _wide;
            if (y < _high - 1) into[count++] = point + _wide;
            return count;
        }

        // Every free point's region (from 1; 0 for a shut point) and how many points each has. Row by row: a run of free points belongs to the runs it touches in the
        // row before, and joins them.
        public int[] Regions(out int[] sizes)
        {
            var regions = new int[_shut.Length];
            var joined = new List<int> { 0 };
            int Root(int region)
            {
                while (joined[region] != region)
                    region = joined[region] = joined[joined[region]];
                return region;
            }
            for (int row = 0; row < _shut.Length; row += _wide)
                for (int x = 0; x < _wide; x++)
                {
                    int start = x, region = 0, last = 0;
                    for (; x < _wide && !_shut[row + x]; x++)
                    {
                        int before = row == 0 ? 0 : regions[row - _wide + x];
                        if (before == 0 || before == last)
                            continue;
                        last = before;
                        int root = Root(before);
                        if (region == 0)
                            region = root;
                        else if (root != region)
                            joined[root] = region;
                    }
                    if (x == start)
                        continue;
                    if (region == 0)
                        joined.Add(region = joined.Count);
                    regions.AsSpan(row + start, x - start).Fill(region);
                }
            int[] roots = Enumerable.Range(0, joined.Count).Select(Root).ToArray();
            sizes = new int[roots.Length];
            for (int i = 0; i < regions.Length; i++)
                if (regions[i] != 0)
                    sizes[regions[i] = roots[regions[i]]]++;
            return regions;
        }

        // The connected patches that are free here and shut in the other.
        public List<List<int>> Clusters(Field shut)
        {
            var patches = new List<List<int>>();
            var taken = new bool[_shut.Length];
            Span<int> around = stackalloc int[4];
            for (int start = 0; start < _shut.Length; start++)
            {
                if (_shut[start] || !shut._shut[start] || taken[start])
                    continue;
                taken[start] = true;
                var patch = new List<int> { start };
                for (int i = 0; i < patch.Count; i++)
                    foreach (int beside in around[..Beside(patch[i], around)])
                        if (!_shut[beside] && shut._shut[beside] && !taken[beside])
                        {
                            taken[beside] = true;
                            patch.Add(beside);
                        }
                patches.Add(patch);
            }
            return patches;
        }
    }
}
