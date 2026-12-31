using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// What covers a player's eyes reaches the own client (<see cref="EyeCover"/>), which draws the view from inside it: a space helmet while it
/// is worn, a security helmet's visor while it is down, a MODsuit's helmet while it is sealed, glasses beside a helmet.
/// </summary>
public class EyeCoverGameplayTests
{
    private const int Second = 20;

    // a table that names every type, so that the test sees which one arrived
    private static readonly VisorLooks Looks = VisorLooks.Parse("""
        {
          "looks": { "space": { "picture": "space" }, "plasma": { "picture": "plasma" }, "sec": { "picture": "sec" }, "mod": { "picture": "mod" }, "shades": { "picture": "shades" } },
          "items": {
            "/obj/item/clothing/head/helmet": "sec", "/obj/item/clothing/head/helmet/space": "space", "/obj/item/clothing/head/helmet/space/plasmaman": "plasma",
            "/obj/item/clothing/head/mod/civilian": "mod", "/obj/item/clothing/glasses/sunglasses": "shades"
          }
        }
        """, new List<string>());

    [Fact]
    public void The_client_learns_what_covers_the_own_eyes_and_when_it_no_longer_does()
    {
        using var w = new RealHeadlessWorld(config: new ServerConfig
        {
            Seed = 17031, RoomWidth = 32, RoomHeight = 32, RoomLayout = TestRoomLayout.Classic, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        w.Run(10);
        var view = new VisorView();

        void Do(Action a)
        {
            using (w.World.Enter())
                a();
        }
        T Wear<T>(float slot) where T : obj_item
        {
            T item = null;
            Do(() =>
            {
                item = Dm.@new<T>(me.loc);
                Waiting.Detach(me.equip_to_slot_if_possible(item, slot));
            });
            w.Run(Second);
            return item;
        }
        void TakeOff(obj_item item)
        {
            Do(() => Waiting.Detach(me.dropItemToGround(item, force: 1f)));
            w.Run(Second);
        }
        string Seen(int slot)
        {
            view.Update(alice.Session.Replica, Looks, 10f);
            view.Update(alice.Session.Replica, Looks, 10f); // the one before may have had to go off first
            return view.Slots[slot].Look?.Picture;
        }
        const int glasses = 0, head = 2;

        Assert.Null(Seen(head));
        var space = Wear<obj_item_clothing_head_helmet_space>(ITEM_SLOT_HEAD);
        Assert.Equal("space", Seen(head));
        var shades = Wear<obj_item_clothing_glasses_sunglasses>(ITEM_SLOT_EYES);
        Assert.Equal("shades", Seen(glasses));
        TakeOff(space);
        Assert.Equal((null, "shades"), (Seen(head), Seen(glasses)));
        TakeOff(shades);
        Assert.Null(Seen(glasses));

        var plasma = Wear<obj_item_clothing_head_helmet_space_plasmaman>(ITEM_SLOT_HEAD);
        Assert.Equal("plasma", Seen(head));
        TakeOff(plasma);

        var sec = Wear<obj_item_clothing_head_helmet_sec>(ITEM_SLOT_HEAD);
        Assert.Equal("sec", Seen(head));
        Do(() => Waiting.Detach(sec.click_alt(me)));
        w.Run(5);
        Assert.Null(Seen(head));
        Do(() => Waiting.Detach(sec.click_alt(me)));
        w.Run(5);
        Assert.Equal("sec", Seen(head));
        TakeOff(sec);

        if (me.back is obj_item bag)
            TakeOff(bag);
        var mod = Wear<obj_item_mod_control_pre_equipped_civilian>(ITEM_SLOT_BACK);
        Assert.Same(mod, me.back);
        Do(() => Waiting.Detach(mod.quick_deploy(me)));
        w.Run(3 * Second);
        Assert.IsType<obj_item_clothing_head_mod>(me.head);
        Assert.Null(Seen(head)); // unfolded, its visor still open
        Do(() => Waiting.Detach(mod.toggle_activate(me)));
        w.Run(15 * Second);
        Assert.Equal("mod", Seen(head));
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }
}
