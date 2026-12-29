using Anomaly.Client.Shared;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using static Anomaly.Core.Tg.Builtins;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV1730 through the real server with a headless client, on the fixture tests/fixtures/maps/t2/multiz (two linked levels, a 3 x 3 room each,
/// open space at (3, 3, 2)): standing under the hole Alice examines a floor turf of the level above with Shift+click; under the solid floor
/// beside it she cannot, since she does not see it (tg's run_examinate drops a turf out of view).
/// </summary>
public class ExamineAcrossLevelsGameplayTests
{
    [Theory]
    [InlineData(3, 3, true)]  // under the hole: the upper floor is in view
    [InlineData(2, 2, false)] // under the upper floor: it is not
    public void ATurfOfTheLevelAboveIsExaminedOnlyWhereItIsSeenThroughTheOpenSpace(int x, int y, bool examined)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 24, TimeoutSteps = 2000 }, MapJoinTests.MapConfig("multiz", ReachUpGameplayTests.Fixture()), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        foreach ((int toX, int toY) in new[] { (4, 4), (x, y) }) // (put straight onto the tile beside hers on the other level she would stand at its edge, from where she sees the floor)
        {
            using (w.World.Enter())
                Waiting.NoSleep(w.MobOf(alice).forceMove(locate(toX, toY, 1)));
            w.Run(20);
        }
        var chat = new List<ServerText>();
        alice.Client.ServerTextReceived += chat.Add;
        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Turf, 0, 4, 3, 2, 16, 16), ClickButton.Left, ClickModifiers.Shift));
        w.Run(20);
        Assert.Equal(examined, chat.Any(t => t.Html != null && t.Html.Contains("boxed_message", StringComparison.Ordinal)));
    }
}
