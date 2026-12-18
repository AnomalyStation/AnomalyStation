using System.Text.Json;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.Boot;
using Anomaly.Core.Tests.Tg.M1Client.P1;
using Anomaly.Core.Tests.Tg.M3Maps.P2;
using Anomaly.Core.Tg;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Offstation;

/// <summary>
/// Hilbert's hotel on MetaStation: a player who uses the sphere is asked for a room number and arrives in a new room of the hotel; the
/// sphere stays behind. Leaving through the room's door (the player confirms) puts them back at the sphere and stores the room with
/// everything in it; the same number again brings the room back with its contents where they were.
/// </summary>
public class HilbertsHotelMetaTests
{
    private readonly ITestOutputHelper _output;

    public HilbertsHotelMetaTests(ITestOutputHelper output) => _output = output;

    [MetaFact]
    public void A_sphere_makes_a_room_and_the_room_is_stored_when_the_last_guest_leaves_and_comes_back_with_its_contents()
    {
        World world = MetaMaps.Boot(out TgTestWorld.Log log, 20973);
        int bootRuntimes = log.Runtimes.Count;
        var commands = new Queue<Action>();
        mob_living_carbon_human bob;
        obj_item_hilbertshotel sphere;
        using (world.Enter())
        {
            ClientSeam.SetHost(world, new RecordingHost());
            world.AddPhase("test player commands", _ =>
            {
                while (commands.Count > 0)
                    commands.Dequeue()();
            });
            turf spot = StandingSpot();
            bob = Dm.@new<mob_living_carbon_human>(spot);
            sphere = Dm.@new<obj_item_hilbertshotel>(spot);
        }
        commands.Enqueue(() =>
        {
            ClientSeam.KeyMob(bob, "Bob");
            ClientSeam.Connect("Bob");
        });
        world.Step(2);
        Assert.NotNull(bob.client);
        using (world.Enter())
        {
            if (bob.mind == null)
                Waiting.NoSleep(Dm.@new<datum_mind>("Bob").transfer_to(bob));
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_hands(sphere))));
            Assert.NotNull(sphere.hotelRoomTemp); // the sphere preloaded its room maps
            Assert.NotEqual(0f, sphere.hotelRoomTemp.width);
        }
        object start = Held(world, () => bob.loc);

        // using the sphere asks for a room number, and the number takes the player into a new room
        Answer(world, bob, commands, () => Waiting.Detach(sphere.attack_self(bob)), "NumberInputModal", "submit", ("entry", 5));
        area_misc_hilbertshotel room = Held(world, () => get_area(bob) as area_misc_hilbertshotel);
        Assert.True(room != null, Diag(world, log, bootRuntimes, bob, sphere));
        Assert.Equal("Hilbert's Hotel Room 5", Held(world, () => room.name));
        Assert.Equal(5f, Held(world, () => room.roomnumber));
        Assert.Same(sphere, Held(world, () => room.parentSphere));
        Assert.NotNull(Held(world, () => GLOB.hhStorageTurf));
        Assert.True(Held(world, () => sphere.activeRooms.len) == 1f);
        Assert.Equal(start, Held(world, () => sphere.loc)); // dropped where the player stood
        var door = Held(world, () => Dm.each<turf_closed_indestructible_hoteldoor>(Dm.world).First(d => d.parentSphere == sphere));
        Assert.Contains("Room 5", Held(world, () => Dm.str(door.desc)));

        // something left in the room
        var crowbar = Held(world, () =>
        {
            var c = Dm.@new<obj_item_crowbar>(bob.loc);
            return c;
        });
        float crowbarX = Held(world, () => crowbar.x), crowbarY = Held(world, () => crowbar.y);
        float crowbarOffsetX = crowbarX - Held(world, () => ((turf)Dm.each<turf>(room.reservation.reserved_turfs).First()).x);

        // the door asks before it lets the player out
        Answer(world, bob, commands, () => Waiting.Detach(door.attack_hand(bob)), "AlertModal", "choose", ("choice", "Leave"));
        Assert.Equal(start, Held(world, () => bob.loc));
        // the last guest is out: the room is stored with its contents, out of the world
        Assert.Equal(0f, Held(world, () => sphere.activeRooms.len));
        Assert.NotNull(Held(world, () => sphere.storedRooms["5"]));
        Assert.IsType<obj_item_abstracthotelstorage>(Held(world, () => crowbar.loc));
        Assert.Null(Held(world, () => room.reservation));

        // the same number again: the room comes back and the crowbar lies where it was
        Held(world, () => Waiting.NoSleep(bob.put_in_hands(sphere)));
        Answer(world, bob, commands, () => Waiting.Detach(sphere.attack_self(bob)), "NumberInputModal", "submit", ("entry", 5));
        Assert.Equal(1f, Held(world, () => sphere.activeRooms.len));
        Assert.Null(Held(world, () => sphere.storedRooms["5"]));
        var back = Held(world, () => get_area(bob) as area_misc_hilbertshotel);
        Assert.NotNull(back);
        Assert.Equal("Hilbert's Hotel Room 5", Held(world, () => back.name));
        Assert.Equal(crowbarOffsetX, Held(world, () => crowbar.x - ((turf)Dm.each<turf>(back.reservation.reserved_turfs).First()).x));

        using (world.Enter())
        {
            foreach (Exception e in log.Runtimes.Skip(bootRuntimes))
                _output.WriteLine($"runtime: {e.GetType().Name}: {e.Message} {e.StackTrace}");
            Assert.True(log.Runtimes.Count == bootRuntimes, string.Join("\n", log.Runtimes.Skip(bootRuntimes)));
        }
    }

    private static string Diag(World world, TgTestWorld.Log log, int bootRuntimes, mob bob, obj_item_hilbertshotel sphere)
    {
        using (world.Enter())
            return $"room {(sphere.activeRooms["5"] is datum_turf_reservation rr ? $"{((turf)rr.bottom_left_turfs[1]).x},{((turf)rr.bottom_left_turfs[1]).y},{((turf)rr.bottom_left_turfs[1]).z} size {rr.width}x{rr.height} turf {locate(((turf)rr.bottom_left_turfs[1]).x + 2, ((turf)rr.bottom_left_turfs[1]).y + 8, ((turf)rr.bottom_left_turfs[1]).z)}" : "none")} maxz {Dm.world.maxz} bob at {bob.x},{bob.y},{bob.z} in {get_area(bob)?.GetType().Name}; active {sphere.activeRooms.len}; storage {GLOB.hhStorageTurf}; runtimes: "
                + string.Join("\n", log.Runtimes.Skip(bootRuntimes).Select(e => e.GetType().Name + ": " + e.Message + e.StackTrace));
    }

    private static T Held<T>(World world, Func<T> read)
    {
        using (world.Enter())
            return read();
    }

    /// <summary>A floor tile of the station (the first open plain one with nothing on it).</summary>
    private static turf StandingSpot()
    {
        for (float y = 100; y < 160; y++)
        {
            for (float x = 100; x < 160; x++)
            {
                var t = locate(x, y, 1) as turf;
                if (t is turf_open_floor && !Dm.truthy(t.density) && t.contents.len == 0)
                    return t;
            }
        }
        throw new InvalidOperationException("no empty floor tile");
    }

    /// <summary>Runs <paramref name="start"/>, which opens a tgui window of <paramref name="iface"/> for <paramref name="who"/>, and answers it with <paramref name="action"/>.</summary>
    private static void Answer(World world, mob who, Queue<Action> commands, Action start, string iface, string action, params (string Key, object Value)[] args)
    {
        using (world.Enter())
        {
            who.client.dm_tgui_output.Clear();
            start();
        }
        for (int i = 0; i < 12; i++)
            world.Step();
        List<TguiOutput> outputs;
        using (world.Enter())
        {
            outputs = who.client.dm_tgui_output.ToList();
            who.client.dm_tgui_output.Clear();
        }
        string window = null;
        foreach (TguiOutput o in outputs)
        {
            if (o.Kind != TguiOutputKind.Message)
                continue;
            using JsonDocument doc = JsonDocument.Parse(o.Json);
            if (doc.RootElement.GetProperty("type").GetString() == "update"
                && doc.RootElement.GetProperty("payload").GetProperty("config").GetProperty("interface").GetProperty("name").GetString() == iface)
                window = o.WindowId;
        }
        Assert.NotNull(window);
        commands.Enqueue(() =>
        {
            DmList payload = Dm.list();
            foreach ((string key, object value) in args)
                payload[key] = value;
            ClientSeam.TguiMessage(who.client, window, "act/" + action, payload);
        });
        for (int i = 0; i < 40; i++)
            world.Step();
    }
}
