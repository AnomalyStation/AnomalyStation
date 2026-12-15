using System.IO;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.M3Maps.P2;
using Anomaly.Core.Tg;
using Xunit;
using Xunit.Abstractions;

namespace Anomaly.Core.Tests.Tg.Boot;

/// <summary>
/// The showroom (maps/map_jsons/showroom.json) booted whole, with Lavaland and its ruins, boots without runtimes:
/// - its airlock pumps stand between two external airlocks and its mech pad console beside a mech pad (tg CRASHes on a mapped
///   pump without airlocks, airlock_pump.dm:500, and runtimes on a mapped console without a pad, mechlaunchpad.dm:31);
/// - the Syndicate Lava Base's modular map roots load their modules while SSmapping initializes, before SSatoms, as tg's
///   do. A module waits in StartLoadingMap for the base to finish loading; it used to load only after SSatoms, so its
///   initTemplateBounds built its pipenets into the base's machines that SSair had not yet set up (set_pipenet out of
///   bounds). Every other Lavaland ruin is blacklisted, and the mistake room is pinned to mistake_inevitable, whose pipes meet
///   the base's scrubber east of it.
/// </summary>
public class ShowroomBootTests
{
    private readonly ITestOutputHelper _output;

    public ShowroomBootTests(ITestOutputHelper output) => _output = output;

    private static string Folder()
    {
        string folder = MetaMaps.Folder();
        return folder != null && File.Exists(Path.Combine(folder, "map_jsons", "showroom.json")) ? folder : null;
    }

    [Fact]
    public void The_showroom_and_the_syndicate_base_modules_boot_without_runtimes()
    {
        string folder = Folder();
        if (folder == null)
            return;
        string toml = null;
        World world = TgTestWorld.Boot(out TgTestWorld.Log log, seed: 19362, configure: w =>
        {
            MapSeam.Select(w, new MapSelection(folder, "showroom"));
            IDmFileSystem files = DmWorldState.Of(w).Files;
            // every Lavaland ruin but the syndicate base is blacklisted (tg's lavaruinblacklist.txt), so the seeding places it
            files.WriteText("config/lavaruinblacklist.txt", string.Join("\n", Directory.GetFiles(Path.Combine(folder, "RandomRuins", "LavaRuins"), "*.as3dmap")
                .Select(f => "_maps/RandomRuins/LavaRuins/" + Path.GetFileNameWithoutExtension(f) + ".dmm")
                .Where(f => !f.EndsWith("/lavaland_surface_syndicate_base1.dmm", StringComparison.Ordinal))));
            toml = files.ReadText("strings/modular_maps/syndicatebase.toml")
                .Replace("\"mistake_unlikely.dmm\", \"mistake_feasible.dmm\", \"mistake_inevitable.dmm\"", "\"mistake_inevitable.dmm\"", StringComparison.Ordinal);
            files.WriteText("strings/modular_maps/syndicatebase.toml", toml);
        }, compiledMap: TgWorld.CompiledMap, maxTicks: 400);
        world.Step(20);
        foreach (var e in log.Runtimes)
            _output.WriteLine(e.ToString());
        Assert.DoesNotContain("mistake_feasible", toml, StringComparison.Ordinal);
        Assert.Contains(log.Lines, l => l.Contains("Successfully placed Lava-Ruin Syndicate Lava Base", StringComparison.Ordinal));
        Assert.Empty(log.Runtimes);
    }
}
