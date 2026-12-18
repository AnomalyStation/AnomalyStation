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
/// The departments' tools through the real server: a doctor right-clicks a seated patient's leg with tg's reflex hammer
/// (reflex_hammer.dm, kneejerk.dm) and both read the tap and the kick; a security officer slaps a pipe onto a rifle stock
/// (guncrafting.dm's slapcraft) and, after tg's 10 s craft, holds the parts' smoothbore disabler.
/// </summary>
public class DepartmentToolsGameplayTests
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

    // The job's outfit in place of the joined player's clothes, the hands empty and one item in the active hand
    private static T Dress<T>(RealHeadlessWorld w, mob_living_carbon_human me, datum_outfit outfit) where T : obj_item => In(w, () =>
    {
        foreach (obj_item worn in Dm.each<obj_item>(me.get_equipped_items(INCLUDE_POCKETS)))
            qdel(worn);
        Waiting.NoSleep(me.equip_outfit_and_loadout(outfit));
        Waiting.NoSleep(me.drop_all_held_items());
        T item = Dm.@new<T>(me.loc);
        Assert.True(Dm.truthy(Waiting.NoSleep(me.put_in_active_hand(item))));
        return item;
    });

    [Fact]
    public void A_doctor_taps_a_seated_patients_knee_with_the_reflex_hammer()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19306, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        var doctor = (mob_living_carbon_human)w.MobOf(alice);
        var patient = (mob_living_carbon_human)w.MobOf(bob);
        Dress<obj_item_reflexhammer>(w, doctor, In(w, () => Dm.@new<datum_outfit_job_doctor>()));
        Do(w, () =>
        {
            var seat = get_step(doctor, Dm.EAST);
            Waiting.NoSleep(patient.forceMove(seat));
            var chair = Dm.@new<obj_structure_chair>(seat);
            Waiting.NoSleep(chair.buckle_mob(patient, force: Dm.TRUE));
        });
        var heardByDoctor = new List<string>();
        var heardByPatient = new List<string>();
        alice.Client.ServerTextReceived += t => heardByDoctor.Add(t.Html ?? "");
        bob.Client.ServerTextReceived += t => heardByPatient.Add(t.Html ?? "");
        w.Run(Second);
        float brute = In(w, () => Dm.num(patient.get_brute_loss()));
        int runtimes = w.World.RuntimeErrorCount;

        // the doctor looks at the patient's left leg and right-clicks it
        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Entity, patient.dm_id, 0, 0, 0, 16, 6, AimZone.LeftLeg), ClickButton.Right, ClickModifiers.None));
        w.Run(Second);

        Assert.Equal(BODY_ZONE_L_LEG, In(w, () => doctor.zone_selected));
        Assert.Contains(heardByDoctor, t => t.Contains("gently taps", StringComparison.Ordinal));
        Assert.Contains(heardByDoctor, t => t.Contains("leg kicks out sharply", StringComparison.Ordinal));
        Assert.Contains(heardByPatient, t => t.Contains("taps your knee with the reflex hammer", StringComparison.Ordinal));
        Assert.Equal(brute, In(w, () => Dm.num(patient.get_brute_loss())));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }

    [Fact]
    public void An_officer_slaps_a_pipe_onto_a_rifle_stock_and_crafts_a_smoothbore_disabler()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19307, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var officer = (mob_living_carbon_human)w.MobOf(alice);
        var pipe = Dress<obj_item_pipe_quaternary>(w, officer, In(w, () => Dm.@new<datum_outfit_job_security>()));
        // the stock ahead of the officer, the recipe's other parts and tools under the officer's feet
        var stock = In(w, () =>
        {
            Dm.@new<obj_item_stack_cable_coil>(officer.loc, 5f);
            Dm.@new<obj_item_stock_parts_micro_laser>(officer.loc);
            Dm.@new<obj_item_stock_parts_power_store_cell>(officer.loc);
            Dm.@new<obj_item_assembly_mousetrap>(officer.loc);
            Dm.@new<obj_item_screwdriver>(officer.loc);
            Dm.@new<obj_item_wrench>(officer.loc);
            return Dm.@new<obj_item_weaponcrafting_stock>(get_step(officer, Dm.EAST));
        });
        w.Run(Second);
        int runtimes = w.World.RuntimeErrorCount;

        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Entity, stock.dm_id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(11 * Second);

        var guns = In(w, () => Dm.each_cast<atom>(range(1, officer)).OfType<obj_item_gun_energy_disabler_smoothbore>().ToList());
        Assert.Single(guns);
        Assert.True(In(w, () => QDELETED(stock) && QDELETED(pipe)), "the stock and the pipe went into the gun");
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }
}
