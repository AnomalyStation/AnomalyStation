using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.Tgui.Interfaces;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client;

/// <summary>M10 slice D: the camera console window's camera stepping and search (tg's CameraConsole.tsx) and the second view's pose.</summary>
public class CameraConsoleTests
{
    private static UiValue Camera(string name, string reference)
        => UiValue.ObjectOf(new[] { new KeyValuePair<string, UiValue>("name", UiValue.Of(name)), new KeyValuePair<string, UiValue>("ref", UiValue.Of(reference)) });

    [Fact]
    public void Ai_lens_clamps_turns_and_sends_one_step_per_press_even_during_a_level_change()
    {
        var lens = new AiLensView();
        lens.Look(11, MathF.PI, -0.35f, 0, 0);
        Assert.Equal((MathF.PI, -0.35f), (lens.Yaw, lens.Pitch));
        lens.Look(11, MathF.PI, -0.35f, -MathF.PI + 1, -1);
        Assert.Equal((35f, -15f), (lens.PanDegrees, lens.TiltDegrees));
        Assert.Equal("forward", lens.Input(MoveKeys.Forward, false, 1));
        Assert.Null(lens.Input(MoveKeys.Forward, false, 1.01));
        lens.Look(0, 0, 0, 0, 0);
        lens.Look(12, -1, -0.35f, lens.Yaw, lens.Pitch);
        Assert.Equal((-1f, -0.35f), (lens.Yaw, lens.Pitch));
        Assert.Null(lens.Input(MoveKeys.Forward, false, 2));
        Assert.Null(lens.Input(MoveKeys.Left, true, 3));
        Assert.Null(lens.Input(MoveKeys.Left, false, 4));
        Assert.Null(lens.Input(MoveKeys.None, false, 5));
        Assert.Equal("right", lens.Input(MoveKeys.Right, false, 6));
        lens.Look(12, -1, -0.35f, -2, 1);
        Assert.Equal((-35f, 15f), (lens.PanDegrees, lens.TiltDegrees));
        Assert.Null(lens.Input(MoveKeys.None, false, 6.05));
        Assert.Equal("", lens.Input(MoveKeys.None, false, 6.11));
        Assert.Null(lens.Input(MoveKeys.None, false, 7));
    }

    [Fact]
    public void Lens_taps_follow_remaps_but_do_not_cross_prompts_or_mount_changes()
    {
        var windows = new TguiWindows { Withhold = w => w.Interface == AiLensView.Interface };
        var states = new Dictionary<int, UiWindowState>
        {
            [1] = new(1, AiLensView.Interface),
            [2] = new(2, "PassiveDisplay"),
        };
        windows.Sync(states, 1280, 720, 1);
        Assert.True(windows.AnyShown);
        Assert.False(AiLensView.PromptOpen(windows));
        var keys = KeyBindings.Defaults();
        keys.Claim(PlayAction.MoveRight, "Ctrl_J");
        var lens = new AiLensView();
        lens.Look(11, 0, 0, 0, 0);
        lens.Press(keys.ActionOfPress("J", shift: false, ctrl: true));
        Assert.Equal("right", lens.Input(MoveKeys.None, false, 1));
        Assert.Null(lens.Input(MoveKeys.None, false, 2));
        states[3] = new(3, "ListInputWindow");
        windows.Sync(states, 1280, 720, 1);
        Assert.True(AiLensView.PromptOpen(windows));
        lens.Press(PlayAction.MoveLeft);
        Assert.Null(lens.Input(MoveKeys.Left, AiLensView.PromptOpen(windows), 3));
        states.Remove(3);
        windows.Sync(states, 1280, 720, 1);
        Assert.Null(lens.Input(MoveKeys.Left, AiLensView.PromptOpen(windows), 4));
        lens.Press(PlayAction.MoveForward);
        lens.Look(12, 0, 0, 0, 0);
        Assert.Null(lens.Input(MoveKeys.None, false, 5));
    }

