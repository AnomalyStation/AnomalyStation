using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Integration;

public class Ss14AltCarryGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private RealHeadlessWorld NewWorld() => new(
        new LoopbackOptions { Seed = 1712, TimeoutSteps = 6000 },
        new ServerConfig { Seed = 1712, RoomWidth = 48, RoomHeight = 24, Console = false, DevCommands = true });

    private static T In<T>(RealHeadlessWorld w, Func<T> action)
    {
        using (w.World.Enter())
            return action();
    }

    private static ClickTarget Target(atom thing) => new(TargetKind.Entity, thing.dm_id, 0, 0, 0, 16, 16);

    private static mob_living_carbon_human Place(RealHeadlessWorld w, RealHeadlessWorld.Player player, int x)
    {
        var human = (mob_living_carbon_human)w.MobOf(player);
        using (w.World.Enter())
            Waiting.NoSleep(human.forceMove(locate(x, 15, 1)));
        return human;
    }

    private static RadialEntry? Offer(RealHeadlessWorld w, RealHeadlessWorld.Player player, atom target, string label)
    {
        var hints = new List<ContextHintsMessage>();
        player.Client.ContextHintsReceived += hints.Add;
        player.Session.Rehover();
        player.Session.Hover(Target(target), w.Now);
        w.Run(4);
        player.Client.ContextHintsReceived -= hints.Add;
        var answer = hints.LastOrDefault(h => h.Target == target.dm_id);
        Assert.NotNull(answer);
        player.Session.HintsArrived(answer);
        return RadialModel.Build(answer, 0, true).Where(entry => entry.Label == label).Select(entry => (RadialEntry?)entry).FirstOrDefault();
    }

    private static void Pull(RealHeadlessWorld w, RealHeadlessWorld.Player player, mob_living_carbon_human carrier, mob_living_carbon_human target)
    {
        Assert.True(player.Session.Click(Target(target), ClickButton.Left, ClickModifiers.Ctrl));
        w.Run(Second);
        Assert.Same(target, In(w, () => carrier.pulling));
        Assert.Equal(GRAB_PASSIVE, In(w, () => carrier.grab_state));
    }

    private static void Grip(RealHeadlessWorld w, RealHeadlessWorld.Player player, mob_living_carbon_human carrier, mob_living_carbon_human target)
    {
        RadialEntry grip = Offer(w, player, target, "Grip") ?? throw new Xunit.Sdk.XunitException("no Grip on the radial");
        if (grip.Kind == RadialKind.Hint)
        {
            Assert.Equal(ControlPreset.Ss14, player.Session.Options.ControlPreset);
            Assert.Equal(ClickButton.Left, grip.Button);
            Assert.Equal(ClickModifiers.Ctrl, grip.Modifiers);
            Assert.True(player.Session.Click(Target(target), grip.Button, grip.Modifiers));
        }
        else
        {
            Assert.Equal(RadialKind.Extra, grip.Kind);
            Assert.True(player.Session.ContextPick(Target(target), grip.Label));
        }
        w.Run(Second);
        Assert.Equal(GRAB_AGGRESSIVE, In(w, () => carrier.grab_state));
        Assert.False(In(w, () => Dm.truthy(carrier.combat_mode)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Alt_left_mouse_press_or_cursor_click_on_the_offer_starts_a_timed_carry(bool cursor)
    {
        using var w = NewWorld();
        var player = w.Join("Carrier");
        var partner = w.Join("Partner");
        var carrier = Place(w, player, 18);
        var body = Place(w, partner, 19);
        player.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        var messages = new List<ServerText>();
        player.Client.ServerTextReceived += messages.Add;
        partner.Session.Rest();
        w.Run(Second);
        Assert.Equal(LYING_DOWN, In(w, () => body.body_position));
        Pull(w, player, carrier, body);
        Grip(w, player, carrier, body);

        Assert.True(Offer(w, player, body, "Carry") is { Carries: true });
        var target = Target(body);
        bool shortcut = PlaySession.IsCarryMousePress(true, ClickModifiers.Alt, false);
        if (cursor)
        {
            var drag = new DragModel();
            Assert.True(drag.Press(target, ClickButton.Left, ClickModifiers.Alt, 10, 10, w.Now, true));
            Assert.Equal(DragOutcome.Click, drag.Release(target, w.Now + 0.05, out DragRelease release));
            Assert.True(player.Session.Click(release.Source, release.Button, release.Modifiers, carryShortcut: shortcut));
        }
        else
            Assert.True(player.Session.Click(target, ClickButton.Left, ClickModifiers.Alt, carryShortcut: shortcut));
        w.Run(Second);
        Assert.Contains(messages, message => message.Html.Contains("start to lift", StringComparison.Ordinal));
        Assert.Null(In(w, () => body.buckled));
        w.Run(5 * Second);
        Assert.Same(carrier, In(w, () => body.buckled));
        Assert.IsType<obj_item_riding_offhand>(In(w, () => carrier.get_active_held_item()));

        var floor = new ClickTarget(TargetKind.Turf, 0, 18, 15, 1, 16, 16);
        Assert.True(player.Session.PutDown(floor, null));
        w.Run(Second);
        Assert.Null(In(w, () => body.buckled));
    }

    private static bool LootPanelOpen(RealHeadlessWorld.Player player)
        => player.Session.Replica.UiWindows.Tgui().Any(window => window.Interface == "LootPanel");

    private static bool AltLeft(RealHeadlessWorld.Player player, atom target)
        => player.Session.Click(Target(target), ClickButton.Left, ClickModifiers.Alt, carryShortcut: PlaySession.IsCarryMousePress(true, ClickModifiers.Alt, false));

    [Theory]
    [InlineData(false, GRAB_PASSIVE, "must be lying down and in a tighter grip")]
    [InlineData(false, GRAB_AGGRESSIVE, "must be lying down before")]
    [InlineData(true, GRAB_PASSIVE, "is too loose to carry")]
    [InlineData(true, GRAB_NECK, "is too tight to carry")]
    public void Alt_left_on_a_pulled_person_says_what_the_carry_is_missing(bool lying, int grab, string reason)
    {
        using var w = NewWorld();
        var player = w.Join("Carrier");
        var partner = w.Join("Partner");
        var carrier = Place(w, player, 18);
        var body = Place(w, partner, 19);
        player.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        if (lying)
            partner.Session.Rest();
        w.Run(Second);
        Pull(w, player, carrier, body);
        using (w.World.Enter())
            Waiting.NoSleep(carrier.setGrabState(grab));
        w.Run(4);
        Assert.Equal(lying ? LYING_DOWN : STANDING_UP, In(w, () => body.body_position));
        var messages = new List<ServerText>();
        player.Client.ServerTextReceived += messages.Add;

        Assert.True(AltLeft(player, body));
        w.Run(6 * Second);
        Assert.Contains(messages, message => message.Html.Contains(reason, StringComparison.Ordinal));
        Assert.Null(In(w, () => body.buckled));
        Assert.Same(body, In(w, () => carrier.pulling));
        Assert.False(LootPanelOpen(player));

        // tg's Alt-Shift-click, which "Search this tile" sends, still searches the tile he is on
        Assert.True(player.Session.Click(Target(body), ClickButton.Left, ClickModifiers.Alt | ClickModifiers.Shift));
        w.Run(Second);
        Assert.True(LootPanelOpen(player));
    }

    [Fact]
    public void Alt_left_on_a_pulled_person_in_a_chair_asks_to_unbuckle_them()
    {
        using var w = NewWorld();
        var player = w.Join("Carrier");
        var partner = w.Join("Partner");
        var carrier = Place(w, player, 18);
        var body = Place(w, partner, 19);
        player.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        w.Run(Second);
        Pull(w, player, carrier, body);
        using (w.World.Enter())
            Assert.True(Dm.truthy(Waiting.NoSleep(Dm.@new<obj_structure_chair>(body.loc).buckle_mob(body, Dm.TRUE))));
        w.Run(4);
        Assert.Same(body, In(w, () => carrier.pulling));
        Assert.NotNull(Offer(w, player, body, "Stop pulling"));
        var messages = new List<ServerText>();
        player.Client.ServerTextReceived += messages.Add;

        Assert.True(AltLeft(player, body));
        w.Run(2 * Second);
        Assert.Contains(messages, message => message.Html.Contains("must be unbuckled", StringComparison.Ordinal));
        Assert.False(LootPanelOpen(player));
    }

    [Fact]
    public void Alt_left_keeps_the_loot_panel_on_someone_who_carries_the_person_pulled()
    {
        using var w = NewWorld();
        var player = w.Join("Carrier");
        var other = w.Join("Other");
        var partner = w.Join("Partner");
        var carrier = Place(w, player, 18);
        var host = Place(w, other, 19);
        var rider = Place(w, partner, 19);
        player.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        partner.Session.Rest();
        w.Run(Second);
        Pull(w, player, carrier, rider);
        using (w.World.Enter())
            Assert.True(Dm.truthy(Waiting.NoSleep(host.buckle_mob(rider, Dm.TRUE, Dm.TRUE, CARRIER_NEEDS_ARM))));
        w.Run(4);
        Assert.Same(host, In(w, () => rider.buckled));
        Assert.Same(rider, In(w, () => carrier.pulling));
        Assert.True(player.Session.Replica.TryGet(host.dm_id, out ReplicaEntity seen));
        Assert.Equal(carrier.dm_id, seen.State.Mount); // the one who carries him names the puller too

        Assert.True(AltLeft(player, host));
        w.Run(2 * Second);
        Assert.True(LootPanelOpen(player));
    }

    [Theory]
    [InlineData(ControlPreset.Ss14, false)]
    [InlineData(ControlPreset.Default, true)]
    [InlineData(ControlPreset.ClassicTg, true)]
    public void Alt_left_keeps_the_loot_panel_without_a_pull_and_in_the_other_presets(ControlPreset preset, bool pulled)
    {
        using var w = NewWorld();
        var player = w.Join("Carrier");
        var partner = w.Join("Partner");
        var carrier = Place(w, player, 18);
        var body = Place(w, partner, 19);
        player.Session.Options.LoadControlPreset(preset);
        w.Run(Second);
        if (pulled)
            Pull(w, player, carrier, body);

        Assert.True(AltLeft(player, body));
        w.Run(2 * Second);
        Assert.Null(In(w, () => body.buckled));
        Assert.True(LootPanelOpen(player));
    }

    [Theory]
    [InlineData(ControlPreset.Default, ClickButton.Left, ClickModifiers.Alt, false, false)]
    [InlineData(ControlPreset.ClassicTg, ClickButton.Left, ClickModifiers.Alt, false, false)]
    [InlineData(ControlPreset.Ss14, ClickButton.Right, ClickModifiers.Alt, false, false)]
    [InlineData(ControlPreset.Ss14, ClickButton.Left, ClickModifiers.Alt, true, false)]
    [InlineData(ControlPreset.Ss14, ClickButton.Left, ClickModifiers.Alt | ClickModifiers.Shift, false, false)]
    [InlineData(ControlPreset.Ss14, ClickButton.Left, ClickModifiers.Alt, false, true)]
    public void Other_presets_and_chords_do_not_start_the_carry(
        ControlPreset preset, ClickButton button, ClickModifiers modifiers, bool ctrlPressed, bool metaPressed)
    {
        using var w = NewWorld();
        var player = w.Join("Carrier");
        var partner = w.Join("Partner");
        var carrier = Place(w, player, 18);
        var body = Place(w, partner, 19);
        player.Session.Options.LoadControlPreset(preset);
        partner.Session.Rest();
        w.Run(Second);
        Pull(w, player, carrier, body);
        Grip(w, player, carrier, body);
        Assert.Equal(RadialKind.DropOntoSelf, Offer(w, player, body, "Carry")?.Kind);

        var messages = new List<ServerText>();
        player.Client.ServerTextReceived += messages.Add;
        bool shortcut = PlaySession.IsCarryMousePress(button == ClickButton.Left, modifiers, ctrlPressed || metaPressed);
        Assert.True(player.Session.Click(Target(body), button, modifiers, carryShortcut: shortcut));
        w.Run(6 * Second);
        Assert.Null(In(w, () => body.buckled));
        Assert.DoesNotContain(messages, message => message.Html.Contains("start to lift", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("E")]
    [InlineData("R")]
    public void Keyboard_alt_interact_keeps_native_loot_even_on_an_offered_carry(string key)
    {
        using var w = NewWorld();
        var player = w.Join("Carrier");
        var partner = w.Join("Partner");
        var carrier = Place(w, player, 18);
        var body = Place(w, partner, 19);
        player.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        if (key != "E")
            player.Session.Options.Bindings.Set(PlayAction.AltInteract, "Alt_" + key);
        partner.Session.Rest();
        w.Run(Second);
        Pull(w, player, carrier, body);
        Grip(w, player, carrier, body);
        Assert.True(Offer(w, player, body, "Carry") is { Carries: true });

        Assert.Equal(PlayAction.AltInteract, player.Session.Options.Bindings.ActionOfPress(key, shift: false, ctrl: false, alt: true));
        Assert.True(player.Session.Click(Target(body), ClickButton.Left, ClickModifiers.Alt));
        w.Run(6 * Second);
        Assert.Null(In(w, () => body.buckled));
        Assert.Contains(player.Session.Replica.UiWindows.Tgui(), window => window.Interface == "LootPanel");
    }

    [Fact]
    public void A_carry_offer_that_goes_stale_does_not_become_a_drag_or_loot_action()
    {
        using var w = NewWorld();
        var player = w.Join("Carrier");
        var partner = w.Join("Partner");
        var carrier = Place(w, player, 18);
        var body = Place(w, partner, 19);
        player.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        partner.Session.Rest();
        w.Run(Second);
        Pull(w, player, carrier, body);
        Grip(w, player, carrier, body);
        Assert.True(Offer(w, player, body, "Carry") is { Carries: true });
        player.Session.Keybinding(KeybindingCode.StopPulling);
        w.Run(Second);
        Assert.Null(In(w, () => carrier.pulling));
        Assert.Contains(player.Session.Hints.Hints, hint => hint.Label == "Carry" && hint.Action == ContextHintAction.DropOntoSelf);

        Assert.True(player.Session.Click(Target(body), ClickButton.Left, ClickModifiers.Alt, carryShortcut: true));
        w.Run(6 * Second);
        Assert.Null(In(w, () => body.buckled));
        Assert.DoesNotContain(player.Session.Replica.UiWindows.Tgui(), window => window.Interface is "LootPanel" or "StripMenu");
    }

    [Fact]
    public void A_knocked_down_spawned_human_keeps_the_existing_carry_radial()
    {
        using var w = NewWorld();
        var player = w.Join("Carrier");
        var carrier = Place(w, player, 18);
        player.Session.Options.LoadControlPreset(ControlPreset.Ss14);
        w.Host.EnqueueConsoleLine("spawn /mob/living/carbon/human 19 15 1");
        w.Run(Second);
        var dummy = In(w, () => Assert.Single(Dm.each<mob_living_carbon_human>(locate(19, 15, 1).contents)));
        Assert.Null(dummy.client);
        player.Session.DevCommand($"knockdown #{dummy.dm_id} 30");
        w.Run(Second);
        Assert.Equal(LYING_DOWN, In(w, () => dummy.body_position));
        Pull(w, player, carrier, dummy);
        Grip(w, player, carrier, dummy);

        RadialEntry? carry = Offer(w, player, dummy, "Carry");
        Assert.NotNull(carry);
        Assert.Equal(RadialKind.DropOntoSelf, carry.Value.Kind);
        Assert.True(carry.Value.Carries);
        output.WriteLine($"Spawned human #{dummy.dm_id} offered Carry after knockdown and aggressive Grip.");
        var own = new ClickTarget(TargetKind.Entity, player.Client.OwnEntity, 0, 0, 0, 16, 16);
        Assert.True(player.Session.Drop(new DragRelease(Target(dummy), own, ClickButton.Left, ClickModifiers.None, 255)));
        w.Run(6 * Second);
        Assert.Same(carrier, In(w, () => dummy.buckled));
    }
}
