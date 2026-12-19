using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Controls;

/// <summary>DV1722: the swap-held-items key, the port verb <see cref="ClientSeam.SwapHeldVerb"/>, in a booted toy room.</summary>
public class SwapHeldTests
{
    private const int Second = 20;

    private static (AudioRoom R, mob_living_carbon_human Bob, object Active, object Other) Room()
    {
        var r = new AudioRoom(9, 9);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        r.Step(Second);
        return (r, bob, r.In(() => (object)bob.active_hand_index), r.In(() => bob.get_inactive_hand_index()));
    }

    private static T HoldIn<T>(AudioRoom r, mob_living_carbon_human who, object hand) where T : obj_item
    {
        T item = r.In(() => Dm.@new<T>(who.loc));
        r.Step(2);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(who.put_in_hand(item, hand)))));
        return item;
    }

    private static void Swap(AudioRoom r, mob who)
    {
        r.Command(() => ClientSeam.RunVerb(who.client, ClientSeam.SwapHeldVerb));
        r.Step(2);
    }

    private static object In(AudioRoom r, mob who, object hand) => r.In(() => who.get_item_for_held_index(hand));

    [Fact]
    public void TwoItemsChangeHandsAndTheActiveHandStays()
    {
        var (r, bob, active, other) = Room();
        var pen = HoldIn<obj_item_pen>(r, bob, active);
        var crowbar = HoldIn<obj_item_crowbar>(r, bob, other);
        Swap(r, bob);
        Assert.Same(crowbar, In(r, bob, active));
        Assert.Same(pen, In(r, bob, other));
        Assert.Equal(active, r.In(() => (object)bob.active_hand_index));
        Swap(r, bob);
        Assert.Same(pen, In(r, bob, active));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void OneItemMovesToTheEmptyHand()
    {
        var (r, bob, active, other) = Room();
        var pen = HoldIn<obj_item_pen>(r, bob, active);
        Swap(r, bob);
        Assert.Null(In(r, bob, active));
        Assert.Same(pen, In(r, bob, other));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnItemThatCannotBeLetGoKeepsBothWhereTheyWere()
    {
        var (r, bob, active, other) = Room();
        var glued = HoldIn<obj_item_pen>(r, bob, active);
        var crowbar = HoldIn<obj_item_crowbar>(r, bob, other);
        r.In(() => ADD_TRAIT(glued, TRAIT_NODROP, "test"));
        Swap(r, bob);
        Assert.Same(glued, In(r, bob, active));
        Assert.Same(crowbar, In(r, bob, other));
        r.AssertNoRuntimes();
    }
}
