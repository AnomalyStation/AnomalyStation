using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// tg's exosuit construction (mecha_construction_paths.dm) through the real server on MetaStation: a roboticist clicks a Ripley
/// chassis with its five limbs, each drawn on it as it goes on, then with every tool, board, part and sheet of its construction path;
/// his client sees each step's sprite, and the last weld leaves a Ripley where the chassis stood. The same with a chassis and limbs he
/// prints at Meta's exosuit fabricator, and he climbs into that Ripley.
/// </summary>
public class MechConstructionGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Do(RealHeadlessWorld w, Action a)
    {
        using (w.World.Enter())
            a();
    }

    private static (string State, List<string> Overlays) Seen(ReplicaWorld replica, atom a)
    {
        var overlays = new List<string>();
        ReplicaEntity seen = replica.Entities.FirstOrDefault(e => e.Id == a.dm_id);
        if (seen == null || !replica.TryGetAppearance(seen.State.Appearance, out AppearanceEntry look))
            return (null, overlays);
        foreach (TableRef o in look.Overlays)
            if (replica.TryGetAppearance(o, out AppearanceEntry overlay))
                overlays.Add(replica.ResolveString(overlay.IconState));
        return (replica.ResolveString(look.IconState), overlays);
    }

    // a floor tile with a clear floor tile east of it
    private static (int X, int Y) ClearPair(RealHeadlessWorld w, int z)
        => In(w, () =>
        {
            int maxx = (int)Dm.num(world.maxx), maxy = (int)Dm.num(world.maxy);
            bool Clear(turf t) => t is turf_open_floor && !Dm.truthy(t.density) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density) || a is obj_item);
            for (int y = 2; y < maxy - 1; y++)
                for (int x = 2; x < maxx - 2; x++)
                    if (Clear(locate(x, y, z) as turf) && Clear(locate(x + 1, y, z) as turf))
                        return (x, y);
            throw new InvalidOperationException("no clear floor");
        });

    // the Ripley's construction path up to its last weld
    private static readonly (Type Key, float? Amount)[] RipleyPath =
    {
        (typeof(obj_item_wrench), null), (typeof(obj_item_screwdriver), null), (typeof(obj_item_stack_cable_coil), 5),
        (typeof(obj_item_wirecutters), null), (typeof(obj_item_circuitboard_mecha_ripley_main), null), (typeof(obj_item_screwdriver), null),
        (typeof(obj_item_circuitboard_mecha_ripley_peripherals), null), (typeof(obj_item_screwdriver), null),
        (typeof(obj_item_stock_parts_scanning_module), null), (typeof(obj_item_screwdriver), null),
        (typeof(obj_item_stock_parts_capacitor), null), (typeof(obj_item_screwdriver), null),
        (typeof(obj_item_stock_parts_servo), null), (typeof(obj_item_screwdriver), null),
        (typeof(obj_item_stock_parts_power_store_cell_high), null), (typeof(obj_item_screwdriver), null),
        (typeof(obj_item_stack_sheet_iron), 5), (typeof(obj_item_wrench), null), (typeof(obj_item_weldingtool), null),
        (typeof(obj_item_stack_rods), 10),
    };

    private static ClickTarget Entity(atom a) => new(TargetKind.Entity, a.dm_id, 0, 0, 0, 16, 16);

    private static void Click(RealHeadlessWorld w, RealHeadlessWorld.Player p, atom a)
    {
        Assert.True(p.Session.Click(Entity(a), ClickButton.Left, ClickModifiers.None));
        w.Run(Second);
    }

    // the step's tool, board, part or stack in hand, then a click on the chassis
    private static void UseOn(RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living_carbon_human me, atom chassis, Type type, float? amount = null)
    {
        Do(w, () =>
        {
            foreach (object held in Dm.each(me.held_items.Copy()))
                if (held is obj_item old)
                    qdel(old);
            var item = (obj_item)(amount == null ? Dm.@new(type, me.loc) : Dm.@new(type, me.loc, amount.Value, FALSE));
            Assert.True(Dm.truthy(Waiting.NoSleep(me.put_in_hands(item, merge_stacks: FALSE))));
            if (item is obj_item_weldingtool welder)
                Waiting.NoSleep(welder.attack_self(me));
        });
        w.Run(2);
        Click(w, p, chassis);
    }

    private static turf FreeTileBy(atom a) => Dm.each<turf>(Dm.list(get_step(a, SOUTH), get_step(a, NORTH), get_step(a, EAST), get_step(a, WEST)))
        .First(t => t is turf_open && !Dm.truthy(t.density) && !Dm.each<atom>(t.contents).Any(c => Dm.truthy(c.density)));

    [MetaServerFact]
    public void A_roboticist_builds_a_ripley_from_its_chassis_step_by_step()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 16710, TimeoutSteps = 24000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player p = w.Join("Roboticist");
        var me = (mob_living_carbon_human)w.MobOf(p);
        ReplicaWorld replica = p.Session.Replica;
        w.Run(4 * Second);
        var runtimes = new List<string>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e.ToString()); previous?.Invoke(e); };
        string Runtimes() => string.Join("\n----\n", runtimes);

        int z = In(w, () => (int)me.z);
        (int x, int y) = ClearPair(w, z);
        var chassis = In(w, () =>
        {
            Waiting.NoSleep(me.forceMove(locate(x, y, z)));
            return Dm.@new<obj_item_mecha_parts_chassis_ripley>(locate(x + 1, y, z));
        });
        w.Run(Second);

        void Use(Type type, float? amount = null) => UseOn(w, p, me, chassis, type, amount);

        // the limbs: each one is drawn on the chassis the client sees
        Use(typeof(obj_item_mecha_parts_part_ripley_torso));
        Assert.Contains("ripley_harness+o", Seen(replica, chassis).Overlays);
        Use(typeof(obj_item_mecha_parts_part_ripley_left_arm));
        Use(typeof(obj_item_mecha_parts_part_ripley_right_arm));
        Use(typeof(obj_item_mecha_parts_part_ripley_left_leg));
        Assert.Equal(4, Seen(replica, chassis).Overlays.Count);
        Use(typeof(obj_item_mecha_parts_part_ripley_right_leg));
        Assert.Equal("ripley0", Seen(replica, chassis).State);
        Assert.Empty(Seen(replica, chassis).Overlays);

        // the construction path, each step's sprite in the client
        for (int i = 0; i < RipleyPath.Length; i++)
        {
            Use(RipleyPath[i].Key, RipleyPath[i].Amount);
            Assert.True(Seen(replica, chassis).State == "ripley" + (i + 1), $"step {i + 1} ({RipleyPath[i].Key.Name}) shows {Seen(replica, chassis).State}; runtimes: " + Runtimes());
        }
        output.WriteLine($"the chassis reached {Seen(replica, chassis).State}");

        // the last weld: a Ripley stands where the chassis stood, and the client sees it
        Use(typeof(obj_item_weldingtool));
        Assert.True(In(w, () => QDELETED(chassis)), "the chassis became the exosuit; runtimes: " + Runtimes());
        var mech = In(w, () => Dm.each_cast<atom>(locate(x + 1, y, z).contents).OfType<obj_vehicle_sealed_mecha_ripley>().Single());
        w.Run(Second);
        Assert.Contains(replica.Entities, e => e.Id == mech.dm_id);
        Assert.True(In(w, () => HAS_TRAIT(mech, TRAIT_MECHA_CREATED_NORMALLY)));
        Assert.Empty(runtimes);
    }

    [MetaServerFact]
    public void A_roboticist_prints_a_ripleys_parts_builds_it_and_climbs_in()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 16711, TimeoutSteps = 24000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player p = w.Join("Roboticist");
        var me = (mob_living_carbon_human)w.MobOf(p);
        w.Run(4 * Second);
        var runtimes = new List<string>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e.ToString()); previous?.Invoke(e); };
        string Runtimes() => string.Join("\n----\n", runtimes);

        // Meta's fabricator, with nothing researched but the starter nodes and the iron and glass a Ripley's parts take in the silo
        var fab = In(w, () => Dm.each<obj_machinery_mecha_part_fabricator>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_mecha_part_fabricator))).First());
        turf outlet = In(w, () => FreeTileBy(fab));
        Do(w, () =>
        {
            Waiting.NoSleep(fab.rmat.mat_container.insert_amount_mat(60 * SHEET_MATERIAL_AMOUNT, typeof(datum_material_iron)));
            Waiting.NoSleep(fab.rmat.mat_container.insert_amount_mat(5 * SHEET_MATERIAL_AMOUNT, typeof(datum_material_glass)));
            fab.drop_direction = get_dir(fab, outlet);
            Waiting.NoSleep(me.forceMove(outlet));
            Waiting.Detach(fab.ui_interact(me));
        });
        var windows = new TguiWindows
        {
            SendAct = (window, action, parameters) => p.Session.UiAct(window, action, parameters),
            SendClose = window => p.Session.UiClose(window),
        };
        UiNode Shown()
        {
            w.Run(Second);
            windows.Sync(p.Session.Replica.UiWindows, 1280, 720, 1);
            return windows.Get(p.Session.Replica.UiWindows.Values.Single(v => v.Interface == "ExosuitFabricator").Window).Content;
        }
        foreach (string design in new[] { "ripley_chassis", "ripley_torso", "ripley_left_arm", "ripley_right_arm", "ripley_left_leg", "ripley_right_leg" })
        {
            UiNode buildNow = Shown().Walk().Single(n => n.Key == "recipe:/datum/design/" + design).Walk().Single(n => n.Key == "buildNow");
            Assert.False(buildNow.Disabled, design);
            buildNow.OnClick();
        }
        // he steps off the outlet and waits for the chassis and the five limbs
        turf beside = In(w, () => FreeTileBy(outlet));
        Do(w, () => Waiting.NoSleep(me.forceMove(beside)));
        List<obj_item_mecha_parts> Printed() => In(w, () => Dm.each<obj_item_mecha_parts>(outlet.contents).ToList());
        for (int seconds = 0; seconds < 180 && Printed().Count < 6; seconds += 5)
            w.Run(5 * Second);
        Assert.True(Printed().Count == 6, $"{Printed().Count} of 6 parts printed; runtimes: " + Runtimes());

        // each limb picked up off the floor and clicked onto the chassis
        var chassis = Printed().OfType<obj_item_mecha_parts_chassis_ripley>().Single();
        foreach (obj_item_mecha_parts limb in Printed().Where(part => part != chassis))
        {
            Click(w, p, limb);
            Assert.True(In(w, () => limb.loc == me), limb.GetType().Name + " picked up");
            Click(w, p, chassis);
        }
        Assert.Equal("ripley0", Seen(p.Session.Replica, chassis).State);

        foreach ((Type key, float? amount) in RipleyPath)
            UseOn(w, p, me, chassis, key, amount);
        UseOn(w, p, me, chassis, typeof(obj_item_weldingtool));
        Assert.True(In(w, () => QDELETED(chassis)), "the chassis became the exosuit; runtimes: " + Runtimes());
        var mech = In(w, () => Dm.each<obj_vehicle_sealed_mecha_ripley>(outlet.contents).Single());

        // hands empty, he climbs in: the radial's Climb in, his own body dropped on the exosuit
        Do(w, () => Waiting.NoSleep(me.drop_all_held_items()));
        w.Run(Second);
        Assert.True(p.Session.Drop(new DragRelease(new ClickTarget(TargetKind.Entity, p.Client.OwnEntity, 0, 0, 0, 16, 16), Entity(mech), ClickButton.Left, ClickModifiers.None, 255)));
        w.Run(4 * Second);
        Assert.Same(mech, In(w, () => me.loc));
        Assert.Equal(mech.dm_id, p.Client.OwnEntity);
        Assert.Empty(runtimes);
    }
}
