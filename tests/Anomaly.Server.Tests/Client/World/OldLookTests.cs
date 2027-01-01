using System.IO;
using System.Text.RegularExpressions;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>
/// A thing's old look is set aside while its new one is built (MapRenderer.BuildInstances), and taken back when the new one can't be drawn.
/// </summary>
public class OldLookTests
{
    [Theory]
    [InlineData(true, true, false, true)] // the atlas is full
    [InlineData(true, false, true, true)] // its model's textures still decode
    [InlineData(true, false, false, false)] // the new look stands
    [InlineData(false, true, false, false)] // nothing on screen to go back to
    [InlineData(false, false, true, false)]
    public void AThingWhoseNewLookCannotBeDrawnTakesItsOldOneBack(bool drawn, bool noRoom, bool waits, bool expected)
        => Assert.Equal(expected, StaticPropRule.TakesOldLookBack(drawn, noRoom, waits));

    /// <summary>
    /// The new look starts with nothing of the old one: what clearing a look empties, setting it aside empties too. A lamp's clip left out of it went on
    /// after its flicker had ended. (Read from the source: the renderer needs the engine.)
    /// </summary>
    [Fact]
    public void SettingALookAsideStartsAnewWhatClearingItEmpties()
    {
        string clears = Method(File.ReadAllText(RepoFile("godot", "scripts", "MapRenderer.cs")), "private void ClearInstances(StaticRecord record)");
        string setsAside = Method(File.ReadAllText(RepoFile("godot", "scripts", "Render", "StaticProps.cs")), "public StaticRecord SetAside()");
        string[] emptied = Regex.Matches(clears, @"^\s*record\.(\w+)(?:\.Clear\(\)| = (?:null|false));", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToArray();
        string[] startedAnew = Regex.Matches(setsAside, @"^\s*(\w+) = (?:new\(\)|null|false);", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToArray();
        Assert.Contains("Instances", emptied);
        Assert.Contains("Clip", emptied);
        Assert.Empty(emptied.Except(startedAnew));
    }

    /// <summary>
    /// A look that is taken back lays the things on its tile again only when it is one they lie on. A charger that did so built the other charger on its table,
    /// which built the first again, without end.
    /// </summary>
    [Theory]
    [InlineData("metal_table", true)]
    [InlineData("storage_rack", true)]
    [InlineData("station_bed", true)]
    [InlineData("locker_wardrobe", true)]
    [InlineData("crate_metal_crate", true)]
    [InlineData("cell_charger_empty", false)]
    [InlineData("weapon_recharger_empty", false)]
    public void OnlyAModelThingsLieOnLaysThem(string id, bool lays)
    {
        ModelCatalog catalog = ModelCatalog.Parse(File.ReadAllText(ModelCatalog.Locate()!));
        Assert.Equal(lays, catalog.Entries.Single(e => e.Id == id).LaysThings);
        string renderer = File.ReadAllText(RepoFile("godot", "scripts", "MapRenderer.cs"));
        Assert.Contains("bool laid = record.Model is { LaysThings: true };", Method(renderer, "private void BuildInstances(StaticRecord record)"));
    }

    private static string Method(string source, string signature)
    {
        source = source.Replace("\r\n", "\n");
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, signature);
        return source[start..source.IndexOf("\n    }\n", start, StringComparison.Ordinal)];
    }

    private static string RepoFile(params string[] parts)
    {
        string dir = AppContext.BaseDirectory;
        while (dir != null)
        {
            string candidate = Path.Combine(new[] { dir }.Concat(parts).ToArray());
            if (File.Exists(candidate))
                return candidate;
            dir = Path.GetDirectoryName(dir);
        }
        throw new FileNotFoundException(string.Join("/", parts));
    }
}
