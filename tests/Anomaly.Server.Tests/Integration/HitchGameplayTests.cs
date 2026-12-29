using Anomaly.Client.Shared;
using Anomaly.Core.Motion;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// A client that hangs for a moment (a long frame) and a server that does (a long tick): the one who walks is not set back by either, and soon
/// after the server has as few of the client's frames waiting as before.
/// </summary>
public class HitchGameplayTests
{
    public enum Gait { Straight, Turning, Starting, Stopping }

    [Theory]
    [InlineData(0, Gait.Straight)]
    [InlineData(0, Gait.Turning)]
    [InlineData(0, Gait.Starting)]
    [InlineData(0, Gait.Stopping)]
    [InlineData(2, Gait.Straight)]
    [InlineData(2, Gait.Turning)]
    [InlineData(2, Gait.Starting)]
    [InlineData(2, Gait.Stopping)]
    public void AHangOfTheClientOrTheServerSetsNobodyBack(int latency, Gait gait)
    {
        foreach ((int client, int server) in new[] { (1, 0), (4, 0), (10, 0), (0, 1), (0, 4), (0, 12), (4, 2), (8, 4) })
        {
            (List<float> errors, int settled) = Run(latency, client, server, gait);
            string what = $"client {client}, server {server}: {string.Join(' ', errors.Select(e => $"{e * 2:0.00}"))} m, settled after {settled}";
            Assert.True(errors.Count == 0, what);
            Assert.True(settled >= 0 && settled <= 20 + 4 * server, what);
        }
    }

    // (the errors of the corrections in a run, and after how many ticks the server's queue was back at its target)
    private static (List<float> Errors, int Settled) Run(int latency, int client, int server, Gait gait)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, _) = BoxCollisionGameplayTests.Scene(latency, 10, 7);
        using (w)
        {
            var errors = new List<float>();
            p.Session.Prediction.Mispredicted += (_, _, tiles) => errors.Add(tiles);
            p.Yaw = 0;
            p.Keys = gait == Gait.Starting ? MoveKeys.None : MoveKeys.Forward;
            w.Run(20);
            errors.Clear();
            w.HangClients(client);
            // what the player did meanwhile shows in the first frame after
            if (gait == Gait.Turning)
                p.Yaw = 0.8;
            else if (gait != Gait.Straight)
                p.Keys = gait == Gait.Starting ? MoveKeys.Forward : MoveKeys.None;
            w.HangServer(server);
            int settled = -1, target = latency > 0 ? 2 : 1;
            for (int i = 0; i < 90; i++)
            {
                w.Run(1);
                if (i == 12)
                    p.Keys = MoveKeys.None;
                if (Math.Abs(p.Session.Prediction.BufferDepth - target) > 1)
                    settled = -1;
                else if (settled < 0)
                    settled = i;
            }
            MotionState there = w.ServerState(p), here = p.Session.Prediction.Predicted;
            Assert.Equal((there.X, there.Y, there.Z), (here.X, here.Y, here.Z));
            return (errors, settled);
        }
    }
}
