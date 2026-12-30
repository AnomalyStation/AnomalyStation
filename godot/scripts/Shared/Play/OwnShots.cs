using System.Linq;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>What is seen and heard of a round of the own gun.</summary>
[Flags]
public enum ShotSign : byte
{
    None = 0,
    Flash = 1,
    Kick = 2,
    Sound = 4,
}

/// <summary>
/// DV2044: the own shots at the press. The rounds of a press and of a held trigger are shown when the gun fires them by what the server told of it
/// (<see cref="GunReadyMessage"/>), a round trip before the server's flash, kick and sound of them come, and those are not shown a second time (<see cref="Shown"/>). The server
/// alone fires and hits. A press whose outcome is not certain is left to it: its shots are seen when they come. Times are the server's ticks and parts of them.
/// </summary>
public sealed class OwnShots
{
    // after so many ticks a round that the server has not told of was not fired
    private const int RefusedTicks = 10;

    // a round that is late by more ticks is not shown: this client stood still, and the server tells what was fired meanwhile
    private const int MissedTicks = 4;

    private sealed class Round
    {
        public long Tick;
        public string Sound;
        public ShotSign Awaited; // what the server has not told yet
    }

    private readonly Func<GunReadyMessage> _gun;
    private readonly Func<long> _tick;
    private readonly Func<uint> _settled;
    private readonly List<Round> _rounds = new();
    private bool _held;    // the trigger of a press that was foretold
    private long _next;    // the tick of the next round, 0 for none
    private int _left;     // the rounds of this pull from it on, 0 when it begins another pull
    private double _phase; // how far into its tick the press was: each of its rounds is shown as far into its own, so that their rhythm is even
    private long _ready;   // from which tick on the gun fires again after the pulls that were shown
    private uint _press;   // the action of the last press
    private uint _doubt;   // what the gun does is not known before the server has settled this action

    /// <param name="gun">The server's newest word on the own gun.</param>
    /// <param name="tick">The tick of the server's newest word.</param>
    /// <param name="settled">How many of this client's actions that word settles (<c>OwnState.ActionsDone</c>).</param>
    public OwnShots(Func<GunReadyMessage> gun, Func<long> tick, Func<uint> settled)
    {
        _gun = gun ?? throw new ArgumentNullException(nameof(gun));
        _tick = tick ?? throw new ArgumentNullException(nameof(tick));
        _settled = settled ?? throw new ArgumentNullException(nameof(settled));
    }

    /// <summary>A round of this gun is fired now, in this tick of the server's.</summary>
    public event Action<GunReadyMessage, long> Fired;

    /// <summary>Whether rounds were shown lately (the light of the muzzle that the server tells is theirs).</summary>
    public bool Lately => _rounds.Count > 0;

    /// <summary>The server has settled every action that may have changed what the hand holds, so what it told last of that is true of the next one.</summary>
    public bool Settled => _settled() >= _doubt;

    /// <summary>
    /// A button went down, the client's action number <paramref name="action"/>; <paramref name="sure"/> when it is the trigger's, and a gun surely fires at what is under the
    /// crosshair.
    /// </summary>
    public void Press(double now, uint action, bool sure)
    {
        GunReadyMessage gun = _gun();
        long tick = (long)now, ready = Math.Max(gun.Ready, _ready);
        _held = false;
        _press = action;
        if (!sure || !Certain(gun))
        {
            _doubt = action;
        }
        else if (gun.Waits || tick >= ready)
        {
            (_held, _next, _left, _phase) = (true, Math.Max(tick, ready), 0, now - tick);
            Frame(now);
        }
        else if (gun.Burst > 1 || tick == ready - 1)
        {
            _doubt = action; // a burst goes on into the next one if the trigger is held again at its end; and a tick of difference decides whether this press is lost
        }
    }

    /// <summary>
    /// The button went up. Returns how many frames later than the newest one the server must take that: 1 when a round was shown in this very tick, which the server fires after the
    /// tick's actions.
    /// </summary>
    public uint Release(double now)
    {
        _held = false;
        return _rounds.Count > 0 && _rounds[^1].Tick >= (long)now ? 1u : 0u;
    }

    /// <summary>The client sends its action number <paramref name="number"/>: most of them may change what the gun does.</summary>
    public void Sending(ActionKind kind, uint number)
    {
        switch (kind)
        {
            case ActionKind.MouseDown: // Press
            case ActionKind.MouseDrag or ActionKind.MouseUp or ActionKind.DblClick or ActionKind.Hover or ActionKind.Unhover or ActionKind.ToggleMoveIntent:
            case ActionKind.Say or ActionKind.Loaded or ActionKind.ObjectRange or ActionKind.Language:
            case ActionKind.KeyCombo: // goes with every key pressed, the walking keys too; only a key that an action button is bound to does anything, and that is rarely the gun's
                return;
            case ActionKind.Click when number == _press + 1: // the press's own
                if (_doubt == _press)
                    _doubt = number;
                return;
        }
        Stop();
        (_doubt, _ready) = (number, 0);
    }

    /// <summary>Shows the rounds that are due by <paramref name="now"/>.</summary>
    public void Frame(double now)
    {
        long told = _tick();
        _rounds.RemoveAll(r => r.Tick + RefusedTicks < told);
        while (_next != 0 && now >= _next + _phase)
        {
            GunReadyMessage gun = _gun();
            if (_left == 0) // the trigger is held on into the next pull
            {
                _next = Math.Max(_next, gun.Ready);
                if (now < _next + _phase)
                    return;
                _left = _held && Certain(gun) ? gun.Burst : 0;
            }
            if (_left == 0 || gun.Ready == 0 || now > _next + _phase + MissedTicks || _rounds.Count(r => r.Tick > told) >= gun.Rounds)
            {
                Stop();
                return;
            }
            long tick = _next;
            _rounds.Add(new Round
            {
                Tick = tick,
                Sound = gun.Sound,
                Awaited = (gun.Flash ? ShotSign.Flash : 0) | (gun.Kick > 0 ? ShotSign.Kick : 0) | (gun.Sound != null ? ShotSign.Sound : 0),
            });
            _left--;
            _ready = tick + _left * gun.Gap + gun.Again;
            _next = _left > 0 ? tick + Math.Max(1, gun.Gap) : gun.Repeats ? tick + Math.Max(1, gun.Again) : 0;
            Fired?.Invoke(gun, tick);
        }
    }

    /// <summary>Whether what the server tells now of the own gun (<paramref name="sound"/>: the file of a sound) is of a round that was shown already; it is told once of each.</summary>
    public bool Shown(ShotSign sign, string sound = null)
    {
        long tick = _tick();
        Round round = _rounds.Where(r => (r.Awaited & sign) != 0 && r.Tick <= tick + 1 && (sign != ShotSign.Sound || r.Sound == sound)).MinBy(r => Math.Abs(tick - r.Tick));
        if (round == null)
            return false;
        round.Awaited &= ~sign;
        return true;
    }

    private bool Certain(GunReadyMessage gun) => gun.Ready != 0 && Settled;

    private void Stop() => (_held, _next, _left) = (false, 0, 0);
}
