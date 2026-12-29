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
        void Click()
        {
            Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Entity, wrench.dm_id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
            w.Run(20);
        }
        Click();
        Assert.Same(there, wrench.loc);

        alice.Session.DevCommand("reach 9");
        w.Run(10);
        Assert.Equal(2f, alice.Session.Replica.Own.HandReach); // refused: at most 6 m
        alice.Session.DevCommand("reach 2.75");
        w.Run(10);
        Assert.Equal((2.75f, 2.75f), (alice.Session.Replica.Own.HandReach, bob.Session.Replica.Own.HandReach));
        Click();
        Assert.Same(mob, wrench.loc);
    }
}
