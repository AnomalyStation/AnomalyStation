using System.Linq;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Integration;
using Anomaly.Server.Tests.M3Maps.R4;
using Anomaly.Shapes;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Shapes;

/// <summary>
/// What a player aims at is what the server hits (docs/ai/specs/real-3d.md, section 5.1): on whole maps, the shape the client's side of the library gives for a thing it
/// was sent is the one the server's side gives for the atom.
/// </summary>
public class ShapeAgreementTests(ITestOutputHelper output)
{
    [MetaServerTheory]
    [InlineData("metastation")]
    [InlineData("metastation_tall")]
    public void The_shape_of_every_thing_is_the_same_on_both_sides(string map)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7, TimeoutSteps = 20000 }, MapJoinTests.MapConfig(map, MetaServer.Folder(), noInterest: true), strict: false);
        ReplicaWorld replica = w.Join("Walker").Client.Replica;
        w.Run(20);
        var tables = new ReplicaTables(replica);
        ReplicaEntity[] things = replica.Entities.Where(e => !e.IsVisual && StaticPropRule.IsCandidate(e.TypePath, e.HasPos)).ToArray();
        ThingLook LookOf(ReplicaEntity e) => replica.TryGetAppearance(e.State.Appearance, out AppearanceEntry root) ? ReplicaShapes.LookOf(tables, root) : new ThingLook();
        WorldPlan plan = ChunkPlanner.Plan(replica.Map, null, things.Select(e => ReplicaShapes.PlanOf(replica, e)).ToList());
        var at = things.ToLookup(e => ((int)e.State.X, (int)e.State.Y, (int)e.State.Z));
        ModelPose.Surroundings around = ReplicaShapes.Around(replica, (e, model, dz) => at[(e.X, e.Y, e.Z + dz)].Any(o => ThingShapes.ModelOf(LookOf(o)) == model));

        int same = 0;
        var different = new Dictionary<string, List<string>>();
        var flat = new Dictionary<string, int>(); // dense things drawn as flat pictures
        using (w.World.Enter())
        {
            foreach (ReplicaEntity e in things)
            {
                if (!w.World.Objects.TryGet(e.Id, out object known) || known is not atom_movable atom)
                    continue; // gone since the last snapshot
                PlanEntity seen = ReplicaShapes.PlanOf(replica, e);
                List<ShapePart> client = new(), server = new();
                DrawnAs shown = ThingShapes.Hit(seen, LookOf(e), replica.IsSolid(seen.X, seen.Y, seen.Z), plan.Probe, around, client), hit = AtomShapes.Hit(w.World, atom, server);
                if (hit == DrawnAs.Picture && atom is obj && Dm.truthy(atom.density))
                    flat[$"{e.TypePath} [{seen.IconState}]"] = flat.GetValueOrDefault($"{e.TypePath} [{seen.IconState}]") + 1;
                if (shown == hit && client.ToHashSet().SetEquals(server))
                {
                    same += hit == DrawnAs.Picture ? 0 : 1;
                    continue;
                }
                if (!different.TryGetValue(e.TypePath, out List<string> places))
                    different[e.TypePath] = places = new List<string>();
                places.Add($"({seen.X}, {seen.Y}, {seen.Z}) {seen.IconState}: client {client.Count} parts, server {server.Count}");
            }
        }
        output.WriteLine($"{map}: {same} shapes agree, {different.Values.Sum(p => p.Count)} do not");
        output.WriteLine($"{flat.Values.Sum()} dense things are flat pictures: {string.Join(", ", flat.OrderByDescending(f => f.Value).Select(f => $"{f.Value} {f.Key}"))}");
        Assert.True(different.Count == 0, string.Join(Environment.NewLine, different.OrderByDescending(d => d.Value.Count).Take(40).Select(d => $"{d.Value.Count} x {d.Key}, first {d.Value[0]}")));
        Assert.True(same > 5000);

        AssertCurrent(w.World, "after the join");
        Change(w.World);
        AssertCurrent(w.World, "after the changes");
        w.Run(100); // (airlocks shut again, the round goes on)
        AssertCurrent(w.World, "five seconds later");
        List<string> others = BoxCollisionGameplayTests.Different(w, replica); // and the client's body collides with the same boxes
        w.Run(5);
        others = others.Intersect(BoxCollisionGameplayTests.Different(w, replica)).ToList(); // (the client is a tick behind: a rock that was dug through just now is no difference)
        Assert.True(others.Count == 0, string.Join(Environment.NewLine, others));
    }

    private static void AssertCurrent(World world, string when)
    {
        List<string> stale = Stale(world);
        Assert.True(stale.Count == 0, $"{when}:{Environment.NewLine}{string.Join(Environment.NewLine, stale)}");
    }

    // What the index says of every thing on a turf, where that is not what the thing's own shape is now.
    private static List<string> Stale(World world)
    {
        using World.Scope _ = world.Enter();
        ShapeIndex index = ShapeIndex.Of(world);
        var stale = new List<string>();
        int seen = 0;
        for (long id = 0; stale.Count < 20 && world.Objects.TryGetNextLive(id, out id, out object made);)
        {
            if (made is not obj { loc: turf on, pulledby: null } thing || LocomotionSeam.TryGetState(world, id, out var _, out var _))
                continue; // (what somebody drags, or left beside the middle of its tile, has its shape there)
            List<ShapePart> hit = new();
            List<ShapeBox> walk = new();
            DrawnAs drawn = AtomShapes.Hit(world, thing, hit);
            Stops stops = AtomShapes.Walk(world, thing, walk);
            ShapeIndex.Solid kept = index.Find(thing);
            if (thing.invisibility > Defines.SEE_INVISIBLE_LIVING || thing is obj_effect_mapping_helpers or obj_effect_spawner)
                hit.Clear(); // (nobody sees it, so nothing meets it)
            else if (hit.Count > 0 && (kept == null || kept.Drawn != drawn || !kept.Hit.ToHashSet().SetEquals(hit)))
                stale.Add($"{thing.GetType().Name} at ({on.x}, {on.y}, {on.z}) {thing.icon_state}: hit shape");
            else if (walk.Count > 0 && (kept == null || kept.Stops != stops || !kept.Walk.ToHashSet().SetEquals(walk)))
                stale.Add($"{thing.GetType().Name} at ({on.x}, {on.y}, {on.z}) {thing.icon_state}: walk shape");
            else if (hit.Count == 0 && walk.Count == 0 && kept != null)
                stale.Add($"{thing.GetType().Name} at ({on.x}, {on.y}, {on.z}) {thing.icon_state}: has none now");
            else if (hit.Count > 0 && hit[0].Bounds() is var (min, max) && (min + max) / 2 is var middle
                     && !index.At(TileSpace.TileAt(middle.X), TileSpace.TileAt(-middle.Z), (int)on.z).Contains(kept))
                stale.Add($"{thing.GetType().Name} at ({on.x}, {on.y}, {on.z}) {thing.icon_state}: not in its tile");
            else
                seen += hit.Count > 0 ? 1 : 0;
        }
        if (seen < 5000)
            stale.Add($"only {seen} things looked at");
        return stale;
    }

    // Things move, turn, open and break, and walls fall.
    private static void Change(World world)
    {
        using World.Scope _ = world.Enter();
        List<T> Some<T>(int count) where T : atom
        {
            var some = new List<T>();
            for (long id = 0; some.Count < count && world.Objects.TryGetNextLive(id, out id, out object made);)
                if (made is T { loc: turf } one)
                    some.Add(one);
            return some;
        }
        foreach (obj_machinery_door_airlock door in Some<obj_machinery_door_airlock>(60))
            Waiting.Detach(door.open());
        foreach (obj_structure_closet closet in Some<obj_structure_closet>(60))
            Waiting.NoSleep(closet.forceMove(get_step(closet, (int)closet.x % 2 == 0 ? NORTH : EAST) ?? closet.loc));
        foreach (obj_structure_chair chair in Some<obj_structure_chair>(60))
            Waiting.NoSleep(chair.setDir(chair.dir == NORTH ? EAST : NORTH));
        foreach (obj_structure_window window in Some<obj_structure_window>(60))
            qdel(window);
        foreach (obj_structure_table table in Some<obj_structure_table>(20))
            table.set_density(FALSE);
        foreach (obj_machinery_firealarm alarm in Some<obj_machinery_firealarm>(20))
        {
            for (int x = -1; x <= 1; x++)
                if (locate((float)alarm.x + x, (float)alarm.y + 1, alarm.z) is turf_closed_wall wall)
                    Waiting.NoSleep(wall.ChangeTurf(typeof(turf_open_floor_plating)));
        }
    }
}
