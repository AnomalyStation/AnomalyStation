using System.Linq;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// DEVIATION(DV1113): a lens stays attached to its mount. Movement keys select once per press.
public sealed class AiLensView
{
    public const string Interface = "AiLens";
    public long Camera { get; private set; }
    public float Yaw { get; private set; }
    public float Pitch { get; private set; }
    public float PanDegrees { get; private set; }
    public float TiltDegrees { get; private set; }
    private MoveKeys _held, _pressed;
    private double _nextLook;
    private (float Pan, float Tilt) _sent;

    public void Look(long id, float yaw, float pitch, float currentYaw, float currentPitch)
    {
        bool reset = id != Camera;
        Camera = id;
        float turn = MathF.IEEERemainder(currentYaw - yaw, MathF.Tau);
        PanDegrees = reset ? 0f : Math.Clamp(turn * (180f / MathF.PI), -35f, 35f);
        TiltDegrees = reset ? 0f : Math.Clamp((currentPitch - pitch) * (180f / MathF.PI), -15f, 15f);
        if (reset)
        {
            _pressed = MoveKeys.None;
            _sent = default;
            _nextLook = 0;
        }
        Yaw = yaw + PanDegrees * (MathF.PI / 180f);
        Pitch = pitch + TiltDegrees * (MathF.PI / 180f);
    }

    // The private window and the eye can update on different frames. Recheck at input
    // as well as render time so a stale view cannot advance the new mount.
    public static bool Mounted(ReplicaWorld replica, long own, UiValue data)
    {
        if (data == null || CameraViewPose.IdOfRef(data.Str("camera")) == 0
            || CameraViewPose.IdOfRef(data.Str("eye")) != replica.EyeEntity
            || !replica.TryGet(own, out var owner) || !replica.TryGet(replica.EyeEntity, out var eye)
            || !AiWallCrossing.MainEye(owner.TypePath, eye.TypePath, (replica.OwnVision.Sight & SightFlags.Blind) != 0))
            return false;
        int x = (int)data.Num("x"), y = (int)data.Num("y"), z = (int)data.Num("z");
        return (eye.State.X, eye.State.Y, eye.State.Z) == (x, y, z)
            && AiWallCrossing.Covered(replica.StaticChunks, x, y, z);
    }

    // A passive window frees the pointer, but does not claim movement keys. Prompts and
    // key capture do. The lens itself remains a withheld, interactive tgui.
    public static bool PromptOpen(TguiWindows windows) => windows.TakesKeys || windows.Open.Any(w =>
        !windows.IsWithheld(w) && (w.Interface == "ListInputWindow" || w.Interface.EndsWith("Modal", StringComparison.Ordinal)));

    // Remember a bound, non-echo press even when its release precedes the next frame.
    public void Press(PlayAction? action)
    {
        if (Camera == 0 || _pressed != MoveKeys.None)
            return;
        _pressed = action switch
        {
            PlayAction.MoveForward => MoveKeys.Forward,
            PlayAction.MoveBack => MoveKeys.Back,
            PlayAction.MoveLeft => MoveKeys.Left,
            PlayAction.MoveRight => MoveKeys.Right,
            _ => MoveKeys.None,
        };
    }

    public void Dispatch(TguiContext context, MoveKeys keys, bool blocked, double now)
    {
        string camera = context.Data.Str("camera");
        string step = Input(keys, blocked || context.Status < 2 || Camera == 0 || CameraViewPose.IdOfRef(camera) != Camera, now);
        if (step != null)
            context.Act(step == "" ? "look" : "step", ("camera", camera), ("direction", step),
                ("yaw", PanDegrees), ("pitch", TiltDegrees));
    }

    public string Input(MoveKeys keys, bool blocked, double now)
    {
        var down = _pressed != MoveKeys.None ? _pressed : keys & ~_held;
        _pressed = MoveKeys.None;
        _held = keys;
        if (blocked)
            return null;
        string direction = down switch
        {
            MoveKeys.Forward => "forward",
            MoveKeys.Back => "back",
            MoveKeys.Left => "left",
            MoveKeys.Right => "right",
            _ => null,
        };
        if (direction == null && (now < _nextLook || MathF.Abs(_sent.Pan - PanDegrees) < 0.01f && MathF.Abs(_sent.Tilt - TiltDegrees) < 0.01f))
            return null;
        _nextLook = now + 0.1;
        _sent = (PanDegrees, TiltDegrees);
        return direction ?? "";
    }
}
