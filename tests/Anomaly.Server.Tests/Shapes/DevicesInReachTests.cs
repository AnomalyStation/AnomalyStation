using System.IO;
using System.Linq;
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
/// Every device of a map that a hand gets to by tg's tiles can be touched (docs/ai/specs/real-3d.md, section 5.2): for every machine, cabinet, locker and board, whether
/// somebody standing on some free tile reaches it when a hand reaches 3 metres. The rest are listed in <c>build/reach/</c> with a tile tg reaches them from. By default
/// a hand reaches 2 metres, and what hangs on the wall behind a table is out of reach until one climbs it.
/// </summary>
public class DevicesInReachTests(ITestOutputHelper output)
{
    [MetaServerTheory]
    [InlineData("metastation")]
    [InlineData("metastation_tall")]
    public void A_hand_reaches_every_device(string map)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7, TimeoutSteps = 20000 }, MapJoinTests.MapConfig(map, MetaServer.Folder(), noInterest: true), strict: false);
        w.Run(20);
        Reach.SetHand(w.World, 3f);
        var out_of_reach = new List<string>();
        int all = 0;
        using (w.World.Enter())
        {
            mob_living_carbon_human who = Dm.@new<mob_living_carbon_human>(locate(1, 1, 1));
            ShapeIndex index = ShapeIndex.Of(w.World);
            (int width, int height) = (MapView.Width(w.World), MapView.Height(w.World));
            foreach (int z in Enumerable.Range(1, MapView.Levels(w.World)).Where(MapView.CellsOf(w.World).HasField))
                for (int x = 1; x <= width; x++)
                    for (int y = 1; y <= height; y++)
                        foreach (ShapeIndex.Solid solid in index.At(x, y, z).ToArray()) // (a copy: whoever stands on the level below makes a tile of space there)
                        {
                            atom_movable thing = solid.Thing;
                            if ((int)thing.x != x || (int)thing.y != y || solid.Hit.Count == 0 || thing is not (obj_machinery or obj_structure_extinguisher_cabinet or obj_structure_fireaxecabinet
                                    or obj_structure_noticeboard or obj_structure_closet) || thing is obj_machinery_camera)
                                continue;
                            all++;
                            if (!InReach(who, thing, x, y, z) && InTilesReach(thing, x, y, z) is { } from)
                                out_of_reach.Add($"{DmTypes.PathOf(thing.GetType())} at ({x}, {y}, {z}), in tg from ({from.x}, {from.y})");
                        }
        }
        string folder = Path.Combine(MetaServer.Folder(), "..", "build", "reach");
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, map + ".txt"), out_of_reach);
        output.WriteLine($"{out_of_reach.Count} of {all} devices are out of every hand's reach");
        Assert.True(out_of_reach.Count == 0, string.Join(Environment.NewLine, out_of_reach.Take(80)));
    }

    private static bool InReach(mob_living who, atom thing, int x, int y, int z)
    {
        for (int level = z; level >= Math.Max(1, z - 1); level--)
            for (int dx = -2; dx <= 2; dx++)
                for (int dy = -2; dy <= 2; dy++)
                    if (locate(x + dx, y + dy, level) is turf stand && Free(stand))
                        foreach ((float east, float north) in Places)
                            if (Reach.From(stand, who, thing, east, north))
                                return true;
        return false;
    }

    // The middle of a tile, and as near to its sides as a body gets to a wall there.
    private static readonly (float East, float North)[] Places = [(0f, 0f), (0.64f, 0f), (-0.64f, 0f), (0f, 0.64f), (0f, -0.64f)];

    private static turf InTilesReach(atom thing, int x, int y, int z)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (locate(x + dx, y + dy, z) is turf stand && Free(stand) && Dm.truthy(Waiting.NoSleep(stand.Adjacent(thing))))
                    return stand;
        return null;
    }

    // Whether one can stand on a tile (a door opens, a pane at its edge leaves room, and one climbs a table).
    private static bool Free(turf stand)
        => !Dm.truthy(stand.density) && !Dm.each<obj>(stand).Any(o => Dm.truthy(o.density) && o is not (obj_machinery_door or obj_structure_table) && !LocomotionSeam.BlocksFace(o));
}
