using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;

namespace Anomaly.Server.Tests.Integration;

/// <summary>DV2004: how far a hand reaches is the server's setting; the dev command changes it for everybody at once, and every client knows it.</summary>
public class HandReachGameplayTests
{
    [Fact]
    public void TheDevCommandChangesTheReachForEverybodyAndEveryClientLearnsIt()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 31, TimeoutSteps = 2000 }, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice"), bob = w.Join("Bob");
        var mob = (mob_living_carbon_human)w.MobOf(alice);
        obj_item_wrench wrench;
        turf there;
        using (w.World.Enter())
        {
            Waiting.NoSleep(mob.forceMove(locate(6, 6, 1)));
            there = (turf)locate(7, 7, 1); // the next tile over the corner: 2.7 m from the eye to the wrench
            wrench = Dm.@new<obj_item_wrench>(there);
        }
        w.Run(20);
        Assert.Equal((2f, 2f), (alice.Session.Replica.Own.HandReach, bob.Session.Replica.Own.HandReach));
        bool shown = false;
        void Click()
        {
            shown = false;
            Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Entity, wrench.dm_id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
            shown = alice.Session.Replica.IsHidden(wrench.dm_id);
            w.Run(20);
        }
        Click();
        Assert.Same(there, wrench.loc);
        Assert.False(shown, "out of reach it is not shown in the hand before the server answers");

        alice.Session.DevCommand("reach 9");
        w.Run(10);
        Assert.Equal(2f, alice.Session.Replica.Own.HandReach); // refused: at most 6 m
        alice.Session.DevCommand("reach 2.75");
        w.Run(10);
        Assert.Equal((2.75f, 2.75f), (alice.Session.Replica.Own.HandReach, bob.Session.Replica.Own.HandReach));
        Click();
        Assert.Same(mob, wrench.loc);
        Assert.True(shown, "in reach it is in the hand at once");
        Assert.Equal(0, alice.Session.Guesses.Refused);
    }

    /// <summary>A player who runs sees themselves up to two steps ahead of the server's body: what is in reach from the eye they click from is theirs.</summary>
    [Fact]
    public void ARunnerTakesWhatIsInReachOfTheEyeTheyClickFrom()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 32, TimeoutSteps = 2000 },
            new ServerConfig { Seed = 7, RoomWidth = 16, RoomHeight = 9, RoomLayout = TestRoomLayout.Classic, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 0.5f }, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        mob_living mob = w.MobOf(alice);
        obj_item_wrench wrench;
        using (w.World.Enter())
        {
            Waiting.NoSleep(mob.forceMove(locate(4, 5, 1)));
            wrench = Dm.@new<obj_item_wrench>(locate(10, 5, 1));
        }
        w.Run(20);
        // from an eye over the wrench's row to the nearest point of what the server takes the wrench to be
        double Away(double x) => Math.Sqrt(Math.Pow(Math.Max(0, (10 - x) * 2 - 0.25), 2) + Math.Pow(WorldScale.DefaultEyeHeight - 0.25, 2));
        (bool sent, bool shown, double behind) = (false, false, 0);
        w.AfterFrame = () =>
        {
            (float x, float y, int z) = alice.Session.Prediction.RenderPosition();
            if (sent || Away(x) > alice.Session.Replica.Own.HandReach)
                return;
            sent = true;
            var ray = new PickRay((x - 0.5) * 2, (y - 0.5) * 2, WorldScale.DefaultEyeHeight, z, (10 - x) * 2, 0, -WorldScale.DefaultEyeHeight, 10);
            Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Entity, wrench.dm_id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None, PlaySession.AimOf(ray)));
            shown = alice.Session.Replica.IsHidden(wrench.dm_id);
            behind = Away(w.ServerState(alice).X / 256.0);
        };
        (alice.Yaw, alice.Keys) = (-Math.PI / 2, MoveKeys.Forward); // (east)
        w.Run(60);
        alice.Keys = MoveKeys.None;
        w.Run(10);
        Assert.True(sent && behind > 2.1, $"clicked: {sent}, the server's body {behind:0.00} m off");
        Assert.True(shown, "it is in the hand at once");
        Assert.Same(mob, wrench.loc);
        Assert.Equal(0, alice.Session.Guesses.Refused);
    }
}
