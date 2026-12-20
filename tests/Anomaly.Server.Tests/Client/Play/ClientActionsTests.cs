using Anomaly.Client.Shared;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>
/// The action bar's client-made entries, engine-free: combat mode and the wheel's emotes are listed with their names, placed by a drop, kept when the
/// server's actions change, put on the bar once by default (Scream), kept in the options and put back, and left to the PDA's light for slot 1.
/// </summary>
public class ClientActionsTests
{
    private const long Pda = 900, Tool = 901;

    private static long Scream => ClientActions.EmoteId("scream");

    private static void Drop(ActionSlots slots, long button, int slot)
    {
        var mouse = new ActionsMenuInput();
        mouse.Press(button, 10, 10);
        mouse.Move(200, 10);
        Assert.Equal((ActionsMenuOutcome.Assigned, button), mouse.Release(slot, slots));
    }

    [Fact]
    public void EveryEntryHasItsOwnIdNameAndSavedName()
    {
        Assert.Equal(EmoteWheel.DefaultKeys.Count + 1, ClientActions.All.Count);
        Assert.Equal(ClientActions.All.Count, ClientActions.All.Distinct().Count());
        Assert.All(ClientActions.All, id => Assert.True(ClientActions.Is(id) && id < 0));
        Assert.All(ClientActions.All, id => Assert.Equal(id, ClientActions.FromToken(ClientActions.TokenOf(id))));
        Assert.Equal("Combat mode", ClientActions.NameOf(ClientActions.Combat));
        Assert.Equal("Scream", ClientActions.NameOf(Scream));
        Assert.Equal("scream", ClientActions.EmoteKeyOf(Scream));
        Assert.Null(ClientActions.EmoteKeyOf(ClientActions.Combat));
        Assert.False(ClientActions.Is(0) || ClientActions.Is(Pda) || ClientActions.Is(ClientActions.All.Min() - 1) || ClientActions.Is(ClientActions.Combat + 1));
        Assert.Equal(0, ClientActions.EmoteId("not_an_emote"));
        Assert.Equal(0, ClientActions.FromToken("emote:not_an_emote"));
        Assert.Equal(0, ClientActions.FromToken("junk"));
        Assert.Null(ClientActions.NameOf(Pda));
    }

    [Fact]
    public void NothingIsFiredWithoutASessionOrForAServersButton()
    {
        Assert.False(ClientActions.Use(ClientActions.Combat, null));
        Assert.False(ClientActions.Use(Pda, null));
    }

    [Fact]
    public void ADropPlacesAnEntryAndTheServersActionsComingAndGoingLeaveItAlone()
    {
        var slots = new ActionSlots();
        slots.Restore("none");
        slots.Sync(new long[] { Tool });
        Drop(slots, ClientActions.Combat, 4);
        Drop(slots, ClientActions.EmoteId("wave"), 5);
        Assert.Equal((Tool, ClientActions.Combat, ClientActions.EmoteId("wave")), (slots.ButtonIn(1), slots.ButtonIn(4), slots.ButtonIn(5)));
        // the tool goes and comes back; a new action takes the first free slot, never one of the entries'
        slots.Sync(Array.Empty<long>());
        Assert.Equal((0L, ClientActions.Combat), (slots.ButtonIn(1), slots.ButtonIn(4)));
        slots.Sync(new long[] { Pda, Tool, 902, 903, 904 });
        Assert.Equal(new long[] { Pda, Tool, 902, ClientActions.Combat, ClientActions.EmoteId("wave"), 903, 904, 0, 0 }, Enumerable.Range(1, 9).Select(slots.ButtonIn));
        // a client entry is never put on the bar by a sync, and its menu list is not the server's
        Assert.Equal(0, new ActionSlots().SlotOf(ClientActions.Combat));
    }

    [Fact]
    public void AnEntryDroppedOnAServersActionSwapsAndOneMovedOnceStaysInOneSlot()
    {
        var slots = new ActionSlots();
        slots.Restore("none");
        slots.Sync(new long[] { Tool });
        Drop(slots, ClientActions.Combat, 3);
        Drop(slots, ClientActions.Combat, 1); // onto the tool: it goes to slot 3
        Assert.Equal((ClientActions.Combat, 0L, Tool), (slots.ButtonIn(1), slots.ButtonIn(2), slots.ButtonIn(3)));
        Drop(slots, Tool, 1); // and back
        Assert.Equal((Tool, ClientActions.Combat), (slots.ButtonIn(1), slots.ButtonIn(3)));
        Assert.Equal(1, Enumerable.Range(1, 9).Count(s => slots.ButtonIn(s) == ClientActions.Combat));
        Assert.Equal(ActionsMenuOutcome.Cleared, ActionsMenuInput.RightClick(3, slots));
        Assert.Equal(0, slots.SlotOf(ClientActions.Combat));
    }

    [Fact]
    public void ScreamIsOnTheBarFromTheStartInTheFirstFreeSlotAndOnlyOnce()
    {
        var slots = new ActionSlots();
        slots.Restore(null);
        slots.Sync(Array.Empty<long>());
        slots.PlaceDefaults();
        Assert.Equal(Scream, slots.ButtonIn(1));
        Assert.True(slots.TakePlacesChanged());
        Assert.False(slots.TakePlacesChanged());
        // taken off the bar, it does not come back
        ActionsMenuInput.RightClick(1, slots);
        slots.PlaceDefaults();
        Assert.Equal(0, slots.SlotOf(Scream));
        Assert.Equal("none", slots.Places);
    }

