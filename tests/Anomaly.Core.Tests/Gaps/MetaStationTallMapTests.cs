using System.IO;
using System.Runtime.CompilerServices;

namespace Anomaly.Core.Tests.Gaps;

/// <summary>What must hold in the text of MetaStation Tall's map: mistakes the server only warns about when it loads the map.</summary>
public class MetaStationTallMapTests
{
    private static string[] Lines([CallerFilePath] string here = null)
        => File.ReadAllLines(Path.Combine(Path.GetDirectoryName(here), "../../../maps/map_files/MetaStation_Tall/MetaStation_Tall.as3dmap"));

    // a roof under the open sky that starts with air empties it into space at every round's start
    [Fact]
    public void Roofs_open_to_the_sky_hold_no_air()
        => Assert.DoesNotContain(Lines(), l => l.Contains("/turf/open/floor/plating{ceiling = \"none\"}"));

    [Fact]
    public void Every_requests_console_setting_lies_on_a_console()
        => Assert.DoesNotContain(Lines(), l => l.Contains("/mapping_helpers/requests_console/") && !l.Contains("/obj/machinery/requests_console/"));
}
