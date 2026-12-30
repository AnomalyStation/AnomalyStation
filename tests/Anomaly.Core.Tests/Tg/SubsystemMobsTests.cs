using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tests.Tg.Wave4.Integration;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tests.Tg;

/// <summary>DV2022: the Life of a crowd is spread over the ticks of SSmobs' cycle, and nobody lives twice in one or is left out.</summary>
public class SubsystemMobsTests
{
    [Fact]
    public void ACrowdLivesOverSeveralTicks()
    {
        var r = new T2Room();
        var lives = Enumerable.Range(0, 60).Select(_ => new List<long>()).ToArray();
        r.Command(() =>
        {
            for (int i = 0; i < lives.Length; i++)
            {
                List<long> mine = lives[i];
                Toy.On(r.Dummy(3 + i % 10, 3 + i / 10, name: "man " + i), COMSIG_LIVING_LIFE, "life", 0, act: _ => mine.Add(r.World.Tick));
            }
        });
        r.Step(160);
        Assert.All(lives, mine =>
        {
            Assert.InRange(mine.Count, 3, 5);
            Assert.All(mine.Zip(mine.Skip(1), (one, next) => next - one), gap => Assert.InRange(gap, 35, 45)); // every two seconds, a few ticks sooner or later
        });
        Assert.InRange(lives.SelectMany(mine => mine).GroupBy(at => at).Max(at => at.Count()), 10, 25);
        r.AssertNoRuntimes();
    }
}
