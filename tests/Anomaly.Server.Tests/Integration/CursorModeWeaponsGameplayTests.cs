using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>DV2049: while a player's pointer is free no weapon of theirs acts, and every other click does what it did.</summary>
public class CursorModeWeaponsGameplayTests
{
    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Click(RealHeadlessWorld w, RealHeadlessWorld.Player p, atom target, ClickButton button = ClickButton.Left)
    {
        Assert.True(p.Session.Click(new ClickTarget(TargetKind.Entity, target.dm_id, 0, 0, 0, 16, 18, AimZone.Chest), button, ClickModifiers.None));
        w.Run(30);
    }

    [Fact]
    public void Nothing_shoots_or_hits_while_the_pointer_is_free()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 21, TimeoutSteps = 9000 }, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice"), bob = w.Join("Bob");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        var him = (mob_living_carbon_human)w.MobOf(bob);
        w.Run(10);
        obj_structure_closet_crate crate = null;
        In(w, () =>
        {
            Waiting.NoSleep(me.forceMove(locate(10, 10, 1)));
            Waiting.NoSleep(him.forceMove(locate(11, 10, 1)));
            crate = Dm.@new<obj_structure_closet_crate>(locate(10, 11, 1));
            me.set_combat_mode(TRUE);
            return 0;
        });
        T Held<T>() where T : obj_item => In(w, () =>
        {
            if (me.get_active_held_item() is obj_item old)
                qdel(old);
            var item = Dm.@new<T>(me.loc);
            Waiting.NoSleep(me.put_in_active_hand(item));
            return item;
        });
        float Harm() => In(w, () => Dm.num(him.get_brute_loss()) + Dm.num(him.get_fire_loss()) + Dm.num(him.get_stamina_loss()));

        foreach (bool free in new[] { true, false })
        {
            alice.Session.CursorFree(free);
            w.Run(5);
            In(w, () => { Waiting.NoSleep(him.fully_heal()); return 0; });

            var gun = Held<obj_item_gun_energy_laser>();
            float charge = In(w, () => Dm.num(gun.cell.charge));
            Click(w, alice, him);
            Assert.Equal(free, charge == In(w, () => Dm.num(gun.cell.charge)));
            Assert.Equal(free, Harm() == 0);

            In(w, () => { Waiting.NoSleep(him.fully_heal()); return 0; });
            Held<obj_item_knife_kitchen>();
            Click(w, alice, him);
            Assert.Equal(free, Harm() == 0);
            float whole = In(w, () => Dm.num(crate.get_integrity()));
            Click(w, alice, crate);
            Assert.Equal(free, whole == In(w, () => Dm.num(crate.get_integrity())));

            // the bare hand: a shove needs no combat mode
            In(w, () => { qdel(me.get_active_held_item()); Waiting.NoSleep(him.fully_heal()); me.set_combat_mode(FALSE); return 0; });
            w.Run(5);
            float before = In(w, () => Dm.num(me.next_move));
            Click(w, alice, him, ClickButton.Right);
            Assert.Equal(free, before == In(w, () => Dm.num(me.next_move)));

            // and what is no attack goes on: a crate opens and shuts
            float open = In(w, () => Dm.num(crate.opened));
            Click(w, alice, crate);
            Assert.NotEqual(open, In(w, () => Dm.num(crate.opened)));
            Click(w, alice, crate);
            In(w, () => { me.set_combat_mode(TRUE); return 0; });
        }
    }

    // a held trigger goes on by itself, without a click: it stops with the cursor freed
    [Fact]
    public void A_gun_that_fires_on_by_itself_stops()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 21, TimeoutSteps = 9000 }, strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        w.Run(10);
        var gun = In(w, () =>
        {
            Waiting.NoSleep(me.forceMove(locate(10, 10, 1)));
            var smg = Dm.@new<obj_item_gun_ballistic_automatic_wt550>(me.loc);
            Waiting.NoSleep(me.put_in_active_hand(smg));
            return smg;
        });
        int Rounds() => In(w, () => (int)gun.get_ammo());
        w.Run(20);
        ShotAim aim = PlaySession.AimOf(new PickRay(18, 19, 1.3, 1, 1, 0, 0, 10));
        var far = new ClickTarget(TargetKind.Turf, 0, 16, 10, 1, 16, 16);
        alice.Session.MouseDown(far, ClickButton.Left, ClickModifiers.None, aim, w.Now);
        w.Run(20);
        int fired = Rounds();
        w.Run(20);
        Assert.True(Rounds() < fired, "it fires on");
        alice.Session.CursorFree(true);
        w.Run(10);
        fired = Rounds();
        w.Run(20);
        Assert.Equal(fired, Rounds());

        // however often and fast it is toggled, no word of it is lost: the gun is ready once the pointer is caught again
        for (int i = 0; i < 40; i++)
        {
            alice.Session.CursorFree(i % 2 == 0);
            w.Run(1);
        }
        w.Run(10);
        Assert.False(In(w, () => ClientSeam.HoldsFire(me, quiet: true)));
    }
}
