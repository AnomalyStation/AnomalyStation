using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The space pirates through the real server on MetaStation. The live "Pirates" ruleset sends the Rogues' threat: the crew hears the
/// incoming subspace communication and the bridge's communications console holds the ransom with its two answers. Nobody pays: two
/// minutes later the ghosts are polled, the Rogues' ship loads in deep space with its sleepers and the crew hears the arrival. A
/// ghost wakes in the captain's sleeper as a space pirate in the EVA outfit, and the ship docks at the station's auxiliary dock,
/// where the crewman beside it opens its cargo hold terminal and sells a holochip on its pad to the pirates. A crewman loads a
/// cannon with a ball and gunpowder and lights it: the cannon fires its ball with a bang.
/// </summary>
public class PirateGameplayTests
{
    private const int Second = 20;

    private readonly ITestOutputHelper _output;

    public PirateGameplayTests(ITestOutputHelper output) => _output = output;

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

    private static bool Sees(RealHeadlessWorld.Player p, long id) => p.Session.Replica.Entities.Any(e => e.Id == id);

    [MetaServerFact]
    public void On_MetaStation_the_unpaid_rogues_arrive_and_a_ghost_wakes_as_their_captain()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19860, TimeoutSteps = 90000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player crew = w.Join("Crew");
        RealHeadlessWorld.Player volunteer = w.Join("Volunteer");
        mob_living volunteerBody = w.MobOf(volunteer);
        var crewChat = new List<string>();
        crew.Client.ServerTextReceived += t => crewChat.Add(t.Html);
        var chat = new List<string>();
        volunteer.Client.ServerTextReceived += t => chat.Add(t.Html);
        w.Run(4 * Second);
        // Meta's boot reaches code of later milestones (strict: false); from here on every runtime is kept
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        Do(w, () => volunteerBody.ghostize(Dm.FALSE));
        w.Run(Second);

        // the ruleset, as Dynamic executes it, with the Rogues picked from its pool
        var ruleset = In(w, () => Dm.@new<datum_dynamic_ruleset_midround_pirates>());
        Assert.True(Dm.truthy(In(w, () => ruleset.can_be_selected())));
        var rogues = In(w, () => Dm.each<datum_pirate_gang>(ruleset.pirate_pool).OfType<datum_pirate_gang_rogues>().Single());
        Do(w, () => ruleset.pirate_pool = Dm.list(rogues));
        Do(w, () => Waiting.Detach(ruleset.execute()));
        w.Run(3 * Second);
        Assert.Contains(crewChat, t => t.Contains("Incoming subspace communication.", StringComparison.Ordinal));
        var console = In(w, () => Dm.each<obj_machinery_computer_communications>(Dm.world).First(c => Dm.length(c.messages) > 0));
        var threat = In(w, () => Dm.each<datum_comm_message>(console.messages).Single());
        Assert.Equal("Sector protection offer", Dm.str(threat.title));
        Assert.Contains(Dm.str(rogues.ship_name), Dm.str(threat.content));

        // nobody answers: two minutes on the ghosts are polled (30 seconds), then the ship loads in deep space
        w.Run(RESPONSE_MAX_TIME / 10 * Second + 35 * Second);
        var sleeper = In(w, () => Dm.each<obj_effect_mob_spawn_ghost_role_human_pirate_captain>(Dm.world).Single());
        Assert.Equal(In(w, () => SSmapping.empty_space.z_value), sleeper.z);
        Assert.Equal(2, In(w, () => Dm.each<obj_effect_mob_spawn_ghost_role_human_pirate>(Dm.world).Count(s => s.GetType() == typeof(obj_effect_mob_spawn_ghost_role_human_pirate))));
        Assert.Contains(crewChat, t => t.Contains("Open up;", StringComparison.Ordinal));

        // a ghost wakes in the captain's sleeper as a space pirate
        mob ghost = In(w, () => Dm.each<mob_dead_observer>(Dm.world).Single(g => g.client != null && g.ckey == "volunteer"));
        Do(w, () => sleeper.create_from_ghost(ghost as mob_dead_observer));
        w.Run(3 * Second);
        var captain = In(w, () => Dm.each<mob_living_carbon_human>(Dm.world).Single(h => h.ckey == "volunteer"));
        Assert.Equal(captain.dm_id, volunteer.Session.Replica.OwnEntity);
        Assert.StartsWith("Renegade Leader ", Dm.str(captain.real_name));
        Assert.NotNull(In(w, () => captain.mind.has_antag_datum(typeof(datum_antagonist_pirate))));
        Assert.IsType<obj_item_clothing_suit_space_pirate>(captain.wear_suit);
        Assert.Contains(chat, t => t.Contains("The station refused to pay for your protection.", StringComparison.Ordinal));

        // the ship docks at the station's auxiliary dock, where the crewman beside it sees its cargo hold terminal
        var port = In(w, () => Dm.each<obj_docking_port_mobile_pirate>(SSshuttle.mobile_docking_ports).Single());
        Do(w, () => Waiting.Detach(SSshuttle.moveShuttle(port.shuttle_id, "whiteship_home", Dm.FALSE)));
        w.Run(3 * Second);
        var terminal = In(w, () => Dm.each<obj_machinery_computer_piratepad_control>(Dm.world).Single(t => t.GetType() == typeof(obj_machinery_computer_piratepad_control) && t.z == port.z)); // not the station's civilian bounty consoles
        turf dock = In(w, () => get_turf(SSshuttle.getDock("whiteship_home") as atom));
        Assert.Equal(dock.z, terminal.z);
        _output.WriteLine($"docked: the cargo hold terminal at ({terminal.x},{terminal.y},{terminal.z})");
        mob_living crewman = w.MobOf(crew);
        Do(w, () => Waiting.NoSleep(crewman.forceMove(Dm.each<turf>(range(2, terminal)).First(t => t is turf_open_floor && !Dm.truthy(t.density) && t != terminal.loc))));
        w.Run(Second);
        Assert.True(Sees(crew, terminal.dm_id), "the crewman sees the docked ship's cargo hold terminal");

