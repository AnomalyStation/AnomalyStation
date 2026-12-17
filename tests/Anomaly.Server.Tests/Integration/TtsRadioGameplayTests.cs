using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// D308 (tg's play_queued_radio) through the real server in a small generated room: Alice, Bob and Carol stand on one tile, each holding
/// a handheld radio on Common. Alice's ";" line is one broadcast that every radio in the room receives, so Bob is near three radios
/// (Alice's, Carol's and his own), but his client is sent the line once, as tg's chat shows it once. The line is voiced to each listener
/// once from one radio, the second broadcast of the same text is voiced too, and a line said without a radio reaches Bob once, unmarked.
/// </summary>
public sealed class TtsRadioGameplayTests
{
    private const int Second = 20;

    private static ServerConfig Config(ulong seed) => new()
    {
        Seed = seed, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
    };

    // An open floor tile of the test room (its floor is turf_open_indestructible) with nothing dense on it.
    private static bool Clear(turf t) => t is turf_open && !Dm.truthy(t.density)
        && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density));

    private static turf FirstClearFloor()
    {
        for (int y = 1; y <= Dm.num(world.maxy); y++)
        {
            for (int x = 1; x <= Dm.num(world.maxx); x++)
            {
                if (locate(x, y, 1) is turf t && Clear(t))
                    return t;
            }
        }
        throw new InvalidOperationException("no clear floor in the room");
    }

    // A line of that text marked as a radio broadcast (not the speaker's own voice).
    private static bool IsRadioCopy(TtsMessage m, string text) => m.Text.Contains(text, StringComparison.Ordinal) && (m.Flags & TtsFlags.Radio) != 0;

    [Fact]
    public void A_radio_line_reaches_each_listener_once_however_many_radios_hear_it()
    {
        using var w = new RealHeadlessWorld(config: Config(19270));
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        RealHeadlessWorld.Player carol = w.Join("Carol");
        var lines = new Dictionary<string, List<TtsMessage>> { ["Alice"] = new(), ["Bob"] = new(), ["Carol"] = new() };
        foreach (RealHeadlessWorld.Player p in new[] { alice, bob, carol })
        {
            string name = p.Name;
            p.Client.TtsReceived += m => lines[name].Add(m);
        }
        w.Run(4 * Second);

        var aliceMob = (mob_living_carbon_human)w.MobOf(alice);
        var bobMob = (mob_living_carbon_human)w.MobOf(bob);
        var carolMob = (mob_living_carbon_human)w.MobOf(carol);
        using (w.World.Enter())
        {
            turf spot = FirstClearFloor();
            foreach (mob_living_carbon_human human in new[] { aliceMob, bobMob, carolMob })
            {
                Waiting.NoSleep(human.forceMove(spot));
                Assert.True(Dm.truthy(Waiting.NoSleep(human.put_in_r_hand(Dm.@new<obj_item_radio>(spot)))));
            }
        }
        w.Run(Second);

        // a line said without a radio is voiced to Bob once, as before (not a radio line)
        alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, "Direct words", false));
        w.Run(Second);
        TtsMessage direct = Assert.Single(lines["Bob"], m => m.Text.Contains("Direct words", StringComparison.Ordinal));
        Assert.Equal(0, (int)(direct.Flags & TtsFlags.Radio));

        // one broadcast, three radios around Bob: his client gets one radio copy (":r" talks into the radio in the right hand). The line
        // is also said quietly to those near Alice, a direct line that is not a radio copy (tg's REDUCE_RANGE), and is not counted here.
        alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, ":rOver the radio", false));
        w.Run(4 * Second);
        TtsMessage radio = Assert.Single(lines["Bob"], m => IsRadioCopy(m, "Over the radio"));
        Assert.Equal(TtsFlags.Radio, radio.Flags & TtsFlags.Radio);

        // a second broadcast of the same text is a different message: its radio copy is voiced too
        alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, ":rOver the radio", false));
        w.Run(4 * Second);
        Assert.Equal(2, lines["Bob"].Count(m => IsRadioCopy(m, "Over the radio")));
    }
}
