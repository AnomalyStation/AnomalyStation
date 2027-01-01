using System.Numerics;
using Anomaly.Client.Shared.Render;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>The lines of the airflow streams: from anywhere in a room out through the hole, in arcs, round corners, together, and through no wall.</summary>
public class AirFieldTests
{
    // Rows from north to south; '#' a wall, '.' floor, ' ' space; x and y from 1 at the lower left corner.
    private sealed class Map(params string[] rows) : IAirMap
    {
        public int Width => rows[0].Length;
        public int Height => rows.Length;
        public char this[int x, int y] => x < 1 || y < 1 || x > Width || y > Height ? ' ' : rows[Height - y][x - 1];
        public bool IsSolid(int x, int y, int z) => this[x, y] == '#';
        public bool IsFloored(int x, int y, int z) => this[x, y] != ' ';
        public bool IsCovered(int x, int y, int z) => this[x, y] != ' ';
        public bool IsSpace(int x, int y, int z) => this[x, y] == ' ';
    }

    // A wind on every floor tile that goes the shortest way (round walls) to the hole, stronger near it, and a jet before it.
    private static AirField Field(Map map, int holeX, int holeY)
    {
        var field = new AirField(map);
        var far = new Dictionary<(int X, int Y), int> { [(holeX, holeY)] = 0 };
        var queue = new Queue<(int X, int Y)>(far.Keys);
        while (queue.TryDequeue(out (int X, int Y) at))
            foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (map[at.X + dx, at.Y + dy] == '.' && far.TryAdd((at.X + dx, at.Y + dy), far[at] + 1))
                    queue.Enqueue((at.X + dx, at.Y + dy));
        foreach (((int x, int y), int steps) in far)
        {
            Vector3 way = default;
            foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (far.TryGetValue((x + dx, y + dy), out int there))
                    way += new Vector3(dx, dy, 0) * (steps - there);
            field.Set(x, y, 1, steps == 0 ? Vector3.UnitX : Vector3.Normalize(way), 200f / (1 + steps));
        }
        for (int k = 1; k <= 3; k++)
            field.Set(holeX + k, holeY, 1, Vector3.UnitX, 200f / (1 + k));
        return field;
    }

    private static readonly Map Room = new(
        "#########   ",
        "#.......#   ",
        "#.......#   ",
        "#.......#   ",
        "#........   ",
        "#.......#   ",
        "#.......#   ",
        "#.......#   ",
        "#########   ");

    private static readonly Map Bend = new(
        "#########   ",
        "#.......#   ",
        "#.......#   ",
        "####.####   ",
        "#........   ",
        "#.......#   ",
        "#########   ");

    public static TheoryData<bool> Maps => new() { false, true };

    [Theory]
    [MemberData(nameof(Maps))]
    public void EveryLineGoesOutThroughTheHoleInArcs(bool bend)
    {
        Map map = bend ? Bend : Room;
        int holeY = bend ? 3 : 5;
        AirField field = Field(map, 9, holeY);
        var line = new List<AirField.Point>();
        int lines = 0;
        for (float x = 1.7f; x < 8.4f; x += 0.45f)
            for (float y = 1.7f; y < map.Height - 0.6f; y += 0.45f)
            {
                if (map[(int)MathF.Round(x), (int)MathF.Round(y)] != '.') continue;
                lines++;
                field.Trace(new Vector3(x, y, 1.3f), 1.1f, 1f, line);
                string from = $"from {x:0.00}, {y:0.00} ({line.Count} points, to {line[^1].At})";
                Assert.True(line[^1].At.X > 11f, from + " does not go out");
                for (int i = 1; i < line.Count; i++)
                {
                    Vector3 at = line[i].At;
                    Assert.False(map.IsSolid((int)MathF.Round(at.X), (int)MathF.Round(at.Y), 1), from + $" goes into the wall at {at}");
                    if (at.X < 9.5f) Assert.InRange(at.Z, 1f, 2f);
                    Assert.True(line[i].Time > line[i - 1].Time, from);
                    if (i > 1)
                        Assert.True(Vector3.Dot(Vector3.Normalize(at - line[i - 1].At), Vector3.Normalize(line[i - 1].At - line[i - 2].At)) > 0.92f, from + $" has a kink at {at}"); // 23 degrees in 0.24 m
                }
            }
        Assert.True(lines > 100);
    }

