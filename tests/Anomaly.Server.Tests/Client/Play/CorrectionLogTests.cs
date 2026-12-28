using Anomaly.Client.Shared;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

public class CorrectionLogTests
{
    [Fact]
    public void ItSaysWhereAndByHowMuchAndWhatStandsThereOnceForOneCause()
    {
        const string Door = "/obj/machinery/door/firedoor", Tool = "/obj/item/wrench", Far = "/obj/structure/closet";
        var world = new ReplicaWorld();
        world.Apply(Msg.FlatMap(16, 16));
        world.Apply(Msg.Snapshot(10, 0, 0, new[] { Door, Tool, Far }, Msg.State(4, 0, 4, 3), Msg.State(5, 1, 4, 3), Msg.State(6, 2, 7, 3)));
        var log = new CorrectionLog(world);
        MotionState predicted = MotionState.AtTile(3, 3, 1), actual = MotionState.AtTile(4, 3, 1);
        string line = log.Note(100, in predicted, in actual, 1f);
        Assert.Contains("2.00 m at tick 100: predicted (3.00, 3.00, 1)", line);
        Assert.Contains("the server has (4.00, 3.00, 1)", line);
        Assert.Contains(Door + " 0,0", line);
        Assert.DoesNotContain(Tool, line);
        Assert.DoesNotContain(Far, line);
        Assert.Null(log.Note(103, in predicted, in actual, 1f));
        Assert.Null(log.Note(112, in predicted, in actual, 1f)); // (they go on)
        Assert.Contains("2 more since the last", log.Note(140, in predicted, in actual, 0.1f));
    }
}
