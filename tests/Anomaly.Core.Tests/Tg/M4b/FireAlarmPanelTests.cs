using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.M4b;

/// <summary>
/// DV1752: a fire alarm pulled deliberately (by hand, by a signaler on its trigger wire or by its circuit component's Set
/// input) in an area that a firelock's automatic trip has already alarmed still closes the area's other firelocks and records
/// a manual fault; tg's alarm() returns as soon as the area's fire effect is on, and still does for an EMP or damage. The same
/// 16 x 16 toy room as <see cref="FirelockTests"/>: a row of two firelocks in the doorways of a wall at x = 8, plus a lone
/// firelock out in the west half, in its own merge group, which the row's trip leaves open.
/// </summary>
public class FireAlarmPanelTests
{
    private const int Second = 20; // ticks per second

    private sealed record Room(T2Room R, obj_machinery_door_firedoor A, obj_machinery_door_firedoor B, obj_machinery_door_firedoor Lone,
        obj_machinery_firealarm Alarm, area Place);

    private static Room Build(ulong seed)
    {
        var r = new T2Room(seed);
        r.In(() =>
        {
            for (int y = 2; y < T2Room.Size; y++)
                if (y != 7 && y != 8)
                    Waiting.NoSleep(locate(8, y, 1).ChangeTurf(typeof(turf_closed_indestructible)));
        });
        var a = r.In(() => Dm.@new<obj_machinery_door_firedoor>(locate(8, 7, 1)));
        var b = r.In(() => Dm.@new<obj_machinery_door_firedoor>(locate(8, 8, 1)));
        var lone = r.In(() => Dm.@new<obj_machinery_door_firedoor>(locate(4, 12, 1)));
        var alarm = r.In(() => Dm.@new<obj_machinery_firealarm>(locate(4, 4, 1)));
        r.Step(Second);
        return new Room(r, a, b, lone, alarm, r.In(() => a.my_area));
    }

    private static bool Closed(T2Room r, obj_machinery_door_firedoor d) => r.In(() => Dm.truthy(d.density));

    // a cold block east of the row closes the row alone (FirelockTests.AColdTurfClosesTheRowAndWarmAirOpensIt)
    private static void TripTheRowOnCold(T2Room r)
    {
        r.In(() =>
        {
            for (int x = 9; x <= 11; x++)
                for (int y = 5; y <= 10; y++)
                {
                    var t = (turf_open)locate(x, y, 1);
                    t.air.temperature = 80;
                    SSair.add_to_active(t);
                }
        });
        r.Step(3 * Second);
    }

    private static void AssertManualFault(Room room)
    {
        Assert.Equal(AREA_FAULT_MANUAL, room.R.In(() => room.Place.fault_status));
        Assert.Equal(room.R.In(() => room.Alarm.name), room.R.In(() => room.Place.fault_location));
        Assert.True(room.R.In(() => Dm.truthy(room.Alarm.soundloop.is_active())), "a pulled alarm sounds itself");
        Assert.Equal(ACTIVE_POWER_USE, room.R.In(() => Dm.num(room.Alarm.use_power)));
    }

    [Fact]
    public void APullAfterAColdTripClosesTheAreasOtherFirelocks()
    {
        Room room = Build(4441);
        T2Room r = room.R;
        mob_living_carbon_human alice = r.Dummy(3, 4, name: "Alice");
        TripTheRowOnCold(r);
        Assert.True(Closed(r, room.A), "the cold closes the row");
        Assert.True(Closed(r, room.B));
        Assert.False(Closed(r, room.Lone), "the lone firelock has no cold of its own");
        Assert.True(r.In(() => Dm.truthy(room.Place.fire)), "the row's trip turns the area's fire effect on");
        Assert.Equal(AREA_FAULT_AUTOMATIC, r.In(() => room.Place.fault_status));

        r.In(() => room.Alarm.alarm()); // a trigger with no user and no deliberate source (an EMP's roll, damage): tg's early return
        r.Step(3 * Second);
        Assert.False(Closed(r, room.Lone), "such a trigger still does nothing in an alarmed area");
        Assert.Equal(AREA_FAULT_AUTOMATIC, r.In(() => room.Place.fault_status));

        r.In(() => room.Alarm.alarm(alice));
        r.Step(3 * Second);
        Assert.True(Closed(r, room.Lone), "the pull closes the firelock the trip left open");
        Assert.True(Closed(r, room.A), "and the row stays shut");
        Assert.True(Closed(r, room.B));
        AssertManualFault(room);

        // the reset is tg's: every firelock cracks open, the alarm and its sound stop and the panel goes back to idle power
        r.In(() => room.Alarm.reset(alice));
        r.Step(Second);
        Assert.False(Closed(r, room.A), "the reset cracks the row open");
        Assert.False(Closed(r, room.B));
        Assert.False(Closed(r, room.Lone));
        Assert.False(r.In(() => Dm.truthy(room.Place.fire)), "the area's fire effect is off");
        Assert.Equal(0f, r.In(() => Dm.num(room.Place.active_alarms[ALARM_FIRE])));
        Assert.False(r.In(() => Dm.truthy(room.Alarm.soundloop.is_active())));
        Assert.Equal(IDLE_POWER_USE, r.In(() => Dm.num(room.Alarm.use_power)));

        // the cold is still there: once the crack-open hold ends the row trips again on its own, and a third pull is taken
        r.Step(5 * Second);
        Assert.True(Closed(r, room.A), "the row reseals on the cold");
        Assert.True(Closed(r, room.B));
        Assert.False(Closed(r, room.Lone));
        Assert.Equal(AREA_FAULT_AUTOMATIC, r.In(() => room.Place.fault_status));
        r.In(() => room.Alarm.alarm(alice));
        r.Step(3 * Second);
        Assert.True(Closed(r, room.Lone), "a pull after the row's new trip closes the lone firelock again");
        AssertManualFault(room);
        r.AssertNoRuntimes();
    }