    [Fact]
    public void LinesRunTogetherFillTheHoleAndFanOutInSpace()
    {
        AirField field = Field(Room, 9, 5);
        var lines = new List<List<AirField.Point>>();
        for (float y = 1.55f; y < 8.5f; y += 0.13f)
        {
            lines.Add(new List<AirField.Point>());
            field.Trace(new Vector3(3f, y, 1.05f + 0.9f * (lines.Count * 0.618f % 1f)), 0.4f, 1f, lines[^1]);
        }
        float hole = Spread(9f), before = Spread(5f), space = Spread(11.3f);
        Assert.True(hole < 0.5f * before && hole < 1f, $"{before:0.00} tiles wide at x = 5, {hole:0.00} in the hole");
        Assert.True(space > 1.2f * hole, $"{hole:0.00} tiles wide in the hole, {space:0.00} two tiles out");

        // not in one point: every third of the opening, from side to side and from the floor to the ceiling, has its share
        foreach (Func<Vector3, float> across in new Func<Vector3, float>[] { p => p.Y - 4.5f, p => p.Z - 1f })
            for (int third = 0; third < 3; third++)
            {
                int there = At(9f).Count(p => (int)(across(p) * 3f) == third);
                Assert.True(there >= lines.Count / 6, $"{there} of {lines.Count} lines in third {third} of the hole");
            }

        IEnumerable<Vector3> At(float x) => lines.Select(l => l.First(p => p.At.X >= x).At);
        float Spread(float x) => At(x).Max(p => p.Y) - At(x).Min(p => p.Y);
    }

    [Fact]
    public void ALineGoesFromLevelToLevelAndDownThroughAHoleInTheFloor()
    {
        // two levels without a floor between them, a wind that goes up to the second one and then east
        var map = new Tall();
        var field = new AirField(map);
        for (int x = 1; x <= 5; x++)
        {
            field.Set(x, 1, 1, Vector3.Normalize(new Vector3(0.6f, 0, 1f)), 20f);
            field.Set(x, 1, 2, Vector3.UnitX, 40f);
        }
        var line = new List<AirField.Point>();
        field.Trace(new Vector3(1f, 1f, 1.2f), 0f, 0.5f, line);
        Assert.InRange(line[^1].At.Z, 2.05f, 3f);

        // the air runs on over a hole in the floor and sinks through it
        var floor = new AirField(new Map("...", ". .", "..."));
        floor.Set(1, 2, 1, Vector3.UnitX, 30f);
        floor.Trace(new Vector3(0.8f, 2f, 1.3f), 0f, 1.6f, line);
        Assert.True(line[^1].At.Z < 0.95f, "it ends at " + line[^1].At);

        // but not outside, past a hole in a wall
        floor.Set(2, 2, 1, Vector3.UnitX, 30f);
        floor.Trace(new Vector3(0.8f, 2f, 1.3f), 0f, 1.6f, line);
        Assert.True(line[^1].At.Z > 1f && line[^1].At.X > 3.5f, "it ends at " + line[^1].At);

        // and up through a hole in the roof it goes on upward, though the wind over the roof is not known
        var roof = new AirField(new Roof());
        roof.Set(1, 2, 1, Vector3.UnitX, 30f);
        roof.Set(2, 2, 1, Vector3.UnitZ, 60f);
        roof.Trace(new Vector3(0.8f, 2f, 1.3f), 0f, 1.6f, line);
        Assert.True(line[^1].At.Z > 2.9f, "it ends at " + line[^1].At);
    }

    // a room under a roof with a hole at (2, 2), over which is space
    private sealed class Roof : IAirMap
    {
        public bool IsSolid(int x, int y, int z) => false;
        public bool IsFloored(int x, int y, int z) => z == 1 || z == 2 && (x, y) != (2, 2);
        public bool IsCovered(int x, int y, int z) => IsFloored(x, y, z + 1);
        public bool IsSpace(int x, int y, int z) => z > 2 || z == 2 && (x, y) == (2, 2);
    }

    private sealed class Tall : IAirMap
    {
        public bool IsSolid(int x, int y, int z) => y != 1;
        public bool IsFloored(int x, int y, int z) => z == 1;
        public bool IsCovered(int x, int y, int z) => z == 2;
        public bool IsSpace(int x, int y, int z) => false;
    }
}
