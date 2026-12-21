using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Playtest;

/// <summary>
/// The runtimes of the play test of 2026-11-14 (the server's journal): an inert gun fired (the pin its Initialize never made), an
/// inert drink used in hand (no reagents), an inert laptop blown up (no physical), a closet shaking for a gun inside it, the chaplain's
/// whip null rod (a material slot nobody translated), the stat panel's Cancel Camera View (no verb body), and a turf replaced with
/// CHANGETURF_SKIP that a stale list still named (Lavaland's rivers under a colossus).
/// </summary>
public class PlayTest20261114Tests
{
    private const int LineY = 4;

    private static AudioRoom Room(ulong seed)
    {
        var r = new AudioRoom(12, 8, seed: seed);
        r.Step(20);
        return r;
    }

    private static T Held<T>(AudioRoom r, mob_living_carbon_human holder) where T : obj_item
    {
        T item = r.In(() => Dm.@new<T>(locate(3, LineY, 1)));
        r.In(() => Waiting.NoSleep(holder.put_in_active_hand(item)));
        r.Step();
        return item;
    }

    [Fact]
    public void AnInertDrinkUsedInHandIsRefused()
    {
        AudioRoom r = Room(16102);
        mob_living_carbon_human bob = r.Join(3, LineY, "Bob");
        // the first generated-only (inert) cup
        var inertCup = typeof(obj_item_reagent_containers_cup).Assembly.GetTypes()
            .Where(t => typeof(obj_item_reagent_containers_cup).IsAssignableFrom(t) && InertSeam.IsInertType(t) && t.IsDefined(typeof(DmGeneratedOnlyAttribute), false))
            .OrderBy(t => t.Name).FirstOrDefault();
        if (inertCup == null)
            return; // every drink type is live now: nothing is left to pin
        var can = (obj_item_reagent_containers_cup)r.In(() => Dm.@new(inertCup, locate(3, LineY, 1)));
        r.In(() => Waiting.NoSleep(bob.put_in_active_hand(can)));
        r.Step();
        Assert.True(r.In(() => InertSeam.IsInert(can) && can.reagents == null));
        Assert.True(Dm.truthy(r.In(() => Waiting.NoSleep(can.attack_self(bob)))));
        Assert.True(Dm.truthy(r.In(() => Waiting.NoSleep(can.attack_self_secondary(bob)))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ALaptopBrokenByABlastIsDeleted()
    {
        AudioRoom r = Room(16103);
        // the laptop was inert when this was found; it is live since the MetaStation leftovers
        var laptop = r.In(() => Dm.@new<obj_item_modular_computer_laptop>(locate(5, LineY, 1)));
        Assert.False(r.In(() => InertSeam.IsInert(laptop)));
        r.In(() => Waiting.NoSleep(laptop.deconstruct(FALSE)));
        Assert.True(r.In(() => QDELETED(laptop)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AClosetShakesOnlyForTheLivingInIt()
    {
        AudioRoom r = Room(16104);
        var closet = r.In(() => Dm.@new<obj_structure_closet>(locate(5, LineY, 1)));
        r.In(() => Dm.@new<obj_item_gun_energy_e_gun_hos>(closet)); // tg's for(var/mob/living/mob in contents) passes over it
        Assert.False(Dm.truthy(r.In(() => closet.check_if_shake())));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheWhipNullRodTakesItsMaterialsWithoutItsUntranslatedSlots()
    {
        AudioRoom r = Room(16105);
        var whip = r.In(() => Dm.@new<obj_item_nullrod_whip>(locate(5, LineY, 1)));
        Assert.True(r.In(() => length(whip.custom_materials) > 0));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheStatPanelsCancelCameraViewRunsItsBody()
    {
        AudioRoom r = Room(16106);
        mob_living_carbon_human bob = r.Join(3, LineY, "Bob");
        Assert.Contains(r.In(() => CommandVerbs.For(bob).ToList()), v => v.Path == "/mob/verb/cancel_camera");
        r.Command(() => ClientSeam.RunVerb(bob.client, "/mob/verb/cancel_camera"));
        r.Step(2);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ATurfReplacedWithoutChangeTurfsTailStillNamesItsCell()
    {
        AudioRoom r = Room(16108);
        r.In(() =>
        {
            turf old = locate(5, LineY, 1);
            var replacement = Waiting.NoSleep(old.ChangeTurf(typeof(turf_open_lava_smooth), null, CHANGETURF_SKIP)) as turf;
            Assert.NotSame(old, replacement);
            Assert.Same(locate(5, LineY, 1), turf.dm_identity(old)); // spawn_rivers' SKIP: a stale reference reaches the river
        });
    }
}
