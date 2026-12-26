using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>DV1743: a small creature that flies in tg is drawn over the floor, under the ceiling.</summary>
public class FlyerHeightsTests
{
    [Fact]
    public void A_bee_hovers_and_a_mouse_does_not()
    {
        Assert.InRange(FlyerHeights.Of("/mob/living/basic/bee", "bee", 0.3f), 0.8f, 1.4f);
        Assert.Equal(FlyerHeights.Of("/mob/living/basic/bee", "bee", 0.3f), FlyerHeights.Of("/mob/living/basic/bee/toxin", "bee", 0.3f));
        Assert.True(FlyerHeights.Of("/mob/living/basic/carp/mega", "megacarp", 1f) > 0f);
        Assert.Equal(0f, FlyerHeights.Of("/mob/living/basic/mouse", "mouse", 0.3f));
        Assert.Equal(0f, FlyerHeights.Of("/mob/living/basic/beetle", "beetle", 0.3f)); // a whole path segment, not a prefix of a name
        Assert.Equal(0f, FlyerHeights.Of(null, null, 0.3f));
    }

    [Fact]
    public void A_parrot_flies_and_sits_on_its_perch()
    {
        Assert.True(FlyerHeights.Of("/mob/living/basic/parrot/poly", "parrot_fly", 0.6f) > 0.5f);
        Assert.Equal(0f, FlyerHeights.Of("/mob/living/basic/parrot/poly", "parrot_sit", 0.6f));
    }

    [Fact]
    public void A_flyer_stays_under_the_ceiling()
    {
        foreach (float tall in new[] { 0.3f, 1f, 1.5f, 1.8f })
            Assert.True(FlyerHeights.Of("/mob/living/basic/parrot", "parrot_fly", tall) + tall <= WorldScale.WallHeight - FlyerHeights.UnderCeiling + 0.001f);
        Assert.Equal(0f, FlyerHeights.Of("/mob/living/basic/mining/watcher", "watcher", 3f)); // taller than the room: on the floor
    }
}
