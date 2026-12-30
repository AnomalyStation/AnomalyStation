using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The move-pulled key (tg's empty-hand click on a floor while pulling, <c>Move_Pulled</c>) through the real server: the pulled thing goes to the very point under the crosshair,
/// round the one who pulls it, until something is in its way.
/// </summary>
public class MovePulledGameplayTests
{
    private sealed class Room : IDisposable
    {
        public readonly RealHeadlessWorld W = new(new LoopbackOptions { Seed = 31, TimeoutSteps = 2000 },
            new ServerConfig { Seed = 7, RoomWidth = 16, RoomHeight = 9, RoomLayout = TestRoomLayout.Classic, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 0.5f }, strict: false);
        public readonly RealHeadlessWorld.Player Alice;
        public readonly mob_living_carbon_human Mob;
        public readonly atom_movable Pulled;

        /// <summary>She stands on (8, 5) and pulls what is on the tile (<paramref name="x"/>, <paramref name="y"/>).</summary>
        public Room(int x, int y, bool person = false)
        {
            Alice = W.Join("Alice");
            W.Run(20);
            Mob = (mob_living_carbon_human)W.MobOf(Alice);
            using (W.World.Enter())
            {
                Waiting.NoSleep(Mob.forceMove(locate(8, 5, 1)));
                Pulled = person ? Dm.@new<mob_living_carbon_human>(locate(x, y, 1)) : Dm.@new<obj_structure_closet_crate>(locate(x, y, 1));
            }
            W.Run(5);
            using (W.World.Enter())
                Waiting.NoSleep(Mob.start_pulling(Pulled));
            W.Run(25); // (tg's CLICK_CD_GRABBING: no click for a second)
        }

        /// <summary>The key's click: on the own tile, with the crosshair at a point (tiles, and metres over the floor).</summary>
        public void Bring(double x, double y, double lift = 0)
        {
            (double eastE, double northE, double upE) = ((8 - 0.5) * 2, (5 - 0.5) * 2, WorldScale.DefaultEyeHeight);
            (double de, double dn, double du) = ((x - 0.5) * 2 - eastE, (y - 0.5) * 2 - northE, lift - upE);
            double far = Math.Sqrt(de * de + dn * dn + du * du);
            Assert.True(Alice.Session.Click(new ClickTarget(TargetKind.Turf, 0, 8, 5, 1, 16, 16), ClickButton.Left, ClickModifiers.None,
                PlaySession.AimOf(new PickRay(eastE, northE, upE, 1, de / far, dn / far, du / far, 10))));
        }

        public (double X, double Y) At => (LooseThing.At(W, Pulled).X / 256.0, LooseThing.At(W, Pulled).Y / 256.0);

        public void Dispose() => W.Dispose();
    }

    [Theory]
    [InlineData(8.8, 5.0, false)] // on her other side
    [InlineData(8.7, 5.4, true)]
    [InlineData(7.0, 5.9, false)]
    [InlineData(9.4, 5.4, false)] // farther off than a hand reaches
    public void ThePulledThingGoesToThePointUnderTheCrosshairAndRoundWhoPullsIt(double x, double y, bool person)
    {
        using var r = new Room(7, 5, person);
        MotionState stood = r.W.ServerState(r.Alice);
        (long corrected, long snapped) = (r.Alice.Counters.Corrections, r.Alice.Counters.Snaps);
        r.Bring(x, y);
        double nearest = 9, fastest = 0;
        (double X, double Y) was = r.At;
        int moving = 0;
        r.W.Run(40, _ =>
        {
            (double X, double Y) now = r.At;
            double step = Math.Sqrt((now.X - was.X) * (now.X - was.X) + (now.Y - was.Y) * (now.Y - was.Y));
            (nearest, fastest, was) = (Math.Min(nearest, Math.Sqrt((now.X - 8) * (now.X - 8) + (now.Y - 5) * (now.Y - 5))), Math.Max(fastest, step), now);
            moving += step > 0 ? 1 : 0;
        });
        Assert.True(Math.Abs(was.X - x) < 0.02 && Math.Abs(was.Y - y) < 0.02, $"it stands at {was.X:0.00}, {was.Y:0.00}");
        Assert.InRange(nearest * 2, person ? 0.65 : 0.8, 2.1); // (metres: beside her, not through her)
        Assert.InRange(fastest * 2, 0.05, 0.4); // as fast as she walks, not at once
        Assert.InRange(moving, 3, 25);
        Assert.Equal((stood.X, stood.Y), (r.W.ServerState(r.Alice).X, r.W.ServerState(r.Alice).Y));
        using (r.W.World.Enter())
            Assert.Same(r.Pulled, r.Mob.pulling);
        Assert.Equal((corrected, snapped), (r.Alice.Counters.Corrections, r.Alice.Counters.Snaps));
    }

    [Fact]
    public void ItGoesAsFarAsThePullLastsAndStops()
    {
        using var r = new Room(8, 6);
        r.Bring(8, 8, 1.6); // over her eyes: nowhere on the floor
        r.W.Run(40);
        Assert.InRange((r.At.Y - 5) * 2, 3.0, 3.6);
        Assert.Equal(8, r.At.X, 2);
        using (r.W.World.Enter())
            Assert.Same(r.Pulled, r.Mob.pulling);
    }

    [Fact]
    public void ItStopsBeforeWhatStandsInItsWay()
    {
        using var r = new Room(8, 6);
        using (r.W.World.Enter())
            _ = Dm.@new<obj_structure_closet>(locate(9, 6, 1));
        r.W.Run(5);
        r.Bring(9.3, 6);
        r.W.Run(20);
        (double x, double y) = r.At;
        Assert.InRange(x, 8.4, 8.65);
        r.W.Run(20);
        Assert.Equal((x, y), r.At);
    }

    [Fact]
    public void WhenShePullsItOnItFollowsHerAgain()
    {
        using var r = new Room(7, 5);
        r.Bring(9.4, 5.4);
        r.W.Run(3);
        r.Alice.Yaw = Math.PI / 2; // west
        r.Alice.Keys = MoveKeys.Forward;
        r.W.Run(25);
        r.Alice.Keys = MoveKeys.None;
        r.W.Run(5);
        float rope = LooseThing.Rope(r.Alice, r.Pulled.dm_id);
        Assert.InRange(LooseThing.Apart(r.W, r.Mob, r.Pulled), rope - 0.1f, rope + 0.6f);
        Assert.True(r.At.X < 8, $"it is at {r.At.X:0.00}, she at {r.W.ServerState(r.Alice).X / 256.0:0.00}");
    }
}
