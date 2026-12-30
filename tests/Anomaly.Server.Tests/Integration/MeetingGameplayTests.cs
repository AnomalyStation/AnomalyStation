using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// People among each other through the real server, each with a client that predicts: where the others will be when the own step is made is guessed from how they walk
/// (docs/ai/specs/real-3d-bodies.md), so one who walks behind, beside or into another is not put back.
/// </summary>
public class MeetingGameplayTests(ITestOutputHelper output)
{
    private static (RealHeadlessWorld W, List<RealHeadlessWorld.Player> Players) People(int latency, params (int X, int Y)[] places)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player first, _) = BoxCollisionGameplayTests.Scene(latency, places[0].X, places[0].Y);
        var players = new List<RealHeadlessWorld.Player> { first };
        for (int i = 1; i < places.Length; i++)
        {
            RealHeadlessWorld.Player p = w.Join("Bob" + (char)('A' + i), inputBufferTarget: latency > 0 ? 2 : 1);
            mob_living me = w.MobOf(p);
            using (w.World.Enter())
            {
                GlobalProcs.ADD_TRAIT(me, TRAIT_GODMODE, "test");
                Waiting.NoSleep(me.forceMove(locate(places[i].X, places[i].Y, 1)));
            }
            players.Add(p);
        }
        w.Run(2 * latency + 30);
        return (w, players);
    }

    // The corrections of these players from now on, and how far they were off, metres.
    private static Func<(int Count, double Metres)> Corrections(params IEnumerable<RealHeadlessWorld.Player> players)
    {
        (int count, double metres) = (0, 0);
        foreach (RealHeadlessWorld.Player p in players)
            p.Session.Prediction.Corrected += r => (count, metres) = (count + 1, metres + r.ErrorTiles * 2);
        return () => (count, metres);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(4, true)]
    [InlineData(0, false)]
    [InlineData(4, false)]
    public void One_who_runs_right_behind_another_is_not_put_back(int latency, bool elderLeads)
    {
        (RealHeadlessWorld w, List<RealHeadlessWorld.Player> all) = People(latency, elderLeads ? (8, 12) : (7, 12), elderLeads ? (7, 12) : (8, 12));
        using (w)
        {
            (RealHeadlessWorld.Player ahead, RealHeadlessWorld.Player behind) = elderLeads ? (all[0], all[1]) : (all[1], all[0]);
            behind.Yaw = ahead.Yaw = -Math.PI / 2;
            behind.Keys = MoveKeys.Forward; // up to the other's back
            w.Run(20);
            Func<(int Count, double Metres)> corrected = Corrections(all);
            ahead.Keys = MoveKeys.Forward;
            w.Run(26);
            behind.Keys = ahead.Keys = MoveKeys.None;
            w.Run(2 * latency + 10);
            MotionState one = w.ServerState(ahead), two = w.ServerState(behind);
            output.WriteLine($"apart {(one.X - two.X) / 128.0:0.00} m, {corrected().Count} corrections, {corrected().Metres:0.00} m");
            Assert.True(one.X > 11 * 256, "they ran");
            Assert.InRange(corrected().Count, 0, 8); // (one in every tick when the other is taken for where it was)
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void People_who_jostle_in_a_room_are_hardly_put_back(int latency)
    {
        (RealHeadlessWorld w, List<RealHeadlessWorld.Player> all) = People(latency, (8, 9), (12, 9), (8, 12), (12, 12), (8, 15), (12, 15), (10, 10), (10, 14));
        using (w)
        {
            var random = new Random(5);
            Func<(int Count, double Metres)> corrected = Corrections(all);
            for (int leg = 0; leg < 60; leg++)
            {
                foreach (RealHeadlessWorld.Player p in all.Where(_ => random.Next(2) == 0))
                {
                    p.Yaw = random.NextDouble() * 2 * Math.PI - Math.PI;
                    p.Keys = random.Next(6) == 0 ? MoveKeys.None : MoveKeys.Forward;
                }
                w.Run(10);
            }
            output.WriteLine($"{corrected().Count} corrections, {corrected().Metres:0.0} m, in {60 * 10 * all.Count / 20} s of walking");
            Assert.InRange(corrected().Count, 0, latency == 0 ? 40 : 70);
            Assert.InRange(corrected().Metres, 0, latency switch { 0 => 2.5, 2 => 12, _ => 18 });
        }
    }
}
