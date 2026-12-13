using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>DV1088. Only an empty-hand left click on SS14 faithful takes the item hidden in a potted plant.</summary>
public class PlantStashSs14GameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    // The first click sends the chosen preset to the server through PlaySession.
    private static (RealHeadlessWorld W, RealHeadlessWorld.Player Alice, mob_living_carbon_human Me, obj_item_kirbyplants Plant, obj_item_knife_kitchen Knife) Room(ulong seed, ControlPreset preset, bool withKnife = true)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = seed, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        alice.Session.Options.LoadControlPreset(preset);
        var (plant, knife) = In(w, () =>
        {
            foreach (object held in Dm.each(me.held_items.Copy()))
                if (held is obj_item old)
                    qdel(old);
            var p = Dm.@new<obj_item_kirbyplants_random>(get_turf(me));
            var k = withKnife ? Dm.@new<obj_item_knife_kitchen>(get_turf(me)) : null;
            if (k != null)
                Assert.True(Dm.truthy(p.atom_storage.attempt_insert(k, me, @override: 1, messages: 0)));
            return (p, k);
        });
        w.Run(2 * Second);
        return (w, alice, me, plant, knife);
    }

    private static ClickTarget On(atom target) => new(TargetKind.Entity, target.dm_id, 0, 0, 0, 16, 16);

    private static void Click(RealHeadlessWorld w, RealHeadlessWorld.Player p, atom target, ClickButton button = ClickButton.Left)
    {
        Assert.True(p.Session.Click(On(target), button, ClickModifiers.None));
        w.Run(Second);
    }

    [Fact]
    public void On_the_ss14_controls_an_empty_hand_click_takes_the_hidden_item()
    {
        var (w, alice, me, plant, knife) = Room(8141, ControlPreset.Ss14);
        using (w)
        {
            RealHeadlessWorld.Player bob = w.Join("Bob");
            var bystander = w.MobOf(bob);
            using (w.World.Enter())
                Waiting.NoSleep(bystander.forceMove(get_turf(me)));
            w.Run(Second);
            Assert.True(In(w, () => get_turf(bystander) == get_turf(me)));
            int runtimes = w.World.RuntimeErrorCount;
            var aliceChat = new List<ServerText>();
            var bobChat = new List<ServerText>();
            alice.Client.ServerTextReceived += aliceChat.Add;
            bob.Client.ServerTextReceived += bobChat.Add;
            var heard = new List<SoundEvent>();
            alice.Session.Replica.SoundsReceived += events => heard.AddRange(events);
            Click(w, alice, plant);
            Assert.True(In(w, () => ClientSeam.Ss14Faithful(me) && !ClientSeam.Ss14Faithful(bystander)));
            Assert.True(In(w, () => knife.loc == me && me.get_active_held_item() == knife), "the knife is in the hand");
            Assert.Contains(heard, h => h.Kind == SoundKind.Play && (h.File ?? "").Contains("rustle", StringComparison.Ordinal));
            Assert.Contains(aliceChat, t => t.Html.Contains("You draw ", StringComparison.Ordinal) && t.Html.Contains(" from ", StringComparison.Ordinal));
            Assert.DoesNotContain(bobChat, t => t.Html.Contains("You draw ", StringComparison.Ordinal) || t.Html.Contains(" draws ", StringComparison.Ordinal));
            Assert.True(In(w, () => isturf(plant.loc) && Dm.length(plant.contents) == 0), "the plant lies where it was, empty");
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    [Fact]
    public void On_the_ss14_controls_right_click_opens_storage_and_pick_up_takes_the_whole_plant()
    {
        var (w, alice, me, plant, knife) = Room(8144, ControlPreset.Ss14);
        using (w)
        {
            int runtimes = w.World.RuntimeErrorCount;
            Click(w, alice, plant, ClickButton.Right);
            Assert.True(In(w, () => ClientSeam.Ss14Faithful(me) && Dm.truthy(Dm.@in(me, plant.atom_storage.is_using))));
            Assert.True(In(w, () => knife.loc == plant && me.get_active_held_item() == null));
            Assert.True(alice.Session.ContextPick(On(plant), "Pick up"));
            w.Run(Second);
            Assert.True(In(w, () => plant.loc == me && me.get_active_held_item() == plant && knife.loc == plant));
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    // Classic TG and the defaults: the same click picks the plant up and the knife stays inside it.
    [Theory]
    [InlineData(ControlPreset.ClassicTg)]
    [InlineData(ControlPreset.Default)]
    public void On_the_other_presets_an_empty_hand_click_picks_the_plant_up(ControlPreset preset)
    {
        var (w, alice, me, plant, knife) = Room(8142, preset);
        using (w)
        {
            int runtimes = w.World.RuntimeErrorCount;
            Click(w, alice, plant);
            Assert.True(In(w, () => plant.loc == me && me.get_active_held_item() == plant), "the plant is in the hand");
            Assert.True(In(w, () => knife.loc == plant), "the knife is still inside the plant");
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }

    // SS14 faithful with nothing in the plant: the click picks the plant up.
    [Fact]
    public void On_the_ss14_controls_an_empty_plant_is_picked_up()
    {
        var (w, alice, me, plant, _) = Room(8143, ControlPreset.Ss14, withKnife: false);
        using (w)
        {
            int runtimes = w.World.RuntimeErrorCount;
            Click(w, alice, plant);
            Assert.True(In(w, () => plant.loc == me && me.get_active_held_item() == plant), "the empty plant is in the hand");
            Assert.Equal(runtimes, w.World.RuntimeErrorCount);
        }
    }
}
