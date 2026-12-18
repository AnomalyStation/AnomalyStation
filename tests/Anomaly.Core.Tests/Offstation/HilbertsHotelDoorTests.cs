using System.Text.Json;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Offstation;

/// <summary>
/// The door of a Hilbert's hotel room: an Alt click peeks through it at the hotel item's side and walking away ends the peek, a click
/// asks before sending the player out to the hotel item, and a ghost's click sends the ghost without asking. The hotel item stands in
/// for the sphere here (the rooms themselves are not ported).
/// </summary>
public class HilbertsHotelDoorTests
{
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Bob, turf_closed_indestructible_hoteldoor Door, obj_item_hilbertshotel Sphere) Room(ulong seed)
    {
        var r = new AudioRoom(15, 9, seed: seed);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(6, 4, "Bob");
        var door = r.In(() => (turf_closed_indestructible_hoteldoor)Waiting.NoSleep(locate(7, 4, 1).ChangeTurf(typeof(turf_closed_indestructible_hoteldoor))));
        var sphere = r.In(() => Dm.@new<obj_item_hilbertshotel>(locate(13, 7, 1)));
        r.Step(Second);
        return (r, feed, bob, door, sphere);
    }

    // tgui_alert's AlertModal answered through its window
    private static void Answer(AudioRoom r, mob who, string choice)
    {
        r.Step(4);
        string window = null;
        foreach (TguiOutput o in Take(who))
        {
            if (o.Kind != TguiOutputKind.Message)
                continue;
            using JsonDocument doc = JsonDocument.Parse(o.Json);
            if (doc.RootElement.GetProperty("type").GetString() == "update" && InterfaceOf(doc.RootElement.GetProperty("payload")) == "AlertModal")
                window = o.WindowId;
        }
        Assert.NotNull(window);
        Act(r, who, window, "choose", ("choice", choice));
    }

    [Fact]
    public void An_alt_click_peeks_through_the_door_and_walking_away_ends_the_peek()
    {
        var (r, feed, bob, door, sphere) = Room(20970);
        r.In(() => door.parentSphere = sphere);
        r.In(() => Waiting.NoSleep(door.click_alt(bob)));
        r.Step(2);
        Assert.True(feed.Any("You peek through the door's bluespace peephole"));
        r.In(() =>
        {
            Assert.Same(sphere, bob.client.eye);
            Assert.Contains(bob, Dm.each<mob>(door.peeking_users));
            Assert.Single(Dm.each<datum_action_peephole_cancel>(bob.actions));
        });

        r.In(() => Waiting.NoSleep(bob.forceMove(locate(3, 4, 1)))); // away from the door
        r.Step(4);
        Assert.True(feed.Any("You move away from the peephole"));
        r.In(() =>
        {
            Assert.Empty(Dm.each<datum_action_peephole_cancel>(bob.actions));
            Assert.Empty(Dm.each<mob>(door.peeking_users));
            Assert.NotSame(sphere, bob.client.eye);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_click_asks_before_leaving_and_a_door_without_a_hotel_refuses()
    {
        var (r, feed, bob, door, sphere) = Room(20971);
        r.In(() => Waiting.Detach(door.attack_hand(bob)));
        r.Step(2);
        Assert.True(feed.Any("The door seems to be malfunctioning"));

        r.In(() => door.parentSphere = sphere);
        r.In(() => Waiting.Detach(door.attack_hand(bob)));
        Answer(r, bob, "Stay");
        r.Step(4);
        r.In(() => Assert.Equal(6, bob.x));
        r.In(() => Waiting.Detach(door.attack_hand(bob)));
        Answer(r, bob, "Leave");
        r.Step(4);
        r.In(() => Assert.Equal(sphere.loc, bob.loc));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_ghost_goes_through_the_door_to_the_hotel_item_without_asking()
    {
        var (r, _, bob, door, sphere) = Room(20972);
        r.In(() => door.parentSphere = sphere);
        r.Command(() => bob.ghostize(FALSE));
        r.Step(2);
        mob_dead_observer ghost = r.In(() => Dm.each<mob_dead_observer>(Dm.world).First(g => g.client != null));
        r.In(() => Waiting.NoSleep(door.attack_ghost(ghost)));
        r.Step(2);
        r.In(() => Assert.Equal(get_turf(sphere), get_turf(ghost)));
        r.AssertNoRuntimes();
    }
}
