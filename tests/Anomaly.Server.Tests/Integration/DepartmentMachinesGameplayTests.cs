using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The department machines through the real server: an atmospheric technician saves a bluespace gas receiver to his
/// multitool, links a bluespace scrubber to it, switches the receiver on with an alt-click and the scrubber's plasma moves
/// into it (bluespace_scrubber.dm); a cook's dish drive beams the plates off the table beside it, sends the shard on into
/// the disposal bin, and hands a plate back at a click (dish_drive.dm).
/// </summary>
public class DepartmentMachinesGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Do(RealHeadlessWorld w, Action f)
    {
        using (w.World.Enter())
            f();
    }

    private static ClickTarget On(atom a) => new(TargetKind.Entity, a.dm_id, 0, 0, 0, 16, 16);

    // The job's outfit in place of the joined player's clothes, the hands empty and one item (or none) in the active hand
    private static T Dress<T>(RealHeadlessWorld w, mob_living_carbon_human me, datum_outfit outfit) where T : obj_item => In(w, () =>
    {
        foreach (obj_item worn in Dm.each<obj_item>(me.get_equipped_items(INCLUDE_POCKETS)))
            qdel(worn);
        Waiting.NoSleep(me.equip_outfit_and_loadout(outfit));
        Waiting.NoSleep(me.drop_all_held_items());
        if (typeof(T) == typeof(obj_item))
            return null;
        T item = Dm.@new<T>(me.loc);
        Assert.True(Dm.truthy(Waiting.NoSleep(me.put_in_active_hand(item))));
        return item;
    });

    [Fact]
    public void An_atmos_tech_links_a_bluespace_scrubber_to_a_receiver_with_a_multitool_and_the_gas_moves()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19336, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var tech = (mob_living_carbon_human)w.MobOf(alice);
        var tool = Dress<obj_item_multitool>(w, tech, In(w, () => Dm.@new<datum_outfit_job_atmos>()));
        var (scrubber, receiver) = In(w, () =>
        {
            var s = Dm.@new<obj_machinery_portable_atmospherics_scrubber_bluespace>(get_step(tech, Dm.EAST));
            var g = Dm.@new<obj_machinery_portable_atmospherics_gas_receiver>(get_step(tech, Dm.WEST));
            s.air_contents.adjust_gas(typeof(datum_gas_plasma), 20);
            s.air_contents.temperature = T20C;
            return (s, g);
        });
        var heard = new List<string>();
        alice.Client.ServerTextReceived += t => heard.Add(t.Html ?? "");
        w.Run(Second);
        int runtimes = w.World.RuntimeErrorCount;

        // the receiver into the buffer, then the scrubber linked to it
        Assert.True(alice.Session.Click(On(receiver), ClickButton.Left, ClickModifiers.None));
        w.Run(Second);
        Assert.Same(receiver, In(w, () => tool.buffer));
        Assert.True(alice.Session.Click(On(scrubber), ClickButton.Left, ClickModifiers.None));
        w.Run(Second);
        Assert.Same(receiver, In(w, () => scrubber.target));
        Assert.Contains(heard, t => t.Contains("You successfully link", StringComparison.Ordinal));

        // an alt-click switches the receiver on; the plasma comes over through bluespace
        Assert.True(alice.Session.Click(On(receiver), ClickButton.Left, ClickModifiers.Alt));
        w.Run(5 * Second);
        Assert.Equal(1f, In(w, () => receiver.on));
        Assert.Equal("bluespace_gas_receiver_1", In(w, () => Dm.str(receiver.icon_state)));
        Assert.True(In(w, () => Dm.num(receiver.air_contents.moles[typeof(datum_gas_plasma)])) > 19, "the plasma reached the receiver");
        Assert.True(In(w, () => Dm.num(scrubber.air_contents.moles[typeof(datum_gas_plasma)])) < 1, "and left the scrubber");
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void A_cooks_dish_drive_empties_the_table_and_hands_a_plate_back()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19337, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var cook = (mob_living_carbon_human)w.MobOf(alice);
        Dress<obj_item>(w, cook, In(w, () => Dm.@new<datum_outfit_job_cook>()));
        // the drive ahead of the cook, a table with two plates and a shard beside the drive, the disposal bin behind the cook
        var (drive, bin, table, plates, shard) = In(w, () =>
        {
            turf ahead = get_step(cook, Dm.NORTH) as turf;
            var d = Dm.@new<obj_machinery_dish_drive>(ahead);
            turf side = get_step(ahead, Dm.EAST) as turf;
            var t = Dm.@new<obj_structure_table>(side);
            var p = new List<obj_item_plate> { Dm.@new<obj_item_plate>(side), Dm.@new<obj_item_plate>(side) };
            var s = Dm.@new<obj_item_shard>(side);
            var b = Dm.@new<obj_machinery_disposal_bin>(get_step(cook, Dm.SOUTH));
            return (d, b, t, p, s);
        });
        var heard = new List<string>();
        alice.Client.ServerTextReceived += t => heard.Add(t.Html ?? "");
        int runtimes = w.World.RuntimeErrorCount;
        w.Run(5 * Second);

        Assert.All(plates, p => Assert.Same(drive, In(w, () => p.loc)));
        Assert.Same(bin, In(w, () => shard.loc)); // the shard is trash: beamed on into the bin
        Assert.Empty(In(w, () => Dm.each<obj_item>(table.loc).ToList()));
        Assert.Contains(heard, t => t.Contains("beams up", StringComparison.Ordinal));

        // a click with an empty hand takes a plate out
        Assert.True(alice.Session.Click(On(drive), ClickButton.Left, ClickModifiers.None));
        w.Run(Second);
        Assert.Contains(In(w, () => Dm.each<obj_item>(cook.held_items).ToList()), held => held is obj_item_plate);
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }
}
