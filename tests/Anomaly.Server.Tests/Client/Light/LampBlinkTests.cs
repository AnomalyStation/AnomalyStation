using Anomaly.Client.Shared.Light;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>A flickering lamp's light follows its glow: up while the glow shows, down to the residue while it is out (<see cref="LampBlink"/>).</summary>
public class LampBlinkTests
{
    private static double Run(LampBlink blink, double shown, double seconds)
    {
        double level = 0;
        for (double t = 0; t < seconds; t += 1 / 60.0)
            level = blink.Step(shown, 1 / 60.0);
        return level;
    }

    [Fact]
    public void TheLightRisesWithTheGlowAndFallsToTheResidueWithoutIt()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            var blink = new LampBlink(seed);
            double lit = Run(blink, 1, 0.5);
            Assert.InRange(lit, 0.3, 1.0);
            double dark = Run(blink, 0, 1.5);
            Assert.InRange(dark, LampBlink.Residue - 0.001, LampBlink.Residue + 0.001);
        }
    }

    [Fact]
    public void NeitherComesOnNorGoesOutAtOnce()
    {
        var blink = new LampBlink(3);
        Assert.InRange(blink.Step(1, 1 / 60.0), 0.05, 0.5); // a frame after the glow shows: warming up
        Run(blink, 1, 0.5);
        double lit = blink.Step(1, 1 / 60.0);
        Assert.InRange(blink.Step(0, 1 / 60.0), lit * 0.6, lit); // a frame after it goes out: still glowing
    }

    [Fact]
    public void AfterTheFlickerTheLampComesBackToItsWholeLight()
    {
        var blink = new LampBlink(5);
        Run(blink, 0, 0.3);
        double level = 0;
        for (int i = 0; i < 60; i++)
            level = blink.Step(1, 1 / 60.0, steady: true);
        Assert.True(level > 0.98);
    }

    [Fact]
    public void EachStrikeHasItsOwnStrength()
    {
        var blink = new LampBlink(7);
        var levels = new HashSet<int>();
        for (int i = 0; i < 10; i++)
        {
            levels.Add((int)(Run(blink, 1, 0.4) * 100));
            Run(blink, 0, 0.2);
        }
        Assert.True(levels.Count > 3);
    }
}