    // the row tripped on cold, the lone firelock still open and the fault automatic
    private static Room TrippedRoom(ulong seed)
    {
        Room room = Build(seed);
        TripTheRowOnCold(room.R);
        Assert.True(Closed(room.R, room.A), "the cold closes the row");
        Assert.False(Closed(room.R, room.Lone));
        Assert.Equal(AREA_FAULT_AUTOMATIC, room.R.In(() => room.Place.fault_status));
        return room;
    }

    [Fact]
    public void ASignalerOnTheTriggerWirePullsAfterATrip()
    {
        Room room = TrippedRoom(4443);
        T2Room r = room.R;
        var signaler = r.In(() => Dm.@new<obj_item_assembly_signaler>(locate(3, 4, 1)));
        r.In(() => Waiting.NoSleep(room.Alarm.wires.attach_assembly(room.Alarm.wires.get_color_of_wire(WIRE_FIRE_TRIGGER), signaler)));
        r.In(() => Waiting.NoSleep(room.Alarm.wires.pulse_assembly(signaler)));
        r.Step(3 * Second);
        Assert.True(Closed(r, room.Lone), "the signaler's pull closes the firelock the trip left open");
        AssertManualFault(room);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheCircuitsSetInputPullsAfterATrip()
    {
        Room room = TrippedRoom(4444);
        T2Room r = room.R;
        // the alarm's USB port makes its component when a cable plugs in; a powered circuit's trigger_component then calls
        // input_received with the port (UsbPortTests.TheFireAlarmIsPulledAndResetFromACircuit runs that whole path in a booted room)
        var component = r.In(() =>
        {
            var port = (datum_component_usb_port)room.Alarm.GetComponent(typeof(datum_component_usb_port));
            Waiting.NoSleep(port.set_circuit_components(port.circuit_component_types));
            return Dm.each<obj_item_circuit_component>(port.circuit_components).OfType<obj_item_circuit_component_firealarm>().Single();
        });
        r.In(() =>
        {
            component.alarm_trigger.set_value(COMPONENT_SIGNAL);
            component.input_received(component.alarm_trigger);
        });
        r.Step(3 * Second);
        Assert.True(Closed(r, room.Lone), "the Set input's pull closes the firelock the trip left open");
        AssertManualFault(room);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnEmpStillDoesNothingAfterATrip()
    {
        Room room = TrippedRoom(4445);
        T2Room r = room.R;
        // the two ways an EMP reaches alarm(), each taken on its own: its pulse of the trigger wire (datum/wires/emp_pulse,
        // with no user and no assembly) and its own roll in emp_act, which calls alarm() with no user. A whole emp_act is
        // random: its pulse may hit the reset wire first, after which the area is no longer alarmed and tg's pull applies.
        r.In(() => Waiting.NoSleep(room.Alarm.wires.pulse(WIRE_FIRE_TRIGGER)));
        r.In(() => room.Alarm.alarm());
        r.Step(3 * Second);
        Assert.False(Closed(r, room.Lone), "an EMP does not pull an alarmed area's alarm");
        Assert.Equal(AREA_FAULT_AUTOMATIC, r.In(() => room.Place.fault_status));
        r.AssertNoRuntimes();
    }

    // tg's own sequence, unchanged by DV1752: an EMP whose wire pulse hits the reset wire clears the area's alarm (every
    // firelock cracks open and the fire effect goes off), so its roll that follows pulls an area that is no longer alarmed
    // and closes every firelock, the lone one too, as any pull in a quiet area does.
    [Fact]
    public void AnEmpThatPulsesTheResetWireFirstPullsAQuietAreaAsTgDoes()
    {
        Room room = TrippedRoom(4446);
        T2Room r = room.R;
        r.In(() => Waiting.NoSleep(room.Alarm.wires.pulse(WIRE_FIRE_RESET)));
        Assert.False(r.In(() => Dm.truthy(room.Place.fire)), "the reset wire clears the area's fire effect");
        r.In(() => room.Alarm.alarm());
        r.Step(3 * Second);
        Assert.True(Closed(r, room.Lone), "the pull in the now quiet area closes the lone firelock");
        Assert.True(Closed(r, room.A));
        Assert.True(Closed(r, room.B));
        AssertManualFault(room);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void APullWithNoEarlierTripActsAsTgsAndASecondPullDoesNothing()
    {
        Room room = Build(4442);
        T2Room r = room.R;
        mob_living_carbon_human alice = r.Dummy(3, 4, name: "Alice");
        Assert.False(r.In(() => Dm.truthy(room.Place.fire)));

        r.In(() => room.Alarm.alarm(alice));
        r.Step(3 * Second);
        Assert.True(Closed(r, room.A), "the pull closes every firelock in the area");
        Assert.True(Closed(r, room.B));
        Assert.True(Closed(r, room.Lone));
        Assert.Equal(1f, r.In(() => Dm.num(room.Place.active_alarms[ALARM_FIRE])));
        AssertManualFault(room);

        // the fault is manual already: tg's early return stands, so a second pull leaves a cracked-open firelock open
        r.In(() => room.Lone.crack_open());
        r.Step(Second);
        Assert.False(Closed(r, room.Lone));
        r.In(() => room.Alarm.alarm(alice));
        r.Step(3 * Second);
        Assert.False(Closed(r, room.Lone), "a second pull of a manual alarm does nothing");
        r.AssertNoRuntimes();
    }
}
