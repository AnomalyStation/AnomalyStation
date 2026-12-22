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

public class Ss14GripGameplayTests
{
    private const int Second = 20;

    private sealed class Room : IDisposable
    {
        public readonly RealHeadlessWorld World = new(new LoopbackOptions { Seed = 1711, TimeoutSteps = 5000 });
        public readonly RealHeadlessWorld.Player Alice;
        public readonly mob_living_carbon_human Puller;
        public readonly mob_living_carbon_human Target;
        public readonly obj_structure_closet_crate Crate;
        public readonly List<ContextHintsMessage> Hints = new();
        public PlaySession Play => Alice.Session;

        public Room()
        {
            Alice = World.Join("Alice");
            Puller = (mob_living_carbon_human)World.MobOf(Alice);
            Target = (mob_living_carbon_human)World.MobOf(World.Join("Bob"));
            Alice.Client.ContextHintsReceived += Hints.Add;
            Play.Options.LoadControlPreset(ControlPreset.Ss14);
            using (World.World.Enter())
            {
                Waiting.NoSleep(Puller.forceMove(locate(12, 12, 1)));
                Waiting.NoSleep(Target.forceMove(locate(11, 12, 1)));
                Crate = Dm.@new<obj_structure_closet_crate>((turf)locate(12, 13, 1));
            }
            World.Run(Second);
        }

        public static ClickTarget On(atom target) => new(TargetKind.Entity, target.dm_id, 0, 0, 0, 16, 16);

        public void CtrlClick(atom on, int ticks = Second, ClickButton button = ClickButton.Left)
        {
            Assert.True(Play.Click(On(on), button, ClickModifiers.Ctrl));
            World.Run(ticks);
        }

        public ContextHintsMessage Hover(atom on)
        {
            Hints.Clear();
            Play.Rehover();
            Assert.True(Play.Hover(On(on), World.Now));
            World.Run(Second);
            return Hints.Last(h => h.Target == on.dm_id);
        }

        public void PressStopPulling(string key = "H")
        {
            Assert.Equal(PlayAction.StopPulling, Play.Options.Bindings.ActionOfPress(key, shift: false));
            Play.Keybinding(KeybindingCode.StopPulling);
        }

        public void AssertStage(float stage)
        {
            using var context = World.World.Enter();
            Assert.Same(Target, Puller.pulling);
            Assert.Same(Puller, Target.pulledby);
            Assert.Equal(stage, Puller.grab_state);
            Assert.False(Dm.truthy(Puller.combat_mode));
        }

        public (obj_item_wrench Active, obj_item_crowbar Inactive) FillHands()
        {
            using var context = World.World.Enter();
            Assert.Null(Puller.get_active_held_item());
            Assert.Null(Puller.get_inactive_held_item());
            var active = Dm.@new<obj_item_wrench>(get_turf(Puller));
            var inactive = Dm.@new<obj_item_crowbar>(get_turf(Puller));
            Assert.True(Dm.truthy(Waiting.NoSleep(Puller.put_in_active_hand(active))));
            Assert.True(Dm.truthy(Waiting.NoSleep(Puller.put_in_inactive_hand(inactive))));
            return (active, inactive);
        }

        public void Dispose() => World.Dispose();
    }

    [Fact]
    public void Faithful_clicks_keep_help_mode_and_use_every_normal_grab_stage_and_hint()
    {
        using var r = new Room();
        int runtimes = r.World.World.RuntimeErrorCount;
        Assert.Equal(PlayAction.Pull, r.Play.Options.Bindings.ActionOfPress("MouseLeft", shift: false, ctrl: true));
        r.CtrlClick(r.Target);
        r.AssertStage(GRAB_PASSIVE);
        ContextHintsMessage passive = r.Hover(r.Target);
        Assert.Contains(new ContextHint(ClickButton.Left, ClickModifiers.Ctrl, "Grip"), passive.Hints);
        Assert.Contains(RadialModel.Build(passive, 0, true), e => e.Label == "Grip" && e.Kind == RadialKind.Hint);
        Assert.Contains(new PromptLine("H", "Stop pulling"), KeyChips.Prompts(passive, r.Play.Options.Bindings));

        r.CtrlClick(r.Target);
        r.AssertStage(GRAB_AGGRESSIVE);
        Assert.Contains(new ContextHint(ClickButton.Left, ClickModifiers.Ctrl, "Choke"), r.Hover(r.Target).Hints);
        using (r.World.World.Enter())
            ADD_TRAIT(r.Puller, TRAIT_PACIFISM, "grip_test");
        r.CtrlClick(r.Target, 4 * Second);
        r.AssertStage(GRAB_AGGRESSIVE);
        Assert.DoesNotContain(r.Hover(r.Target).Hints, h => h.Button == ClickButton.Left && h.Modifiers == ClickModifiers.Ctrl);
        using (r.World.World.Enter())
            REMOVE_TRAIT(r.Puller, TRAIT_PACIFISM, "grip_test");

        r.CtrlClick(r.Target);
        r.AssertStage(GRAB_AGGRESSIVE);
        r.World.Run(3 * Second);
        r.AssertStage(GRAB_NECK);
        Assert.Contains(new ContextHint(ClickButton.Left, ClickModifiers.Ctrl, "Strangle"), r.Hover(r.Target).Hints);
        r.CtrlClick(r.Target);
        r.AssertStage(GRAB_NECK);
        r.World.Run(3 * Second);
        r.AssertStage(GRAB_KILL);
        Assert.DoesNotContain(r.Hover(r.Target).Hints, h => h.Button == ClickButton.Left && h.Modifiers == ClickModifiers.Ctrl);

        r.Play.Options.Bindings.Claim(PlayAction.StopPulling, "Semicolon");
        Assert.Contains(new PromptLine(";", "Stop pulling"), KeyChips.Prompts(r.Hover(r.Target), r.Play.Options.Bindings));
        r.PressStopPulling("Semicolon");
        r.World.Run(Second);
        Assert.Null(r.Puller.pulling);
        Assert.Null(r.Target.pulledby);
        Assert.Equal(runtimes, r.World.World.RuntimeErrorCount);
    }

