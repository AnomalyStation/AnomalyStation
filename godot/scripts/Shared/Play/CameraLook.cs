namespace Anomaly.Client.Shared;

/// <summary>
/// DEVIATION(DV1737): where a viewer's camera window looks, in degrees off the camera's own aim. It sweeps slowly from side to side; the
/// window's stick and swipes turn it, faster than the sweep but never at once, and it sweeps again when left alone unless it is locked. Every
/// viewer turns only their own picture. Engine-free.
/// </summary>
public sealed class CameraLook
{
    /// <summary>How far it turns to either side, and the steepest it looks up and down.</summary>
    public const float SideLimit = 70f, HighestPitch = 10f, LowestPitch = -80f;

    /// <summary>Degrees per second: the sweep's and the viewer's own turning.</summary>
    public const float SweepSpeed = 7f, TurnSpeed = 22.4f;

    private const float SweepSide = 45f, SweepAcceleration = 12f, TurnAcceleration = 50f, SweepPause = 1.5f, IdleBeforeSweep = 10f, Arrived = 0.02f;

    private readonly float _down, _up;
    private float _yaw, _pitch, _yawSpeed, _pitchSpeed, _toYaw = SweepSide, _toPitch, _still;
    private (float Right, float Up) _stick;
    private bool _manual;

    /// <param name="restPitch">The camera's own pitch in degrees, down negative.</param>
    public CameraLook(float restPitch)
        => (_down, _up) = (Math.Min(LowestPitch - restPitch, 0f), Math.Max(HighestPitch - restPitch, 0f));

    /// <summary>Degrees to the right of the camera's own aim.</summary>
    public float Yaw => _yaw;

    /// <summary>Degrees above the camera's own aim.</summary>
    public float Pitch => _pitch;

    /// <summary>It stays where it was left and never goes back to the sweep.</summary>
    public bool Locked { get; private set; }

    public NightVision Night { get; } = new();

    /// <summary>A swipe: sends it on by so many degrees.</summary>
    public void Turn(float right, float up)
    {
        if (!_manual)
            (_toYaw, _toPitch) = (_yaw, _pitch);
        Aim(Math.Clamp(_toYaw + right, -SideLimit, SideLimit), Math.Clamp(_toPitch + up, _down, _up));
    }

    /// <summary>The stick, each way -1 to 1 of the full speed: it turns until the stick is let go (0, 0), then brakes to a stop.</summary>
    public void Steer(float right, float up)
    {
        if ((right, up) != (0f, 0f))
            Aim(right < 0f ? -SideLimit : SideLimit, up < 0f ? _down : _up);
        else if (_stick != (0f, 0f))
            Aim(Math.Clamp(Braked(_yaw, _yawSpeed), -SideLimit, SideLimit), Math.Clamp(Braked(_pitch, _pitchSpeed), _down, _up));
        _stick = (right, up);
    }

    private static float Braked(float at, float speed) => at + speed * Math.Abs(speed) / (2f * TurnAcceleration);

    /// <summary>The centre button: back to the camera's own aim.</summary>
    public void Centre() => Aim(0f, 0f);

    public void ToggleLock()
    {
        Locked = !Locked;
        (_yawSpeed, _pitchSpeed) = (0f, 0f);
        Aim(_yaw, _pitch);
        if (!Locked)
            Sweep();
    }

    private void Aim(float yaw, float pitch) => (_toYaw, _toPitch, _manual, _still) = (yaw, pitch, true, 0f);

    private void Sweep() => (_toYaw, _toPitch, _manual, _still) = (_yaw < 0f ? -SweepSide : SweepSide, 0f, false, 0f);

    public void Advance(double seconds)
    {
        float dt = (float)Math.Clamp(seconds, 0, 0.25);
        (float speed, float acceleration) = _manual ? (TurnSpeed, TurnAcceleration) : (SweepSpeed, SweepAcceleration);
        bool steered = _stick != (0f, 0f);
        (float side, float tilt) = steered ? (speed * Math.Abs(_stick.Right), speed * Math.Abs(_stick.Up)) : (speed, speed);
        bool arrived = Move(ref _yaw, ref _yawSpeed, _toYaw, side, acceleration, dt) & Move(ref _pitch, ref _pitchSpeed, _toPitch, tilt, acceleration, dt);
        _still = arrived && !steered ? _still + dt : 0f;
        if (_manual && !Locked && _still >= IdleBeforeSweep)
            Sweep();
        else if (!_manual && _still >= SweepPause)
            (_toYaw, _still) = (-_toYaw, 0f);
    }

    // Toward the target at no more than the speed, easing in and out as a motor does.
    private static bool Move(ref float at, ref float speed, float to, float top, float acceleration, float dt)
    {
        float left = to - at;
        if (left == 0f)
            return true;
        float want = Math.Sign(left) * Math.Min(top, MathF.Sqrt(2f * acceleration * Math.Abs(left)));
        speed += Math.Clamp(want - speed, -acceleration * dt, acceleration * dt);
        float next = at + speed * dt;
        if (Math.Abs(to - next) <= Arrived || speed * left > 0f && (to - next) * left < 0f)
            (next, speed) = (to, 0f);
        at = next;
        return at == to;
    }
}

/// <summary>DEVIATION(DV1737): a camera window's night vision: by itself in the dark, or as its button says until the camera is changed.</summary>
public sealed class NightVision
{
    // the mean light of the tiles before the lens, 0 to 1: on below the first, off over the second, after it has held for a moment
    private const float Dark = 0.02f, Lit = 0.05f, Hold = 1f;

    private bool _auto;
    private bool? _manual;
    private float _since = Hold;

    public bool On => _manual ?? _auto;

    public void Toggle() => _manual = !On;

    public void Advance(float light, double seconds)
    {
        bool want = _auto ? light < Lit : light < Dark;
        _since = want == _auto ? 0f : _since + (float)seconds;
        if (_since >= Hold)
            (_auto, _since) = (want, 0f);
    }
}