        // he opens the terminal and sends the holochip on its pad: the window counts the cargo's value
        var pad = In(w, () => terminal.pad_ref?.resolve() as obj_machinery_piratepad);
        Assert.NotNull(pad);
        Do(w, () => terminal.load_holding_facility = Dm.FALSE); // no hostage here: the test does not load the holding facility
        Do(w, () => Dm.@new<obj_item_holochip>(get_turf(pad), 250));
        Do(w, () => Waiting.NoSleep(crewman.forceMove(Dm.each<turf>(orange(1, terminal)).OfType<turf_open>().OrderBy(t => t.x != terminal.x && t.y != terminal.y).First(t => !Dm.truthy(t.density) && t != pad.loc))));
        w.Run(10);
        Assert.True(crew.Session.Click(CryoGameplayTests.On(terminal), ClickButton.Left, ClickModifiers.None));
        var windows = new TguiWindows { SendAct = (window, action, parameters) => crew.Session.UiAct(window, action, parameters), SendClose = window => crew.Session.UiClose(window) };
        TguiWindow cargo = null;
        for (int t = 0; t < 2 * Second && cargo == null; t++)
        {
            w.Run(1);
            windows.Sync(crew.Session.Replica.UiWindows, 1280, 720, 1);
            cargo = windows.Open.FirstOrDefault(x => x.Interface == "CargoHoldTerminal");
        }
        Assert.NotNull(cargo);
        Assert.Contains("0 credits", cargo.Content.AllText());
        Assert.Contains("Online", cargo.Content.AllText());
        cargo.Context.Act("send");
        float warmup = In(w, () => terminal.warmup_time); // deciseconds
        w.Run((int)(warmup / 10 * Second) + 2 * Second);
        Assert.Equal(250f, In(w, () => terminal.points));
        windows.Sync(crew.Session.Replica.UiWindows, 1280, 720, 1);
        cargo = windows.Open.First(x => x.Interface == "CargoHoldTerminal");
        Assert.Contains("250 credits", cargo.Content.AllText());
        Assert.Contains("Sold: ", cargo.Content.AllText());

        Assert.Empty(runtimes);
    }

    [MetaServerFact]
    public void On_MetaStation_a_crewman_loads_and_lights_a_cannon_and_it_fires()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19861, TimeoutSteps = 40000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder(), noInterest: true), strict: false);
        RealHeadlessWorld.Player gunner = w.Join("Gunner");
        var me = (mob_living_carbon_human)w.MobOf(gunner);
        var heard = new List<SoundEvent>();
        gunner.Session.Replica.SoundsReceived += e => heard.AddRange(e);
        w.Run(4 * Second);
        var runtimes = new List<Exception>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e); previous?.Invoke(e); };

        // a cannon on the floor beside him, its muzzle to the east
        var cannon = In(w, () =>
        {
            turf here = get_turf(me);
            turf_open spot = Dm.each<turf>(orange(1, me)).OfType<turf_open>().OrderBy(t => t.x != me.x && t.y != me.y).First(t => !Dm.truthy(t.density) && !Dm.each<atom_movable>(t).Any(a => Dm.truthy(a.density)));
            var c = Dm.@new<obj_structure_cannon>(spot);
            Waiting.NoSleep(c.setDir(Dm.EAST));
            return c;
        });
        w.Run(10);

        void UseOnCannon(obj_item item)
        {
            Do(w, () => Waiting.NoSleep(me.put_in_active_hand(item, forced: Dm.TRUE)));
            w.Run(2);
            Assert.True(gunner.Session.Click(CryoGameplayTests.On(cannon), ClickButton.Left, ClickModifiers.None));
            w.Run(Second); // past the click cooldown of the use
        }

        UseOnCannon(In(w, () => Dm.@new<obj_item_stack_cannonball>(get_turf(me))));
        Assert.NotNull(In(w, () => cannon.loaded_cannonball));
        UseOnCannon(In(w, () =>
        {
            var keg = Dm.@new<obj_item_reagent_containers_cup_beaker>(get_turf(me));
            Waiting.NoSleep(((datum_reagents)keg.reagents).add_reagent(typeof(datum_reagent_gunpowder), 15));
            return keg;
        }));
        Do(w, () => qdel(me.get_active_held_item()));
        UseOnCannon(In(w, () =>
        {
            var lighter = Dm.@new<obj_item_lighter>(get_turf(me));
            lighter.set_lit(Dm.TRUE);
            return lighter;
        }));
        Assert.True(Dm.truthy(In(w, () => cannon.charge_ignited)));
        w.Run(2 * Second);
        Assert.Null(In(w, () => cannon.loaded_cannonball));
        Assert.Contains(heard, e => e.File == "sound/items/weapons/gun/general/cannon.ogg");
        Assert.Empty(runtimes);
    }
}