    [Fact]
    public void ScreamMovesOnWhenThePdasLightArrivesAndTheOtherActionsFollow()
    {
        var slots = new ActionSlots { PageLimit = ActionSlots.Pages };
        slots.Restore(null);
        slots.Sync(Array.Empty<long>());
        slots.PlaceDefaults();
        slots.TakePlacesChanged();
        slots.Reserved = Pda;
        slots.Sync(new long[] { Tool, Pda });
        Assert.Equal(new long[] { Pda, Scream, Tool }, Enumerable.Range(1, 3).Select(slots.ButtonIn));
        Assert.True(slots.TakePlacesChanged());
        Assert.Equal("2=emote:scream", slots.Places);
    }

    [Fact]
    public void ThePlacesAreKeptAndPutBackWhereTheyWereIncludingOtherPages()
    {
        var slots = new ActionSlots { PageLimit = ActionSlots.Pages };
        slots.Restore("none");
        slots.Sync(Enumerable.Range(101, 12).Select(i => (long)i));
        Drop(slots, ClientActions.Combat, 9);
        slots.Step(1);
        Drop(slots, Scream, 2);
        Assert.Equal("9=combat,12=emote:scream", slots.Places);
        Assert.True(slots.TakePlacesChanged());

        var again = new ActionSlots { PageLimit = ActionSlots.Pages };
        again.Restore(slots.Places);
        Assert.Equal(ClientActions.Combat, again.ButtonOn(1, 9));
        Assert.Equal(Scream, again.ButtonOn(2, 2));
        // the server's actions then fill around them
        again.Sync(Enumerable.Range(101, 12).Select(i => (long)i));
        Assert.Equal(new long[] { 101, 102, 103, 104, 105, 106, 107, 108, ClientActions.Combat, 109 }, Enumerable.Range(1, 10).Select(s => again.ButtonOn(1, s)));
        Assert.Equal(new long[] { 110, Scream, 111, 112 }, Enumerable.Range(1, 4).Select(s => again.ButtonOn(2, s)));
        Assert.False(again.TakePlacesChanged()); // putting back is not a change
        again.PlaceDefaults();
        Assert.Equal(slots.Places, again.Places); // arranged by the player: no default added
    }

    [Fact]
    public void EachLayoutKeepsItsOwnPlacesSoSwitchingMidRoundLosesNothing()
    {
        // the game scene holds one ActionSlots per layout, each restored from its own option the first time it is used
        PlayOptions options = PlayOptions.Parse("hud.client_actions_docked=2=emote:scream\nhud.client_actions_upstream=4=combat\n", new List<string>());
        var docked = new ActionSlots { PageLimit = ActionSlots.Pages };
        var upstream = new ActionSlots();
        docked.Restore(options.Hud.DockedClientActions);
        // in the docked layout the player moves Scream; the upstream option and bar are untouched
        Drop(docked, Scream, 6);
        Assert.True(docked.TakePlacesChanged());
        options.Hud.DockedClientActions = docked.Places;
        // switching: the upstream bar restores its own saved places, not the docked arrangement
        upstream.Restore(options.Hud.UpstreamClientActions);
        Assert.Equal("4=combat", upstream.Places);
        Assert.False(upstream.TakePlacesChanged());
        Drop(upstream, ClientActions.Combat, 5);
        options.Hud.UpstreamClientActions = upstream.Places;
        // and back: the docked bar still has Scream where it was put
        Assert.Equal("6=emote:scream", options.Hud.DockedClientActions);
        Assert.Equal(Scream, docked.ButtonIn(6));
        Assert.Equal("5=combat", options.Hud.UpstreamClientActions);
    }

    [Fact]
    public void BadSavedPlacesAreIgnoredSlotBySlot()
    {
        var slots = new ActionSlots(); // upstream: one page of ten
        slots.Restore("1=combat,1=emote:wave,0=combat,11=emote:wave,x=combat,2=,3=emote:nope,4=junk,5=emote:clap,6=emote:clap,,=");
        Assert.Equal("1=combat,5=emote:clap", slots.Places);
        Assert.True(slots.Restored);
    }

    [Fact]
    public void TheOptionsKeepEachLayoutsPlacesAndWriteNothingUntilTheyAreArranged()
    {
        Assert.DoesNotContain("client_actions", new PlayOptions().ToText());
        var errors = new List<string>();
        PlayOptions options = PlayOptions.Parse("hud.client_actions_docked=2=emote:scream,3=combat\nhud.client_actions_upstream=none\n", errors);
        Assert.Empty(errors);
        Assert.Equal("2=emote:scream,3=combat", options.Hud.DockedClientActions);
        Assert.Equal("none", options.Hud.UpstreamClientActions);
        PlayOptions round = PlayOptions.Parse(options.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal((options.Hud.DockedClientActions, options.Hud.UpstreamClientActions), (round.Hud.DockedClientActions, round.Hud.UpstreamClientActions));
        PlayOptions.Parse("hud.client_actions_docked=2=Emote Scream\n", errors);
        Assert.Single(errors);
    }
}
