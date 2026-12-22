using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Battlecruiser;

/// <summary>
/// The highlander (antagonists/highlander/, admin/verbs/highlander_datum.dm): the antagonist's kilt, claymore and traits, and the
/// controller turning every living player into one.
/// </summary>
public class HighlanderTests
{
    private static AudioRoom Room(ulong seed) => new(9, 7, seed: seed);

    [Fact]
    public void The_antagonist_equips_a_kilt_a_claymore_and_the_highlander_traits()
    {
        var r = Room(19990);
        var bob = r.Join(4, 4, "Bob");
        r.In(() => Waiting.NoSleep(bob.mind.add_antag_datum(typeof(datum_antagonist_highlander))));
        r.Step(Second);
        r.In(() =>
        {
            Assert.IsType<obj_item_clothing_under_costume_kilt_highlander>(bob.w_uniform);
            Assert.IsType<obj_item_clothing_head_beret_highlander>(bob.head);
            Assert.True(Dm.locate<obj_item_claymore_highlander>(bob.contents) != null);
            Assert.True(HAS_TRAIT(bob, TRAIT_NOBREATH));
            var antag = bob.mind.has_antag_datum(typeof(datum_antagonist_highlander)) as datum_antagonist_highlander;
            Assert.Equal(2, Dm.length(antag.objectives));
        });
    }

    [Fact]
    public void Removing_the_antagonist_removes_its_traits()
    {
        var r = Room(19991);
        var bob = r.Join(4, 4, "Bob");
        r.In(() => Waiting.NoSleep(bob.mind.add_antag_datum(typeof(datum_antagonist_highlander))));
        r.In(() => Waiting.NoSleep(bob.mind.remove_antag_datum(typeof(datum_antagonist_highlander))));
        r.In(() => Assert.False(HAS_TRAIT(bob, TRAIT_NOBREATH)));
    }

    [Fact]
    public void The_controller_makes_every_living_player_a_highlander()
    {
        var r = Room(19992);
        var bob = r.Join(3, 4, "Bob");
        var carol = r.Join(5, 4, "Carol");
        r.In(() => GLOB.highlander_controller = Dm.@new<datum_highlander_controller>());
        r.Step(Second);
        r.In(() =>
        {
            Assert.True(Dm.truthy(bob.mind.has_antag_datum(typeof(datum_antagonist_highlander))));
            Assert.True(Dm.truthy(carol.mind.has_antag_datum(typeof(datum_antagonist_highlander))));
        });
    }
}