    [Fact]
    public void Lens_dispatch_requires_the_live_mount_and_sends_held_keys_once()
    {
        var lens = new AiLensView();
        var sent = new List<(string Action, string Direction)>();
        TguiContext Context(string camera, int status = 2) => new(1, AiLensView.Interface, "", status,
            UiValue.ObjectOf(("camera", UiValue.Of(camera))),
            (action, data) => sent.Add((action, data.Str("direction"))), new TguiLocalState());
        lens.Look(11, 0, 0, 0, 0);
        lens.Press(PlayAction.MoveLeft);
        lens.Dispatch(Context("[0xc]"), MoveKeys.None, false, 1);
        lens.Press(PlayAction.MoveRight);
        lens.Dispatch(Context("[0xb]", 1), MoveKeys.None, false, 2);
        Assert.Empty(sent);
        var context = Context("[0xb]");
        lens.Press(PlayAction.MoveBack);
        lens.Dispatch(context, MoveKeys.Back, false, 3);
        lens.Dispatch(context, MoveKeys.Back, false, 4);
        Assert.Equal(("step", "back"), Assert.Single(sent));
        lens.Look(12, 0, 0, 0, 0);
        lens.Dispatch(Context("[0xc]"), MoveKeys.Back, false, 5);
        Assert.Single(sent);
        lens.Look(12, 0, 0, 0.1f, 0);
        lens.Dispatch(Context("[0xc]"), MoveKeys.None, false, 6);
        Assert.Equal(("look", ""), sent[1]);
    }

    [Fact]
    public void Main_lens_is_forward_of_the_console_mount_within_the_same_tile()
    {
        foreach (byte dir in new byte[] { 0, 1, 2, 4, 8, 5, 6, 9, 10 })
        {
            var mount = CameraViewPose.Of(10, 20, 1, dir);
            var lens = CameraViewPose.AiLens(10, 20, 1, dir);
            Assert.Equal((mount.Y, mount.Yaw, mount.Pitch), (lens.Y, lens.Yaw, lens.Pitch));
            Assert.Equal(0.32f * MathF.Sin(mount.Yaw), mount.X - lens.X, 4);
            Assert.Equal(0.32f * MathF.Cos(mount.Yaw), mount.Z - lens.Z, 4);
            Assert.True(MathF.Abs(lens.X - TileSpace.WorldX(10)) < 1f);
            Assert.True(MathF.Abs(lens.Z - TileSpace.WorldZ(20)) < 1f);
        }
    }

    [Fact]
    public void Prev_and_next_wrap_around_the_list_as_tgs()
    {
        var cams = new[] { Camera("A", "[0x1]"), Camera("B", "[0x2]"), Camera("C", "[0x3]") };
        Assert.Equal(("[0x3]", "[0x2]"), CameraConsole.PrevNextCamera(cams, cams[0]));
        Assert.Equal(("[0x1]", "[0x3]"), CameraConsole.PrevNextCamera(cams, cams[1]));
        Assert.Equal(("[0x2]", "[0x1]"), CameraConsole.PrevNextCamera(cams, cams[2]));
        Assert.Equal(("[0x3]", "[0x1]"), CameraConsole.PrevNextCamera(cams, Camera("Z", "[0x9]"))); // not in the list
        Assert.Equal(("[0x2]", "[0x2]"), CameraConsole.PrevNextCamera(cams[..2], cams[0]));
        Assert.Equal((null, null), CameraConsole.PrevNextCamera(cams[..1], cams[0]));
        Assert.Equal((null, null), CameraConsole.PrevNextCamera(cams, null));
    }

    [Fact]
    public void Cameras_are_searched_and_sorted_by_name()
    {
        var cams = new[] { Camera("Medbay", "[0x1]"), Camera("", "[0x2]"), Camera("Bridge", "[0x3]"), Camera("Med Storage", "[0x4]") };
        Assert.Equal(new[] { "Bridge", "Med Storage", "Medbay" }, CameraConsole.SelectCameras(cams).Select(c => c.Str("name")));
        Assert.Equal(new[] { "Med Storage", "Medbay" }, CameraConsole.SelectCameras(cams, "med").Select(c => c.Str("name")));
    }

    [Fact]
    public void The_view_hangs_by_the_cameras_wall_and_looks_away_from_it()
    {
        // a camera on the north wall (dir NORTH) of tile 10,20 looks south, from near the north edge of the tile, under the ceiling
        (float x, float y, float z, float yaw, float pitch) = CameraViewPose.Of(10, 20, 1, 1);
        Assert.Equal(TileSpace.WorldX(10), x, 3);
        Assert.Equal(TileSpace.WorldZ(20) - CameraViewPose.WallOffset, z, 3);
        Assert.True(y > TileSpace.LevelHeight / 2 && y < TileSpace.LevelHeight);
        Assert.Equal(TileSpace.DirYaw(2), yaw, 3);
        Assert.True(pitch < 0);
        Assert.Equal((byte)8, CameraViewPose.Opposite(4));
        Assert.Equal((byte)6, CameraViewPose.Opposite(9));
        Assert.Equal(31, CameraViewPose.IdOfRef("[0x1f]"));
        Assert.Equal(0, CameraViewPose.IdOfRef("camera"));
    }
}
