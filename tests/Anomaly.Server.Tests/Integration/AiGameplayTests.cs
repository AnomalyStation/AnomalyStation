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
/// Silicons SI4 (D326) through the real server on MetaStation with a headless client: Alice is made the AI; her client gets the AI's
/// command verbs (Show Laws among the ones tg grants at run time) and the camera static around her eye, its chunk masks the server's
/// obscured tiles; she runs Toggle Floor Bolts from the verb list; she moves her eye to a holopad a camera sees and right-clicks it, and
/// her hologram stands on the pad in her view; in multicamera mode the add-camera button opens a camera window whose view area reaches
/// her client.
/// </summary>
public class AiGameplayTests(ITestOutputHelper output)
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

    [MetaServerFact]
    public void Alice_the_AI_gets_her_verbs_static_hologram_and_camera_window()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 78, TimeoutSteps = 20000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var chat = new List<string>();
        alice.Client.ServerTextReceived += t => chat.Add(t.ToString());
        w.Run(4 * Second);
        var runtimes = new List<string>();
        Action<Exception> previous = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { runtimes.Add(e.ToString()); previous?.Invoke(e); };
        string Runtimes() => string.Join("\n----\n", runtimes);

        // tg's admin Make AI: the AI chamber's core
        var human = (mob_living_carbon_human)w.MobOf(alice);
        Do(w, () => Waiting.Detach(human.AIize(human.client)));
        w.Run(4 * Second);
        var ai = w.MobOf(alice) as mob_living_silicon_ai;
        Assert.True(ai != null, "Alice is the AI; runtimes: " + Runtimes());
        output.WriteLine("the AI at " + In(w, () => $"{ai.x},{ai.y},{ai.z}"));

        // the stat panel's AI Commands: the type's verbs and the ones Initialize grants
        IReadOnlyList<VerbEntry> verbs = alice.Session.Replica.Verbs;
        output.WriteLine(string.Join(", ", verbs.Select(v => v.Category + "/" + v.Name)));
        Assert.Contains(verbs, v => v.Category == "AI Commands" && v.Name == "Show Laws");
        Assert.Contains(verbs, v => v.Category == "AI Commands" && v.Name == "Jump To Network");
        VerbEntry bolts = verbs.Single(v => v.Name == "Toggle Floor Bolts");
        float anchored = In(w, () => ai.is_anchored);
        alice.Session.RunVerb(bolts.Path);
        w.Run(Second);
        Assert.True(anchored != In(w, () => ai.is_anchored), "the bolts; chat: " + string.Join(" | ", chat.TakeLast(5)) + "; err: " + w.Err + "; runtimes: " + Runtimes());

        // the camera static: the replica's masks are the eye's chunks' obscured tiles
        Assert.NotEmpty(alice.Session.Replica.StaticChunks);
        Do(w, () =>
        {
            int checkedTiles = 0;
            foreach (datum_camerachunk chunk in Dm.each<datum_camerachunk>(ai.eyeobj.visibleCameraChunks))
            {
                foreach (turf t in Dm.each<turf>(chunk.turfs))
                {
                    Assert.Equal(Dm.@in(t, chunk.obscuredTurfs), alice.Session.Replica.IsObscured((int)t.x, (int)t.y, (int)t.z));
                    checkedTiles++;
                }
            }
            Assert.True(checkedTiles > 0);
        });

        // a holopad a camera sees: the eye goes there, a right click projects the hologram
        var pad = In(w, () => Dm.each<obj_machinery_holopad>(obj_machinery_holopad.holopads)
            .Where(p => p is not obj_machinery_holopad_secure && p.z == ai.z && !Dm.truthy(p.machine_stat) && SScameras.is_visible_by_cameras(get_turf(p)))
            .OrderBy(p => Math.Abs(p.x - ai.x) + Math.Abs(p.y - ai.y)).First());
        output.WriteLine("the holopad at " + In(w, () => $"{pad.x},{pad.y},{pad.z}"));
        Do(w, () => ai.eyeobj.setLoc(get_turf(pad)));
        w.Run(2 * Second);
        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Entity, pad.dm_id, 0, 0, 0, 16, 16), ClickButton.Right, ClickModifiers.None));
        w.Run(2 * Second);
        var holo = In(w, () => pad.masters?[ai] as obj_effect_overlay_holo_pad_hologram);
        Assert.True(holo != null, "the right click projects Alice's hologram; runtimes: " + Runtimes());
        Assert.Same(In(w, () => get_turf(pad)), In(w, () => holo.loc));
        Assert.Contains(alice.Session.Replica.Entities, e => e.Id == holo.dm_id);

        // the multicamera button: a camera window, its view area on her client
        long button = In(w, () => Dm.each<atom_movable_screen_ai_multicam>(ai.client.screen).Single().dm_id);
        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Screen, button, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(2 * Second);
        Assert.True(In(w, () => Dm.truthy(ai.multicam_on)), "multicam mode; runtimes: " + Runtimes());
        // the add-camera button drops a new window (the mode itself shows the ones there are)
        long add = In(w, () => Dm.each<atom_movable_screen_ai_add_multicam>(ai.client.screen).Single().dm_id);
        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Screen, add, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(2 * Second);
        Assert.Contains(alice.Session.Replica.ViewAreas, a => a.ScreenId != 0);
        CheckLens(w, alice, ai);
        Assert.True(runtimes.Count == 0, Runtimes());
    }

    private static void CheckLens(RealHeadlessWorld w, RealHeadlessWorld.Player alice, mob_living_silicon_ai ai)
    {
        var replica = alice.Session.Replica;
        UiWindowState Window(string name) => replica.UiWindows.Values.Single(v => v.Interface == name);
        void Submit(string label)
        {
            Assert.True(alice.Session.UiAct(Window("ListInputWindow").Window, "submit", UiValue.ObjectOf(("entry", UiValue.Of(label)))));
            w.Run(Second);
        }
        void ListCameras()
        {
            long id = In(w, () => Dm.each<atom_movable_screen_ai_camera_list>(ai.client.screen).Single().dm_id);
            Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Screen, id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
        }

        var secondary = replica.ViewAreas.First(a => a.ScreenId != 0);
        var first = In(w, () =>
        {
            var choices = SScameras.get_available_camera_by_tag_list(ai.network);
            return Dm.each(choices).Select(tag => choices[tag] as obj_machinery_camera)
                .First(c => c != null && c.z == ai.z && c.loc is turf && Dm.truthy(c.internal_light)
                    && Dm.truthy(c.can_use()) && SScameras.is_visible_by_cameras(c));
        });
        void Enter()
        {
            ListCameras();
            Submit("Look through a camera…");
            Submit(In(w, () => Dm.str(first.c_tag)));
            Assert.Same(first, ai.LensCamera);
            Assert.Equal(first.dm_id, CameraViewPose.IdOfRef(Window(AiLensView.Interface).Data.Str("camera")));
            Assert.Equal(ai.eyeobj.dm_id, replica.EyeEntity);
            Assert.Contains(secondary, replica.ViewAreas);
        }

        Assert.Null(ai.LensCamera);
        Enter();
        var changed = new List<obj_machinery_camera>();
        ai.LensLightChanged += changed.Add;
        Do(w, () =>
        {
            if (!Dm.truthy(ai.camera_light_on))
                ai.toggle_camera_light();
            Assert.Same(first, Assert.Single(Dm.each<obj_machinery_camera>(ai.lit_cameras)));
        });
        Assert.True(ai.LensLightOn);
        // The ordinary eye and the lens share the same physical lamp. Exercise both orders of
        // acquisition and release. The ownership lists alone cannot tell if the lamp went dark.
        var free = In(w, () =>
        {
            var at = get_turf(ai);
            var other = Dm.@new<mob_living_silicon_ai>(at, Dm.@new<mob_living_carbon_human>(at));
            other.eyeobj.setLoc(get_turf(first), TRUE);
            return other;
        });
        void Lamp(obj_machinery_camera camera, bool on)
        {
            Assert.Equal(on ? (float)AI_CAMERA_LUMINOSITY : 0f, camera.light_range);
            if (on)
                Assert.True(camera.light_power > 0 && Dm.truthy(camera.light_on));
        }
        Do(w, () =>
        {
            Lamp(first, true);
            free.toggle_camera_light();
            Assert.Contains(first, Dm.each<obj_machinery_camera>(free.lit_cameras));
            free.toggle_camera_light();
            Assert.Empty(Dm.each<obj_machinery_camera>(free.lit_cameras));
            Assert.True(ai.LensLightOn);
            Lamp(first, true);
            ai.toggle_camera_light();
            Lamp(first, false);

            free.toggle_camera_light();
            ai.toggle_camera_light();
            Assert.True(ai.LensLightOn);
            ai.toggle_camera_light();
            Assert.False(ai.LensLightOn);
            Lamp(first, true);
            free.toggle_camera_light();
            Lamp(first, false);

            ai.toggle_camera_light();
            free.toggle_camera_light();
        });
        string original = Window(AiLensView.Interface).Data.Str("camera");
        void Aim(string reference, string direction, int yaw, int pitch)
        {
            Assert.True(alice.Session.UiAct(Window(AiLensView.Interface).Window, direction == "" ? "look" : "step",
                UiValue.ObjectOf(("camera", UiValue.Of(reference)), ("direction", UiValue.Of(direction)),
                    ("yaw", UiValue.Of(yaw)), ("pitch", UiValue.Of(pitch)))));
            w.Run(Second);
        }
        changed.Clear();
        float initialYaw = ai.LensYaw, initialPitch = ai.LensPitch;
        Aim(original, "", 90, -90);
        Assert.Equal(initialYaw + 35f * MathF.PI / 180f, ai.LensYaw, 4);
        Assert.Equal(initialPitch - 15f * MathF.PI / 180f, ai.LensPitch, 4);
        Assert.Contains(first, changed);
        var notices = new List<string>();
        alice.Client.ServerTextReceived += t => notices.Add(t.Html ?? "");
        var view = new AiLensView();
        var keys = KeyBindings.Defaults();
        foreach (var (key, direction) in new[] { ("W", "forward"), ("D", "right"), ("S", "back"), ("A", "left") })
        {
            var expected = In(w, () =>
            {
                var choices = SScameras.get_available_camera_by_tag_list(ai.network);
                float yaw = CameraViewPose.Of(1, 1, 1, (byte)first.dir).Yaw + MathF.PI / 12f;
                float bearing = yaw + (direction switch
                {
                    "right" => -MathF.PI / 2f, "back" => MathF.PI, "left" => MathF.PI / 2f, _ => 0f,
                });
                return Dm.each(choices).Select(tag => choices[tag] as obj_machinery_camera)
                    .Where(c => c != null && c.z == first.z && c.loc is turf && (c.x != first.x || c.y != first.y)
                        && Dm.truthy(c.can_use()) && MathF.Cos(MathF.Atan2(first.x - c.x, c.y - first.y) - bearing) >= 0.7071f)
                    .OrderBy(c => Math.Pow(c.x - first.x, 2) + Math.Pow(c.y - first.y, 2))
                    .FirstOrDefault(c => SScameras.is_visible_by_cameras(c));
            });
            var windows = new TguiWindows
            {
                Withhold = window => window.Interface == AiLensView.Interface,
                SendAct = (index, action, parameters) =>
                {
                    Assert.Equal("step", action);
                    Assert.Equal(original, parameters.Str("camera"));
                    Assert.Equal(direction, parameters.Str("direction"));
                    Assert.Equal(15d, (double)parameters.Num("yaw"), 3);
                    Assert.True(alice.Session.UiAct(index, action, parameters));
                },
            };
            windows.Sync(replica.UiWindows, 1280, 720, 1);
            var window = windows.Get(Window(AiLensView.Interface).Window);
            Assert.True(windows.IsWithheld(window));
            Assert.False(AiLensView.PromptOpen(windows));
            var data = window.Context.Data;
            int x = (int)data.Num("x"), y = (int)data.Num("y"), z = (int)data.Num("z");
            var target = In(w, () => ((int)first.x, (int)first.y, (int)first.z));
            Assert.Equal(ai.dm_id, replica.OwnEntity);
            Assert.Equal(ai.eyeobj.dm_id, replica.EyeEntity);
            Assert.True(replica.TryGet(replica.EyeEntity, out var eye));
            Assert.Equal("/mob/eye/camera/ai", eye.TypePath);
            Assert.Equal(0, replica.OwnVision.Sight & SightFlags.Blind);
            Assert.Equal(replica.EyeEntity, CameraViewPose.IdOfRef(data.Str("eye")));
            Assert.Equal(first.dm_id, CameraViewPose.IdOfRef(data.Str("camera")));
            Assert.Equal(target, (x, y, z));
            Assert.Equal(target, (eye.State.X, eye.State.Y, eye.State.Z));
            Assert.True(AiWallCrossing.Covered(replica.StaticChunks, x, y, z), $"Missing coverage at {target}");
            Assert.True(AiLensView.Mounted(replica, replica.OwnEntity, data));
            Assert.False(AiLensView.Mounted(replica, replica.EyeEntity, data));
            foreach (var forged in new[] { UiValue.Of("[mob_2913]"), UiValue.Of($"[0x{ai.dm_id:x}]"), UiValue.Null })
                Assert.False(AiLensView.Mounted(replica, replica.OwnEntity, data.MergedWith(UiValue.ObjectOf(("eye", forged)))));
            var mount = CameraViewPose.AiLens(x, y, z, (byte)data.Num("dir"));
            long id = CameraViewPose.IdOfRef(data.Str("camera"));
            view.Look(id, mount.Yaw, mount.Pitch, 0, 0);
            view.Look(id, mount.Yaw, mount.Pitch, mount.Yaw + MathF.PI / 12f, mount.Pitch);
            notices.Clear();
            int sent = alice.Session.UiActsSent;
            view.Press(keys.ActionOfPress(key, shift: false));
            view.Dispatch(window.Context, MoveKeys.None, AiLensView.PromptOpen(windows), 1); // released before polling
            Assert.Equal(sent + 1, alice.Session.UiActsSent);
            w.Run(Second);
            Assert.Same(expected ?? first, ai.LensCamera);
            Assert.Contains(notices, text => text.Contains(expected == null ? "No available camera in that direction" : "Camera view:"));
            if (ai.LensCamera != first)
                break;
        }
        var next = ai.LensCamera;
        Assert.NotNull(next);
        Assert.NotSame(first, next);
        Do(w, () =>
        {
            Assert.DoesNotContain(first, Dm.each<obj_machinery_camera>(ai.lit_cameras));
            Lamp(first, true);
            free.toggle_camera_light();
            Lamp(first, false);
        });
        Assert.Equal(In(w, () => first.z), In(w, () => next.z));
        Assert.Same(In(w, () => next.loc), In(w, () => ai.eyeobj.loc));
        Assert.Contains(secondary, replica.ViewAreas);
        Assert.Contains(next, changed);
        float newYaw = ai.LensYaw;
        Aim(original, "left", 30, 12); // a delayed request for the old camera
        Assert.Same(next, ai.LensCamera);
        Assert.Equal(newYaw, ai.LensYaw);
        Do(w, () => ai.toggle_camera_light());
        Assert.False(ai.LensLightOn);
        // A normal list jump may leave the current level. Only the relative steps are same-level.
        var manual = In(w, () =>
        {
            var choices = SScameras.get_available_camera_by_tag_list(ai.network);
            return Dm.each(choices).Select(tag => choices[tag] as obj_machinery_camera)
                .Where(c => c != null && c != next && c.loc is turf && Dm.truthy(c.internal_light) && Dm.truthy(c.can_use()))
                .OrderByDescending(c => c.z != next.z).First(c => SScameras.is_visible_by_cameras(c));
        });
        ListCameras();
        Submit(In(w, () => Dm.str(manual.c_tag)));
        Assert.Same(manual, ai.LensCamera);
        Assert.Same(In(w, () => manual.loc), In(w, () => ai.eyeobj.loc));
        Assert.Contains(secondary, replica.ViewAreas);
        Do(w, () => ai.toggle_camera_light());
        Lamp(manual, true);
        ListCameras();
        Submit("Return to free eye");
        Assert.Null(ai.LensCamera);
        Lamp(manual, false);
        Assert.False(Dm.truthy(ai.camera_light_on));
        Assert.Equal(0, ai.lit_cameras.Count);
        Assert.Contains(secondary, replica.ViewAreas);
        // A closed UI can leave the other eye watching. Its lamp must survive until that eye lets go.
        Enter();
        Do(w, () =>
        {
            ai.toggle_camera_light();
            free.toggle_camera_light();
        });
        Assert.True(alice.Session.UiClose(Window(AiLensView.Interface).Window));
        w.Run(Second);
        Assert.Null(ai.LensCamera);
        Assert.Equal(0, ai.lit_cameras.Count);
        Lamp(first, true);
        Do(w, () => free.toggle_camera_light());
        Lamp(first, false);
        Enter();
        Do(w, () => ai.toggle_camera_light());
        Lamp(first, true);
        Do(w, () => first.camera_enabled = 0);
        w.Run(2 * Second);
        Assert.Null(ai.LensCamera);
        Lamp(first, false);
        Assert.False(Dm.truthy(ai.camera_light_on));
        Assert.Equal(0, ai.lit_cameras.Count);
        Assert.DoesNotContain(replica.UiWindows.Values, v => v.Interface == AiLensView.Interface);
        Assert.Contains(secondary, replica.ViewAreas);
        ai.LensLightChanged -= changed.Add;
    }
}
