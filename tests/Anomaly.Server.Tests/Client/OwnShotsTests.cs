using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client;

/// <summary>
/// The own shots at the press (OwnShots) against a gun that follows the rules the server tells of it: the client's clock runs ahead of what it has heard by the round trip, the gun
/// fires when a press reaches it, and what it fires is told back after the round trip.
/// </summary>
public class OwnShotsTests
{
    private static readonly GunReadyMessage Pistol = new() { Ready = 1, Rounds = 8, Burst = 1, Again = 8, Kick = 0.2f, Flash = true, Sound = "shot.ogg" };
    private static readonly GunReadyMessage Thompson = Pistol with { Rounds = 50, Again = 2, Repeats = true, Waits = true };
    private static readonly GunReadyMessage Carbine = Pistol with { Rounds = 24, Burst = 3, Gap = 4, Again = 8, Repeats = true };

    /// <summary>The gun and the way to it: the client's word is <paramref name="ping"/> ticks old.</summary>
    private sealed class Range
    {
        private readonly int _ping;
        private readonly Dictionary<long, (GunReadyMessage Gun, uint Settled)> _told = new();
        private GunReadyMessage _gun;
        private uint _actions, _settled;

        public readonly OwnShots Shots;
        public readonly List<(double At, long Tick)> Shown = new(); // by the client's clock
        public readonly List<long> Fired = new();                   // by the gun
        public double Now;

        public Range(GunReadyMessage gun, int ping)
        {
            (_gun, _ping, Now) = (gun, ping, 1000);
            for (long t = 1000 - ping - 1; t < 1000; t++)
                _told[t] = (gun, 0);
            Shots = new OwnShots(() => _told[Heard].Gun, () => Heard, () => _told[Heard].Settled);
            Shots.Fired += (_, tick) => Shown.Add((Now, tick));
        }

        public long Heard => (long)Now - 1 - _ping;

        /// <summary>Sixty frames a second of this many ticks; every whole tick the gun tells what became of it.</summary>
        public void Run(double ticks)
        {
            for (double end = Now + ticks; Now < end;)
            {
                long before = (long)Now;
                Now = Math.Min(end, Now + 1 / 3.0);
                if ((long)Now != before)
                    _told[before] = (_gun, _settled);
                Shots.Frame(Now);
            }
        }

        /// <summary>The client draws no frame for so many ticks.</summary>
        public void Hang(int ticks)
        {
            for (int i = 0; i < ticks; i++)
                _told[(long)Now++] = (_gun, _settled);
            Shots.Frame(Now);
        }

        public void Press(bool sure = true)
        {
            Shots.Sending(ActionKind.MouseDown, ++_actions);
            Shots.Press(Now, _actions, sure);
            Shots.Sending(ActionKind.Click, ++_actions);
            _settled = _actions;
        }

        public uint Act(ActionKind kind)
        {
            Shots.Sending(kind, ++_actions);
            return _settled = _actions;
        }

        /// <summary>The gun fires a round now, and its next pull is so many ticks later.</summary>
        public void Fire(int next)
        {
            Fired.Add((long)Now);
            _gun = _gun with { Ready = (long)Now + next, Rounds = (byte)(_gun.Rounds - 1) };
        }

        public void Set(GunReadyMessage gun) => _gun = gun;

