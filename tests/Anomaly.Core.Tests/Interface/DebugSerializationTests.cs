using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tools;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Interface;

/// <summary>
/// The map loader's verification report (verify.dm check_for_errors) on a broken and a sound map, and the JSON round trip of
/// the datums that serialize themselves (a martial art, _martial.dm:46, and a memory, _memory.dm:78).
/// </summary>
public class DebugSerializationTests
{
    // a map in the port's text format: a path that does not exist, a tile without a turf, a tile with two turfs, a tile without an area
    private const string BrokenMap = """
        anomaly-map 1
        source test tg 1d99bd7f
        size 4 1 1
        chunk 32
        default /turf/open/space/basic | /area/space

        [chunk 1 1 1]
        1,1: /obj/nonexistent/thing | /turf/open/floor/iron | /area/station/hallway
        2,1: /obj/item/crowbar | /area/station/hallway
        3,1: /turf/open/floor/iron | /turf/closed/wall | /area/station/hallway
        4,1: /turf/open/floor/iron
        """;

    private const string SoundMap = """
        anomaly-map 1
        source test tg 1d99bd7f
        size 2 1 1
        chunk 32
        default /turf/open/space/basic | /area/space

        [chunk 1 1 1]
        1,1: /turf/open/floor/iron | /area/station/hallway
        2,1: /obj/item/crowbar | /turf/closed/wall | /area/station/hallway
        """;

    [Fact]
    public void AMapWithBadPathsAndBadTilesGetsAReportThatNamesThem()
    {
        var r = new AudioRoom(8, 8, seed: 19440);
        r.In(() =>
        {
            var map = Dm.@new<datum_parsed_map>(BrokenMap.Replace("\r\n", "\n"));
            var report = Assert.IsType<datum_map_report>(map.check_for_errors());

            Assert.False(Dm.truthy(report.crashed));
            Assert.False(Dm.truthy(report.loadable), "a tile without a turf or an area cannot be loaded");
            Assert.Equal(1, report.bad_paths.len);
            Assert.Contains("/obj/nonexistent/thing", Dm.each(report.bad_paths).Select(p => Dm.str(p)));
            var messages = Dm.each(report.bad_keys).SelectMany(k => Dm.each((DmList)report.bad_keys[k]).Select(m => Dm.str(m))).OrderBy(m => m).ToList();
            Assert.Equal(new[] { "0 areas instead of 1", "2 stacked turfs", "no turf" }, messages);
            Assert.StartsWith("mapreport_", Dm.str(report.tag));
            Assert.Contains(report, Dm.each(GLOB.map_reports));
        });
    }

    [Fact]
    public void ASoundMapGetsNoReport()
    {
        var r = new AudioRoom(8, 8, seed: 19441);
        r.In(() =>
        {
            var map = Dm.@new<datum_parsed_map>(SoundMap.Replace("\r\n", "\n"));
            Assert.False(Dm.truthy(map.check_for_errors()));
        });
    }

    [Fact]
    public void AMartialArtAndAMemorySurviveTheirJsonRoundTrip()
    {
        var r = new AudioRoom(24, 9, seed: 19442);
        r.In(() => TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root));
        mob_living_carbon_human cap = r.Join(4, 4, "Cap");
        r.In(() =>
        {
            cap.mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_captain)) as datum_job);
            SSid_access.spare_id_safe_code = "40213";
            Waiting.NoSleep(SSjob.promote_to_captain(cap, FALSE));
        });

        r.In(() =>
        {
            var art = Dm.@new<datum_martial_art>(null);
            art.name = "Test Fu";
            art.id = "test_fu";
            art.pacifist_style = TRUE;
            var back = Assert.IsAssignableFrom<DmList>(Dm.json_decode(art.serialize_json()));
            Assert.Equal("Test Fu", Dm.str(back["name"]));
            Assert.Equal("test_fu", Dm.str(back["id"]));
            Assert.True(Dm.truthy(back["pacifist_style"]));

            var memory = Assert.IsAssignableFrom<datum_memory>(cap.mind.memories[typeof(datum_memory_key_captains_spare_code)]);
            var data = Assert.IsAssignableFrom<DmList>(Dm.json_decode(memory.serialize_json()));
            Assert.Equal(Dm.str(memory.name), Dm.str(data["name"]));
            Assert.Equal(memory.story_value, Dm.num(data["story_value"]));
            Assert.Equal(Dm.str(memory.where), Dm.str(data["where"]));
        });
    }
}
