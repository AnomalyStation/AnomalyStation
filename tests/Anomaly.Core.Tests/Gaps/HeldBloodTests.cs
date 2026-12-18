using System.Collections.Generic;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Gaps;

/// DV1701: an item's blood stain is drawn on its in-hand sprite too, cut to it, and leaves it when washed.
public class HeldBloodTests
{
    private static List<IDmAppearance> HandStains(mob_living_carbon_human h)
    {
        var found = new List<IDmAppearance>();
        void Walk(object o)
        {
            if (o is IDmAppearance a)
            {
                if (a.icon_state == "itemblood")
                    found.Add(a);
                foreach (object inner in Dm.each(a.overlays))
                    Walk(inner);
            }
            else if (o is DmList list)
            {
                foreach (object item in Dm.each(list))
                    Walk(item);
            }
        }
        Walk(h.overlays_standing[HANDS_LAYER]);
        return found;
    }

    [Fact]
    public void ABloodyHeldItemShowsItsStainInHandUntilWashed()
    {
        var r = new AudioRoom(8, 8, seed: 1444);
        mob_living_carbon_human bob = r.Dummy(4, 4);
        r.Step(20);
        r.In(() =>
        {
            var knife = Dm.@new<obj_item_knife_kitchen>(locate(4, 4, 1));
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_hands(knife))));
            Assert.Empty(HandStains(bob));

            // once: a clean item's first blood is drawn (DV1702)
            Waiting.NoSleep(knife.add_mob_blood(bob));
            Assert.Contains("itemblood", System.Linq.Enumerable.Select(Dm.each(knife.overlays), o => (o as IDmAppearance)?.icon_state));
            IDmAppearance stain = Assert.Single(HandStains(bob));
            Assert.Equal(BLEND_INSET_OVERLAY, Dm.num(stain.blend_mode));

            Waiting.NoSleep(knife.wash(CLEAN_TYPE_BLOOD));
            Assert.Empty(HandStains(bob));
        });
        r.AssertNoRuntimes();
    }
}
