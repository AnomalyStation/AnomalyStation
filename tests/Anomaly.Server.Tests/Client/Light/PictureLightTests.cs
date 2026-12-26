using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Light;
using Anomaly.Client.Shared.World;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>
/// Where a standing picture (a tree, a bush, an item) takes its light: from the tile it stands on, seen from any side. The rules are
/// prop_atlas.gdshaderinc's, read from the shader and worked out here (light_grid.gdshaderinc: anomaly_stack_layer, anomaly_open_sky).
/// </summary>
public class PictureLightTests
{
    private const int Side = 7;

    private static readonly string Shader = File.ReadAllText(RepoFile("godot", "shaders", "prop_atlas.gdshaderinc"));

    [Fact]
    public void APictureTakesTheLightOfItsOwnLevelHoweverLowItSits()
    {
        string json = File.ReadAllText(RepoFile("godot", "assets", "world_looks.json"));
        WorldLooks looks = WorldLooks.Parse(json);
        using JsonDocument document = JsonDocument.Parse(json);
        var heights = document.RootElement.EnumerateObject().Select(e => (Type: e.Name, Look: looks.Find(e.Name)))
            .Where(e => e.Look.Mode != WorldLookMode.Floor).Select(e => (e.Type, e.Look.Y)).ToList();
        heights.AddRange(new (string Type, float Y)[] { ("on the floor", 0f), ("on a table", WorldGeometry.TableTop), ("deep in the ground", -1.5f) });
        Assert.Contains(heights, h => h.Y < -0.5f);
        foreach ((string type, float height) in heights)
            for (int z = 1; z <= 3; z++)
            {
                double at = TileSpace.WorldY(z) + height + LightOverFeet(height);
                Assert.True(z == TileSpace.LevelAt((float)at), $"{type}, {height} m over the floor of level {z}: lit as on level {TileSpace.LevelAt((float)at)}");
            }
    }

    [Theory]
    [InlineData(0, 1)] // the wall is north of it
    [InlineData(1, 0)] // east
    [InlineData(0, -1)] // south
    [InlineData(-1, 0)] // west
    public void APictureBesideAWallHasItsOwnTilesSkyFromEverySide(int wallX, int wallY)
    {
        const int x = 4, y = 4;
        var cells = new ArrayCells(Side, Side);
        for (int i = 1; i <= Side; i++)
            for (int j = 1; j <= Side; j++)
                cells.SetSpace(i, j, true); // open to the sky
        for (int along = -3; along <= 3; along++)
            cells.SetOpaque(x + wallX + along * wallY, y + wallY + along * wallX, true);
        var sky = new byte[(Side + 1) * (Side + 1)];
        SkyLight.Fill(sky, cells, 1);
        Assert.Equal(255, sky[y * (Side + 1) + x]);
        Assert.Equal(0, sky[(y + wallY) * (Side + 1) + x + wallX]);

        // seen from the four sides and the corners between them; the wall hides it from an eye on the same floor, not from one on the deck above
        for (int eye = 0; eye < 8; eye++)
            foreach (double off in new[] { 0, 0.9 }) // metres toward the wall from the tile's centre: a tree tuned to stand there
            {
                double toX = Math.Sin(eye * Math.PI / 4), toZ = -Math.Cos(eye * Math.PI / 4); // north is -z
                double open = OpenSky(sky, TileSpace.WorldX(x) + off * wallX, TileSpace.WorldZ(y) - off * wallY, toX, toZ);
                Assert.True(open > 0.999, $"seen from {eye * 45} degrees, {off} m off the centre: {open:0.00} of its tile's sky");
            }
    }

    // How far over its feet a picture whose feet are `height` over the floor takes its light: the y of v_world over `here`.
    private static double LightOverFeet(double height)
    {
        string rule = Regex.Match(Shader, @"v_world = here \+ vec3\(0\.0, ([^;]*), 0\.0\);").Groups[1].Value;
        Assert.NotEmpty(rule);
        double sum = 0;
        foreach (Match term in Regex.Matches(rule, @"(^|[+-] )(min\(COLOR\.b, 0\.0\)|[\w.]+)"))
        {
            string name = term.Groups[2].Value;
            double value = name.StartsWith("min(", StringComparison.Ordinal) ? Math.Min(height, 0) : Number(char.IsDigit(name[0]) ? name
                : Regex.Match(Shader, $@"const float {name} = ([\d.]+);").Groups[1].Value);
            sum += term.Groups[1].Value == "- " ? -value : value;
        }
        return sum;
    }

    // anomaly_open_sky for a picture turned to an eye toward (toX, toZ), asked from where the shader asks for it.
    private static double OpenSky(byte[] sky, double worldX, double worldZ, double toX, double toZ)
    {
        const double tile = TileSpace.TileSize;
        bool ownTile = Shader.Contains("sky_from.xz = floor(v_world.xz * 0.5) * 2.0 + 1.0 - wn.xz * 0.5 * anomaly_light_tile_metres;", StringComparison.Ordinal)
            && Shader.Contains("anomaly_sky_light(sky_from, wn)", StringComparison.Ordinal)
            && Shader.Contains("anomaly_sun_share = anomaly_sun_share_of((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, sky_from, wn,", StringComparison.Ordinal);
        if (ownTile)
        {
            worldX = Math.Floor(worldX * 0.5) * 2 + 1 - toX * 0.5 * tile;
            worldZ = Math.Floor(worldZ * 0.5) * 2 + 1 - toZ * 0.5 * tile;
        }
        double u = (worldX + toX * 0.5 * tile) / tile + 0.5, v = -(worldZ + toZ * 0.5 * tile) / tile + 0.5;
        int i = (int)Math.Floor(u), j = (int)Math.Floor(v);
        double Texel(int x, int y) => sky[Math.Clamp(y, 0, Side) * (Side + 1) + Math.Clamp(x, 0, Side)] / 255.0;
        double south = double.Lerp(Texel(i, j), Texel(i + 1, j), u - i), north = double.Lerp(Texel(i, j + 1), Texel(i + 1, j + 1), u - i);
        return double.Lerp(south, north, v - j);
    }

    private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    private static string RepoFile(params string[] parts)
    {
        for (string dir = AppContext.BaseDirectory; dir != null; dir = Path.GetDirectoryName(dir))
        {
            string candidate = Path.Combine(new[] { dir }.Concat(parts).ToArray());
            if (File.Exists(candidate))
                return candidate;
        }
        throw new FileNotFoundException(string.Join("/", parts));
    }
}
