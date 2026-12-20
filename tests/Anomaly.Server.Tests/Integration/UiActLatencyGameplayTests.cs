using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// A window's button press is applied on the first tick after it arrives, not after its movement frame leaves the server's jitter buffer:
/// over a connection of three ticks each way with an input buffer kept four frames deep, a signaler's frequency button changes the
/// frequency four ticks after the press (it took about three ticks more while the press waited for its frame).
/// </summary>
public class UiActLatencyGameplayTests(ITestOutputHelper output)
{
    private const int Latency = 3;

    [Fact]
    public void A_window_button_press_does_not_wait_in_the_input_buffer()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 7, TimeoutSteps = 4000, MinLatencySteps = Latency, MaxLatencySteps = Latency }, strict: false);
        var p = w.Join("Bob", inputBufferTarget: 4);
        var me = w.MobOf(p);
        obj_item_assembly_signaler signaler;
        using (w.World.Enter())
        {
            signaler = Dm.@new<obj_item_assembly_signaler>(me.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(me.put_in_hands(signaler))));
            Waiting.Detach(signaler.attack_self(me));
        }
        w.Run(60);
        UiWindowState window = p.Session.Replica.UiWindows.Values.First(v => v.Interface == "Signaler");
        for (int round = 0; round < 4; round++)
        {
            float? old = In(w, () => signaler.frequency);
            long sent = w.World.Tick;
            Assert.True(p.Session.UiAct(window.Window, "freq", UiValue.ObjectOf(("freq", UiValue.Of(round % 2 == 0 ? "144.9" : "145.3")))));
            long applied = -1;
            w.Run(30, _ =>
            {
                if (applied < 0 && In(w, () => signaler.frequency) != old)
                    applied = w.World.Tick - sent;
            });
            output.WriteLine($"round {round}: applied after {applied} ticks");
            Assert.InRange(applied, 1, Latency + 1);
        }
    }

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }
}
