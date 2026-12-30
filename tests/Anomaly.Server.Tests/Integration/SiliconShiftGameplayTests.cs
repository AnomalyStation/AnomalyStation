using Anomaly.Client.Shared;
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
using static Anomaly.Server.Tests.Integration.ServiceShiftGameplayTests;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The silicons' shift on MetaStation through the real server with the lobby and the open jobs: Alice late-joins as the AI or a
/// cyborg and plays the job's tg work loop for Bob, an assistant: the AI watches a door through the cameras and opens it from its
/// airlock window; the cyborg picks its model and skin from the module button's radials and uses one of the model's tools on Bob.
/// </summary>
public class SiliconShiftGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private sealed record Silicons(RealHeadlessWorld W, RealHeadlessWorld.Player Alice, mob_living_silicon Silicon,
        mob_living_carbon_human Customer, List<string> Texts);

    // A round started with two late-joiners: the silicon job under test (tg's late join menu) and an assistant.
    private static Silicons Shift(ulong seed, string job)
    {
        RealHeadlessWorld w = HeadsGameplayTests.Round(seed);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        var texts = new List<string>();
        alice.Client.ServerTextReceived += t => texts.Add(t.Html ?? "");
        alice.Session.DevCommand("startnow");
        w.Run(5 * Second);
        TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
        HeadsGameplayTests.Window(windows, alice.Session.Replica, Limits.LobbyUiInterface).Context.Act("join", ("ctrlClick", false));
        w.Run(Second / 2);
        TguiWindow menu = HeadsGameplayTests.Window(windows, alice.Session.Replica, "JobSelection");
        Assert.NotNull(menu);
        menu.Context.Act("select_job", ("job", job));
        w.Run(2 * Second);
        var silicon = Assert.IsAssignableFrom<mob_living_silicon>(HeadsGameplayTests.MobOf(w, alice));
        Assert.Equal(job, In(w, () => Dm.str(silicon.mind.assigned_role.title)));
        return new Silicons(w, alice, silicon, HeadsGameplayTests.LateJoin(w, bob, JOB_ASSISTANT), texts);
    }

    private static ClickTarget OnScreen(long id) => new(TargetKind.Screen, id, 0, 0, 0, 16, 16);

    [MetaServerFact]
    public void The_AI_watches_a_door_through_the_cameras_and_opens_it_for_an_assistant_from_its_airlock_window()
    {
        Silicons s = Shift(19440, JOB_AI);
        using RealHeadlessWorld w = s.W;
        var (alice, customer) = (s.Alice, s.Customer);
        var ai = Assert.IsType<mob_living_silicon_ai>(s.Silicon);
        int bootRuntimes = w.World.RuntimeErrorCount;

        // a powered station airlock Bob's ID does not open, that a camera sees and the AI controls
        var door = In(w, () => Dm.each<obj_machinery_door_airlock>()
            .Where(d => Dm.truthy(is_station_level(d.z)) && Dm.truthy(d.density) && !Dm.truthy(d.locked) && Dm.truthy(d.hasPower())
                && Dm.truthy(d.canAIControl(ai)) && !Dm.truthy(Waiting.NoSleep(d.allowed__proc(customer)))
                && Dm.truthy(SScameras.is_visible_by_cameras(get_turf(d))) && Beside(d) != null)
            .OrderBy(d => d.dm_id).First());
        turf doorway = In(w, () => (turf)door.loc);
        output.WriteLine("the door: " + In(w, () => $"{door.name} at {door.x},{door.y},{door.z}"));

        // Bob walks into it and is refused
        StepOnto(w, customer, doorway);
        Assert.NotSame(doorway, In(w, () => customer.loc));

        // the AI's eye goes to the door: the client sees it, clear of the camera static
        Do(w, () => ai.eyeobj.setLoc(doorway));
        w.Run(2 * Second);
        Assert.Contains(alice.Session.Replica.Entities, e => e.Id == door.dm_id);
        Assert.False(alice.Session.Replica.IsObscured((int)door.x, (int)door.y, (int)door.z), "the door is in the camera static");

        // a click opens tg's airlock window; its open button opens the door
        Click(w, alice, door);
        Assert.NotNull(Window(w, alice, "AiAirlock"));
        Act(w, alice, "AiAirlock", "open-close");
        w.Run(Second);
        Assert.False(In(w, () => Dm.truthy(door.density)), "the AI's window opens the door");

        // Bob walks through
        StepOnto(w, customer, doorway);
        Assert.Same(doorway, In(w, () => customer.loc));
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }

    [MetaServerFact]
    public void A_cyborg_picks_the_medical_model_from_its_module_button_and_scans_a_hurt_assistant_with_its_health_analyzer()
    {
        Silicons s = Shift(19441, JOB_CYBORG);
        using RealHeadlessWorld w = s.W;
        var (alice, customer) = (s.Alice, s.Customer);
        var borg = Assert.IsType<mob_living_silicon_robot>(s.Silicon);
        int bootRuntimes = w.World.RuntimeErrorCount;
        Assert.Equal(typeof(obj_item_robot_model), In(w, () => borg.model.GetType()));

        // the module button of a cyborg with no model: tg's pick_model radial, the medical model picked
        long moduleButton = In(w, () => Dm.each<atom_movable_screen_robot_module>(borg.client.screen).Single().dm_id);
        Assert.True(alice.Session.Click(OnScreen(moduleButton), ClickButton.Left, ClickModifiers.None));
        w.Run(Second / 2);
        RadialMenuMessage menu = alice.Session.Replica.TopRadial;
        Assert.NotNull(menu);
        int slice = menu.Elements.FindIndex(e => e.Name == "Medical");
        Assert.True(slice >= 0, "no medical model: " + string.Join(", ", menu.Elements.Select(e => e.Name)));
        Assert.True(alice.Session.RadialPick(menu.MenuId, slice + 1));
        w.Run(Second / 2);
        // the medical model's skins: tg's second radial (be_transformed_to), the first skin picked
        RadialMenuMessage skins = alice.Session.Replica.TopRadial;
        Assert.True(skins != null && skins.MenuId != menu.MenuId, "no skin radial");
        output.WriteLine("skins: " + string.Join(", ", skins.Elements.Select(e => e.Name)));
        Assert.True(alice.Session.RadialPick(skins.MenuId, 1));
        w.Run(5 * Second); // the model's transform animation (do_transform_delay)
        Assert.IsType<obj_item_robot_model_medical>(In(w, () => borg.model));

        // the module button now opens the module storage; a click on the health analyzer holds it
        moduleButton = In(w, () => Dm.each<atom_movable_screen_robot_module>(borg.client.screen).Single().dm_id);
        Assert.True(alice.Session.Click(OnScreen(moduleButton), ClickButton.Left, ClickModifiers.None));
        w.Run(Second / 2);
        var analyzer = In(w, () => Dm.each<obj_item_healthanalyzer>(borg.model.modules).Single());
        Assert.True(alice.Session.Click(OnScreen(analyzer.dm_id), ClickButton.Left, ClickModifiers.None));
        w.Run(Second / 2);
        // the HUD's module slot that shows it, clicked, makes it the active module
        long slot = In(w, () => Dm.each<atom_movable_screen_robot_module_slot>(borg.client.screen).Single(m => Dm.@in(analyzer, m.vis_contents)).dm_id);
        Assert.True(alice.Session.Click(OnScreen(slot), ClickButton.Left, ClickModifiers.None));
        w.Run(Second / 2);
        Assert.Same(analyzer, In(w, () => borg.get_active_held_item()));

        // Bob, hurt, scanned: the analyzer's report in Alice's chat
        Do(w, () =>
        {
            Put(borg, Dm.each<turf>(orange(1, customer)).First(t => (t.x == customer.x || t.y == customer.y) && Clear(t) && Dm.truthy(Waiting.NoSleep(customer.Adjacent(t))))); // (aslant he is out of its reach)
            Waiting.NoSleep(customer.take_bodypart_damage(20));
        });
        w.Run(Second / 2);
        s.Texts.Clear();
        Click(w, alice, customer, Second);
        output.WriteLine("Alice: " + string.Join(" | ", s.Texts.TakeLast(2)));
        Assert.Contains(s.Texts, t => t.Contains("% healthy", StringComparison.Ordinal) && t.Contains("Brute", StringComparison.Ordinal));
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }
}