    [Fact]
    public void H_releases_with_full_hands_and_interrupts_a_timed_grip_while_Q_still_drops_items()
    {
        using var r = new Room();
        var (active, inactive) = r.FillHands();
        int runtimes = r.World.World.RuntimeErrorCount;
        r.CtrlClick(r.Target);
        r.CtrlClick(r.Target);
        r.AssertStage(GRAB_AGGRESSIVE);
        r.CtrlClick(r.Target);
        r.AssertStage(GRAB_AGGRESSIVE);
        using (r.World.World.Enter())
            Assert.True(Dm.truthy(DOING_INTERACTION_WITH_TARGET(r.Puller, r.Target)));
        r.PressStopPulling();
        r.World.Run(4 * Second);
        using (r.World.World.Enter())
            Assert.False(Dm.truthy(DOING_INTERACTION_WITH_TARGET(r.Puller, r.Target)));
        Assert.Null(r.Puller.pulling);
        Assert.Null(r.Target.pulledby);
        Assert.Equal(GRAB_PASSIVE, r.Puller.grab_state);
        using (r.World.World.Enter())
        {
            Assert.Same(active, r.Puller.get_active_held_item());
            Assert.Same(inactive, r.Puller.get_inactive_held_item());
        }
        r.CtrlClick(r.Target);
        r.CtrlClick(r.Target);
        r.AssertStage(GRAB_AGGRESSIVE);
        Assert.Equal(PlayAction.DropItem, r.Play.Options.Bindings.ActionOfPress("Q", shift: false));
        Assert.Equal(PlayAction.ThrowMode, r.Play.Options.Bindings.ActionOfPress("Q", shift: false, ctrl: true));
        r.Play.Keybinding(KeybindingCode.DropItem);
        r.World.Run(Second);
        r.AssertStage(GRAB_AGGRESSIVE);
        using (r.World.World.Enter())
        {
            Assert.Null(r.Puller.get_active_held_item());
            Assert.Same(inactive, r.Puller.get_inactive_held_item());
            Assert.Same(get_turf(r.Puller), active.loc);
        }
        Assert.Equal(runtimes, r.World.World.RuntimeErrorCount);
    }

    [Fact]
    public void Other_gestures_and_presets_keep_their_release_drop_and_radial_paths()
    {
        using var r = new Room();
        r.CtrlClick(r.Target);
        r.CtrlClick(r.Target, button: ClickButton.Middle);
        Assert.Null(r.Puller.pulling);
        r.CtrlClick(r.Target);
        r.CtrlClick(r.Target, button: ClickButton.Right);
        Assert.Null(r.Puller.pulling);
        r.CtrlClick(r.Crate);
        Assert.Same(r.Crate, r.Puller.pulling);
        r.CtrlClick(r.Crate);
        Assert.Null(r.Puller.pulling);

        foreach (ControlPreset preset in new[] { ControlPreset.Default, ControlPreset.ClassicTg })
        {
            r.Play.Options.LoadControlPreset(ControlPreset.Ss14);
            r.CtrlClick(r.Target);
            r.AssertStage(GRAB_PASSIVE);

            r.Play.Options.LoadControlPreset(preset);
            ContextHintsMessage passive = r.Hover(r.Target);
            Assert.False(ClientSeam.Ss14Faithful(r.Puller));
            Assert.DoesNotContain(passive.Hints, h => h.Button == ClickButton.Left && h.Modifiers == ClickModifiers.Ctrl);
            Assert.Contains(RadialModel.Build(passive, 0, true), e => e.Label == "Grip" && e.Kind == RadialKind.Extra);
            Assert.True(r.Play.ContextPick(Room.On(r.Target), "Grip"));
            r.World.Run(Second);
            r.AssertStage(GRAB_AGGRESSIVE);

            using (r.World.World.Enter())
                Assert.True(Dm.truthy(Waiting.NoSleep(r.Puller.put_in_active_hand(Dm.@new<obj_item_wrench>(get_turf(r.Puller))))));
            r.Play.Keybinding(KeybindingCode.DropItem);
            r.World.Run(Second);
            r.AssertStage(GRAB_AGGRESSIVE);
            using (r.World.World.Enter())
                Assert.Null(r.Puller.get_active_held_item());
            r.CtrlClick(r.Target);
            Assert.Null(r.Puller.pulling);
        }
    }
}
