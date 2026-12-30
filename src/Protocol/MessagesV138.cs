namespace Anomaly.Protocol;

// Protocol version 138 (docs/ai/specs/protocol.md section 142; the codec: Codec.V138.cs): the own shot at the press.
// - GunReady (server to client, State channel, after the tick's Delta, when it changes): what the next pull of the trigger of the gun in the own active hand does: from which
//   tick it fires, with what rhythm, and how a round kicks, sounds and flashes. The client shows its own shots with it when the button goes down, a round trip before the
//   server's own word of them comes, and does not show those again. Version 142: and how a round, or a throw of what the hand holds, pushes the own body without weight.

/// <summary>Version 138: what the next pull of the own trigger does. All but the throw is default when <see cref="Ready"/> is 0.</summary>
public sealed record GunReadyMessage
{
    /// <summary>A press does not fire, or it is not certain: what a client starts from.</summary>
    public static readonly GunReadyMessage None = new();

    /// <summary>The first tick of the server in which a press fires (it may be long past); 0 when none does.</summary>
    public long Ready { get; init; }

    /// <summary>How many rounds fire one after another, if nothing else is done to the gun, 1 to 255 (255: at least so many).</summary>
    public byte Rounds { get; init; }

    /// <summary>The rounds of one pull.</summary>
    public byte Burst { get; init; }

    /// <summary>Ticks from one round of a pull to the next, 0 for one round.</summary>
    public int Gap { get; init; }

    /// <summary>Ticks from the last round of a pull to the next pull that fires.</summary>
    public int Again { get; init; }

    /// <summary>The gun goes on for as long as the trigger is held.</summary>
    public bool Repeats { get; init; }

    /// <summary>A press that comes too early fires as soon as it can, if the trigger is still held then; without it such a press is lost.</summary>
    public bool Waits { get; init; }

    /// <summary>How far a round kicks the view, tg's tiles (<see cref="CameraShakeKind.Recoil"/>).</summary>
    public float Kick { get; init; }

    /// <summary>
    /// Version 142: how fast a round pushes the own body back from where it is fired, 1/<see cref="Anomaly.Core.Motion.Flow.Unit"/> subunit a tick; 0 when it surely moves nothing,
    /// as with weight. It acts <see cref="Anomaly.Core.Motion.MotionPredictor.PushSteps"/> steps after the one of the shot.
    /// </summary>
    public int Push { get; init; }

    /// <summary>A round makes a muzzle flash (tg's firing effect).</summary>
    public bool Flash { get; init; }

    /// <summary>The colour of the shot that lights the flash, 0xRRGGBBAA; 0 when it is that of the shot's picture.</summary>
    public uint FlashRgba { get; init; }

    /// <summary>The path of a round's sound as the shooter hears it; null when they hear none, or not always the same one.</summary>
    public string Sound { get; init; }

    /// <summary>The sound's <see cref="SoundEvent.Volume"/>, <see cref="SoundEvent.Muffle"/> and <see cref="SoundEvent.Environment"/>.</summary>
    public byte Volume { get; init; }

    public byte Muffle { get; init; }

    public byte Environment { get; init; }

    /// <summary>The sound's pitch is another one each time (tg's <c>vary</c>).</summary>
    public bool Vary { get; init; }

    /// <summary>The light that the gun's muzzle makes for a moment, as the own entity's <see cref="EntityState.Light"/> shows it, without the offset of its cast; none when it makes none.</summary>
    public LightState Muzzle { get; init; }

    /// <summary>Version 142: the first tick of the server in which what the active hand holds is thrown, when that pushes the own body; else 0.</summary>
    public long Throws { get; init; }

    /// <summary>Version 142: how fast that throw pushes the own body, as <see cref="Push"/>.</summary>
    public int ThrowPush { get; init; }
}
