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
/// a handheld radio on Common. Alice's ":r" line is one broadcast that every radio in the room receives, so each listener is near three
/// radios, but each client is sent the line once, as tg's chat shows it once. The line is voiced to each listener once from one radio,
/// the second broadcast of the same text is voiced too, and a line said without a radio reaches Bob once, unmarked.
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

        // one broadcast, three radios around each listener: each client gets one radio copy (":r" talks into the radio in the right hand).
        // The line is also said quietly to those near Alice, a direct line that is not a radio copy (tg's REDUCE_RANGE), and is not counted here.
        alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, ":rOver the radio", false));
        w.Run(4 * Second);
        foreach (string name in new[] { "Alice", "Bob", "Carol" })
            Assert.Single(lines[name], m => IsRadioCopy(m, "Over the radio"));
        // the speaker hears her own radio line too, marked as her own (the client hides it while her own-radio preference is off)
        TtsMessage aliceOwn = Assert.Single(lines["Alice"], m => IsRadioCopy(m, "Over the radio"));
        Assert.NotEqual(0, (int)(aliceOwn.Flags & TtsFlags.Own));

        // a second broadcast of the same text is a different message: each listener's radio copy is voiced too
        alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, ":rOver the radio", false));
        w.Run(4 * Second);
        foreach (string name in new[] { "Alice", "Bob", "Carol" })
            Assert.Equal(2, lines[name].Count(m => IsRadioCopy(m, "Over the radio")));
    }

    // A copy the server does not send (its speaker is not a replicated entity, here an abstract mob) must not use up the listener's turn:
    // the listener still gets the copy from the next radio that reaches them.
    [Fact]
    public void A_radio_whose_holder_the_server_does_not_send_leaves_the_listener_their_copy()
    {
        using var w = new RealHeadlessWorld(config: Config(19271));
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
            // Carol's radio is made first, so it leads each listener's list of radios; Carol herself is invisible to the replica
            foreach (mob_living_carbon_human human in new[] { carolMob, aliceMob, bobMob })
            {
                Waiting.NoSleep(human.forceMove(spot));
                Assert.True(Dm.truthy(Waiting.NoSleep(human.put_in_r_hand(Dm.@new<obj_item_radio>(spot)))));
            }
            carolMob.invisibility = INVISIBILITY_ABSTRACT;
        }
        w.Run(Second);

        alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, ":rProbe one", false));
        w.Run(4 * Second);
        foreach (string name in new[] { "Alice", "Bob", "Carol" })
            Assert.Single(lines[name], m => IsRadioCopy(m, "Probe one"));
    }

    // A copy too quiet to hear does not use up the listener's turn: Carol's radio is made first and her speaker stands in thin air (about
    // 10 kPa, so Carol's copy to Bob rounds to loudness 0). Bob, who holds no radio, still gets the audible copy from Alice's radio.
    [Fact]
    public void A_radio_copy_too_quiet_to_hear_leaves_the_listener_the_audible_copy()
    {
        using var w = new RealHeadlessWorld(config: Config(19272));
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
        turf thin, near;
        using (w.World.Enter())
        {
            thin = (turf)locate(5, 5, 1);
            near = (turf)locate(7, 5, 1);
            Waiting.NoSleep(carolMob.forceMove(thin));
            Assert.True(Dm.truthy(Waiting.NoSleep(carolMob.put_in_r_hand(Dm.@new<obj_item_radio>(thin)))));
            Waiting.NoSleep(aliceMob.forceMove(near));
            Assert.True(Dm.truthy(Waiting.NoSleep(aliceMob.put_in_r_hand(Dm.@new<obj_item_radio>(near)))));
            Waiting.NoSleep(bobMob.forceMove(near)); // Bob holds no radio
        }
        w.Run(Second);

        // The tile holds only 10.5 mol of oxygen (about 10.2 kPa), so a copy from Carol's radio rounds to loudness 0. The moles list is
        // replaced whole: set_gas alone left the room's other gases in it.
        using (w.World.Enter())
        {
            var air = (datum_gas_mixture)Waiting.NoSleep(thin.return_air());
            air.moles = Dm.list(Dm.kv(GAS_O2, 10.5f));
        }
        alice.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Say, ":rProbe one", false));
        w.Run(4 * Second);
        TtsMessage heard = Assert.Single(lines["Bob"], m => IsRadioCopy(m, "Probe one"));
        Assert.True(heard.Volume > 0, $"Bob's radio copy is silent (loudness {heard.Volume})");
    }
}