        public double[] Gaps => Shown.Zip(Shown.Skip(1), (a, b) => b.At - a.At).ToArray();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void A_press_is_shown_at_once_and_what_the_server_tells_of_it_is_not_shown_again(int ping)
    {
        var range = new Range(Pistol, ping);
        range.Run(0.5);
        range.Press();
        Assert.Equal([(1000.5, 1000L)], range.Shown);
        range.Fire(8);
        range.Run(ping + 1);
        Assert.Equal(1000, range.Heard);
        foreach (ShotSign sign in new[] { ShotSign.Flash, ShotSign.Kick })
        {
            Assert.True(range.Shots.Shown(sign));
            Assert.False(range.Shots.Shown(sign)); // the second gun of a pair is one of its own
        }
        Assert.False(range.Shots.Shown(ShotSign.Sound, "click.ogg"));
        Assert.True(range.Shots.Shown(ShotSign.Sound, "shot.ogg"));
        range.Shots.Release(range.Now);
        range.Run(30);
        Assert.Single(range.Shown);
        Assert.False(range.Shots.Lately);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void A_pistol_fires_as_often_as_it_can_and_a_press_too_early_is_lost(int ping)
    {
        var range = new Range(Pistol, ping);
        range.Press();
        range.Fire(8);
        foreach ((double after, int shown) in new[] { (3.0, 1), (3.0, 1), (2.0, 2), (4.0, 2), (4.0, 3) })
        {
            range.Shots.Release(range.Now);
            range.Run(after);
            range.Press();
            Assert.Equal(shown, range.Shown.Count);
            if (range.Shown.Count > range.Fired.Count)
                range.Fire(8);
        }
        Assert.Equal(range.Fired, range.Shown.Select(s => s.Tick));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void A_held_trigger_goes_on_in_the_guns_rhythm_until_its_release(int ping)
    {
        var range = new Range(Thompson, ping);
        range.Run(0.6);
        range.Press();
        for (int i = 0; i < 10; i++)
        {
            range.Fire(2);
            range.Run(2);
        }
        Assert.Equal(11, range.Shown.Count); // the last one is of this tick: the server must fire it before it takes the release
        Assert.Equal(1u, range.Shots.Release(range.Now));
        Assert.All(range.Gaps, gap => Assert.InRange(gap, 1.6, 2.4));
        Assert.Equal(range.Fired, range.Shown.Take(10).Select(s => s.Tick));
        range.Run(20);
        Assert.Equal(11, range.Shown.Count);
        Assert.Equal(0u, range.Shots.Release(range.Now));
    }

    [Fact]
    public void An_automatic_guns_early_press_waits_while_the_trigger_is_held()
    {
        var range = new Range(Thompson with { Ready = 1005 }, 2);
        range.Press();
        range.Run(4.5);
        Assert.Empty(range.Shown);
        range.Run(1);
        Assert.Equal(1005, Assert.Single(range.Shown).Tick);

        range = new Range(Thompson with { Ready = 1005 }, 2);
        range.Press();
        range.Run(3);
        range.Shots.Release(range.Now);
        range.Run(10);
        Assert.Empty(range.Shown);
    }

    [Fact]
    public void A_burst_is_whole_whenever_the_trigger_is_let_go_and_another_follows_only_a_held_one()
    {
        var range = new Range(Carbine, 2);
        range.Press();
        range.Run(1);
        range.Shots.Release(range.Now);
        range.Run(40);
        Assert.Equal([1000, 1004, 1008], range.Shown.Select(s => s.Tick));

        range = new Range(Carbine, 2);
        range.Press();
        range.Run(17);
        range.Shots.Release(range.Now);
        range.Run(40);
        Assert.Equal([1000, 1004, 1008, 1016, 1020, 1024], range.Shown.Select(s => s.Tick));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void No_more_rounds_are_shown_than_the_gun_has(int ping)
    {
        var range = new Range(Thompson with { Rounds = 5 }, ping);
        range.Press();
        for (int i = 0; i < 5; i++)
        {
            range.Fire(2);
            if (i == 4)
                range.Set(GunReadyMessage.None);
            range.Run(2);
        }
        range.Run(20);
        Assert.Equal(range.Fired, range.Shown.Select(s => s.Tick));
    }

    [Fact]
    public void What_is_not_certain_is_left_to_the_server()
    {
        // a gun that does not fire, or whose shot nobody can tell
        var range = new Range(GunReadyMessage.None, 2);
        range.Press();
        range.Run(20);
        Assert.Empty(range.Shown);
        Assert.False(range.Shots.Shown(ShotSign.Flash));

        // a thing in reach that may take the gun: nothing is shown before the server has settled that press
        range = new Range(Pistol, 2);
        range.Press(sure: false);
        range.Run(1);
        range.Press();
        Assert.Empty(range.Shown);
        range.Run(8);
        range.Press();
        Assert.Single(range.Shown);

        // another action: the gun may be gone from the hand
        range = new Range(Thompson, 2);
        range.Press();
        range.Run(4.5);
        Assert.Equal(3, range.Shown.Count);
        range.Act(ActionKind.Keybinding);
        range.Run(1);
        range.Press();
        range.Run(1);
        Assert.Equal(3, range.Shown.Count);
        range.Shots.Release(range.Now);
        range.Run(5);
        range.Press();
        Assert.Equal(4, range.Shown.Count);

        // what does nothing to it leaves the held fire alone
        range.Act(ActionKind.Hover);
        range.Act(ActionKind.MouseDrag);
        range.Act(ActionKind.KeyCombo); // any key pressed, a step to the side
        range.Run(2);
        Assert.Equal(5, range.Shown.Count);

        // the server says that the gun stopped (its shooter was knocked down)
        range.Set(GunReadyMessage.None);
        range.Run(4);
        int shown = range.Shown.Count;
        range.Run(20);
        Assert.Equal(shown, range.Shown.Count);
    }

    [Fact]
    public void A_client_that_stood_still_does_not_make_up_for_the_rounds_it_missed()
    {
        var range = new Range(Thompson, 2);
        range.Press();
        range.Run(3);
        Assert.Equal(2, range.Shown.Count);
        range.Hang(60);
        range.Run(10);
        Assert.Equal(2, range.Shown.Count);
    }
}
