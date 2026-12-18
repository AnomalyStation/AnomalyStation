using Anomaly.Client.Shared;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Integration;

/// <summary>Protocol version 119 through the real server: the keys the client sends are the ones a tutorial names (tg's keybinding_message reads them).</summary>
public class KeyLayoutGameplayTests
{
    [Fact]
    public void TheKeysTheClientSendsAreTheOnesTheServerNames()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 20901, TimeoutSteps = 600 }, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        client c;
        using (w.World.Enter())
        {
            c = w.MobOf(alice).client;
            Assert.Equal("Q", ((Anomaly.Core.DmShim.DmList)ClientSeam.KeysOf(c, "drop_item"))[1]); // tg's own key until the client has told its own
        }

        alice.Client.SendKeyLayout(new KeyLayoutMessage(new[] { new KeyLayoutEntry("drop_item", new[] { "CtrlX", "G" }), new KeyLayoutEntry("not a keybinding", new[] { "A" }) }));
        w.Run(10);
        using (w.World.Enter())
        {
            var keys = new List<object>();
            foreach (object key in Anomaly.Core.DmShim.Dm.each(ClientSeam.KeysOf(c, "drop_item")))
                keys.Add(key);
            Assert.Equal(new object[] { "CtrlX", "G" }, keys);
            Assert.Null(ClientSeam.KeysOf(c, "not a keybinding"));
            Assert.Null(ClientSeam.KeysOf(c, "swap_hands")); // the client has not bound it: tg's text for no key
        }
    }
}
