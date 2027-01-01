using System.Collections.Generic;
using System.Linq;
using Anomaly.Client.Shared;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>
/// ui-overhaul.md section 13: the round's chat window at its default place stands clear above the bottom row (the hands' row and the hint strip) at
/// every screen and HUD scale; it is see-through while the player is not typing; its action and input rows show only while the player types; and the
/// chat lines keep clear of the bottom row.
/// </summary>
public class ChatPlaceTests
{
    // the screens and scales of the HUD's overlap theory (LiveHudTests.HandScreens): 16:9, 16:10, 4:3, 5:4 and 21:9, 50 to 300 % in steps of 5
    private static readonly (int W, int H)[] Sizes =
    {
        (1280, 720), (1920, 1080), (2560, 1440), (1024, 600), (1024, 768), (1280, 1024), (1440, 900), (1920, 1200), (2560, 1080), (3440, 1440), (3840, 2160),
    };

    public static IEnumerable<object[]> Screens()
    {
        foreach ((int w, int h) in Sizes)
        {
            for (int percent = 50; percent <= 300; percent += 5)
                yield return new object[] { w, h, percent / 100f };
        }
    }

    private static float WindowScale(float height) => new PlayOptions { ChatScalePercent = 80 }.ChatWindowScaleFor(height);

    // tg's places of the buttons at the bottom of these bodies' HUDs
    public static TheoryData<string, string[]> Bodies => new()
    {
        { "AI", new[] { ui_ai_core, ui_ai_shuttle, ui_ai_announcement, ui_ai_state_laws, ui_ai_mod_int, ui_ai_language_menu, ui_ai_memories_menu, ui_ai_crew_monitor,
            ui_ai_crew_manifest, ui_ai_alerts, ui_ai_view_images, ui_ai_camera_list, ui_ai_track_with_camera, ui_ai_camera_light, ui_ai_sensor, ui_ai_multicam,
            ui_ai_add_multicam, ui_ai_take_picture, ui_ai_floor_indicator, ui_ai_godownup } },
        { "pAI", new[] { ui_pai_software, ui_pai_state_laws, ui_pai_shell, ui_pai_chassis, ui_pai_rest, ui_pai_light, ui_pai_crew_manifest, ui_pai_host_monitor,
            ui_pai_internal_gps, ui_pai_mod_int, ui_pai_newscaster, ui_pai_take_picture, ui_pai_view_images, ui_pai_radio } },
        { "cyborg", new[] { ui_inv1, ui_inv2, ui_inv3, ui_borg_lamp, ui_borg_tablet, ui_borg_module, ui_borg_camera, ui_borg_alerts, ui_borg_radio, ui_borg_pull,
            ui_borg_intents, ui_borg_health } },
        { "animal", new[] { ui_living_healthdoll, ui_living_pull, ui_basic_combat_toggle, ui_basic_language_menu } },
    };

    [Theory]
    [MemberData(nameof(Bodies))]
    public void TheWindowsDefaultPlaceKeepsClearOfAnotherBodysButtons(string body, string[] places)
    {
        var options = new PlayOptions();
        foreach ((int width, int height) in Sizes)
        {
            HudMetrics metrics = options.HudMetricsAt(width, height);
            float scale = options.ChatTextPixels(height, docked: false, window: true) / ChatChrome.LogFontSize;
            var buttons = new List<HudRect>();
            foreach (string place in places)
            {
                Assert.True(ScreenLoc.TryParse(place, out ScreenLocSpec spec), place);
                buttons.Add(ScreenLoc.Place(LiveHud.FromBottom(spec), metrics, 32, 32, 0, 0, out _));
            }
            HudRect usual = ChatPlace.RoundDefault(metrics, scale), window = ChatPlace.ClearOf(usual, buttons, metrics, scale);
            Assert.DoesNotContain(buttons, button => Over(window, button));
            Assert.True(Whole(window) && window.Top >= 0f && window.Bottom <= usual.Bottom, $"{body}: {window} at {width}x{height}");
            Assert.Equal((usual.Left, usual.Width), (window.Left, window.Width));
            Assert.True(window.Height >= ChatPlace.MinHeight * scale / 2f, $"{body}: {window} at {width}x{height}");
            if (!buttons.Any(button => Over(usual, button)))
                Assert.Equal(usual, window);
        }
    }

    [Fact]
    public void TheWindowMovesUpOverRowsOfButtonsAndIsCutUnderThoseAtTheTop()
    {
        var metrics = new HudMetrics(1920, 1080, 1f);
        float gap = MathF.Round(UiTokens.ChatRowGap * UiTokens.Unit(metrics));
        var window = new HudRect(12, 600, 700, 350);
        Assert.Equal(window, ChatPlace.ClearOf(window, new HudRect[0], metrics, 1f));
        Assert.Equal(window, ChatPlace.ClearOf(window, new HudRect[] { new(1800, 700, 72, 72), new(0, 960, 72, 72) }, metrics, 1f)); // beside it and under it
        // the lower row first moves it onto the upper one, whichever is listed first
        HudRect low = new(0, 900, 72, 72), high = new(0, 560, 72, 72), corner = new(0, 100, 72, 172);
        foreach (HudRect[] rows in new[] { new[] { low, high }, new[] { high, low } })
            Assert.Equal(new HudRect(12, 560 - gap - 350, 700, 350), ChatPlace.ClearOf(window, rows, metrics, 1f));
        HudRect cut = ChatPlace.ClearOf(window, new[] { low, high, corner }, metrics, 1f);
        Assert.Equal((272 + gap, 560 - gap), (cut.Top, cut.Bottom));
    }

    private static bool Over(HudRect a, HudRect b) => a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;

    private static bool Whole(HudRect r) => r.Left == MathF.Round(r.Left) && r.Top == MathF.Round(r.Top) && r.Width == MathF.Round(r.Width) && r.Height == MathF.Round(r.Height);

    [Theory]
    [MemberData(nameof(Screens))]
    public void TheWindowsDefaultPlaceIsOnTheScreenAndStandsAboveTheBottomRowClearOfIt(int width, int height, float scale)
    {
        var metrics = new HudMetrics(width, height, scale);
        HudRect window = ChatPlace.RoundDefault(metrics, WindowScale(height));
        Assert.True(Whole(window), $"{window} is at whole pixels");
        Assert.True(window.Left >= 0 && window.Top >= 0 && window.Right <= width && window.Bottom <= height, $"{window} is on the {width}x{height} screen");
        Assert.True(window.Height > 0 && window.Width > 0);
        float gap = MathF.Round(UiTokens.ChatRowGap * UiTokens.Unit(metrics));
        HandsLayout row = LiveHud.Hands(metrics, true, true);
        HudRect strip = LiveHud.HintSpan(metrics, row);
        bool underRow = false;
        foreach (HudRect part in new[] { row.Left, row.Hotbar, row.Right, strip })
        {
            if (window.Left >= part.Right || part.Left >= window.Right)
                continue;
            underRow = true;
            Assert.True(window.Bottom <= part.Top - gap, $"{window} ends {gap} above {part}");
        }
        // what really stands there, with either hand active and the strip of any width the row lets it have, under Tab or not
        LiveHudLayout column = LiveHud.Layout(metrics, human: true);
        foreach ((bool leftActive, bool rightActive) in new[] { (true, false), (false, true), (false, false) })
        foreach (bool tab in new[] { false, true })
        foreach (float hint in new[] { 0f, 100f, 300f, 600f, 2000f })
        {
            HandsLayout hands = LiveHud.Hands(metrics, leftActive, rightActive, column, hint * UiTokens.Unit(metrics), tab: tab);
            var drawn = new List<HudRect> { hands.Left, hands.Right, hands.Hotbar, hands.Hint };
            drawn.AddRange(Enumerable.Range(1, LiveHud.BarCells).Select(c => LiveHud.BarCell(hands, c)));
            foreach (HudRect part in drawn.Where(p => p.Width > 0))
                Assert.False(Over(window, part), $"{window} is clear of {part}");
        }
        if (underRow)
        {
            // just ChatRowGap above what stands under it, unless made lower for the screen's top
            float top = new[] { row.Left, row.Hotbar, row.Right, strip }.Where(p => window.Left < p.Right && p.Left < window.Right).Min(p => p.Top);
            Assert.Equal(top - gap, window.Bottom);
        }
    }

    [Theory]
    [InlineData(1920, 1080, 1f, 12, 562, 749, 384)] // the window's least height (240 at the chat window's scale 1.6) over its share's 345
    [InlineData(1920, 1080, 1.25f, 12, 528, 749, 384)]
    [InlineData(1280, 720, 1f, 8, 375, 499, 256)]
    public void TheWindowsDefaultPlaceAtCommonScreens(int width, int height, float scale, float left, float top, float w, float h)
        => Assert.Equal(new HudRect(left, top, w, h), ChatPlace.RoundDefault(new HudMetrics(width, height, scale), WindowScale(height)));

    [Fact]
    public void WhereNoPartOfTheBottomRowIsUnderItTheWindowKeepsTodaysPlace()
    {
        // 3440x1440 at 100 %: the window (at most 0.39 of the width, from the left) ends left of the hands' row
        var metrics = new HudMetrics(3440, 1440, 1f);
        HudRect window = ChatPlace.RoundDefault(metrics, WindowScale(1440));
        Assert.Null(ChatPlace.BottomClear(metrics, window.Left, window.Right));
        Assert.Equal(MathF.Round(ChatPlace.RoundWidth * 3440), window.Width);
        Assert.Equal(MathF.Round(ChatPlace.RoundTop * 1440), window.Top); // its share's top, as before
        Assert.Equal(MathF.Round(ChatPlace.MinHeight * WindowScale(1440)), window.Height); // its least height at the window's scale, over its share's
    }

    [Fact]
    public void AWindowTooTallForTheRoomAboveTheRowIsMadeLowerNotPushedOffTheTop()
    {
        // a window scale so large that its least height is more than the screen above the row
        var metrics = new HudMetrics(1920, 1080, 1f);
        HudRect window = ChatPlace.RoundDefault(metrics, 10f);
        Assert.Equal(0f, window.Top);
        Assert.Equal(ChatPlace.BottomClear(metrics, window.Left, window.Right), window.Bottom);
    }

    [Fact]
    public void SavedGeometryWinsOverTheDefault()
    {
        HudRect fallback = ChatPlace.RoundDefault(new HudMetrics(1920, 1080, 1f), 1.6f);
        // none saved: the default
        Assert.Equal(fallback, ChatPlace.Placed(fallback, 1920, 1080, 1.6f, null, null));
        // a place and a size the player gave it: theirs (the size at scale 1, shown at the window's scale), even over the bar
        Assert.Equal(new HudRect(960, 540, 800, 480), ChatPlace.Placed(fallback, 1920, 1080, 1.6f, (0.5f, 0.5f), (500f, 300f)));
        Assert.Equal(new HudRect(480, 540, 800, 380), ChatPlace.Placed(fallback, 1920, 1080, 2f, (0.25f, 0.5f), (400f, 190f)));
        // one without the other: the saved one and the default's other
        Assert.Equal(new HudRect(192, 540, fallback.Width, fallback.Height), ChatPlace.Placed(fallback, 1920, 1080, 1.6f, (0.1f, 0.5f), null));
        Assert.Equal(new HudRect(fallback.Left, fallback.Top, 640, 400), ChatPlace.Placed(fallback, 1920, 1080, 1.6f, null, (400f, 250f)));
        // a saved place that would leave the screen is moved back onto it
        Assert.Equal(new HudRect(1120, 600, 800, 480), ChatPlace.Placed(fallback, 1920, 1080, 1.6f, (0.9f, 0.9f), (500f, 300f)));
    }

    [Theory]
    [InlineData(false, false, false, UiTokens.ChatRestAlpha)]
    [InlineData(false, false, true, UiTokens.ChatRestAlpha)] // the captured pointer is not hovering it
    [InlineData(false, true, false, UiTokens.ChatRestAlpha)] // under Tab, the pointer elsewhere
    [InlineData(false, true, true, 1f)] // under Tab, the pointer over it
    [InlineData(true, false, false, 1f)] // typing
    [InlineData(true, true, false, 1f)]
    [InlineData(true, true, true, 1f)]
    public void TheBackingIsSeeThroughUnlessTypingOrHoveredUnderTab(bool typing, bool cursorMode, bool over, float alpha)
        => Assert.Equal(alpha, ChatPlace.BackingAlpha(typing, cursorMode, over));

    [Fact]
    public void AtRestOnlyTheTextShows() => Assert.Equal(0f, UiTokens.ChatRestAlpha);

    [Theory]
    [InlineData(0.5f, UiTokens.ChatRestAlpha, true)] // at rest: outlined, as before
    [InlineData(0.5f, 1f, false)] // typing over a backing: plain, as before
    [InlineData(1f, 1f, false)]
    [InlineData(0f, 1f, true)] // chat.md 7.1: no backing at all, so the text keeps its outline even while typing
    [InlineData(0f, UiTokens.ChatRestAlpha, true)]
    public void TheTextKeepsItsOutlineWhenThereIsNoBacking(float opacity, float backing, bool outlined)
        => Assert.Equal(outlined, ChatPlace.TextOutlined(opacity, backing));

    [Fact]
    public void TheRoundsRowsAreHiddenAtRestAndShownByAChatKeyUntilSentCancelledOrLeft()
    {
        var rows = new ChatInputRows { Round = true };
        Assert.False(rows.Shown);
        // a chat key (Say, Radio, Me, OOC, ...: each focuses the input through the same call)
        rows.Type();
        Assert.True(rows.Shown);
        Assert.True(rows.Sent()); // sent: the input lets the keyboard go
        Assert.False(rows.Shown);
        rows.Type();
        rows.Leave(); // Esc
        Assert.False(rows.Shown);
        rows.Type();
        rows.Leave(); // the input lost the keyboard
        Assert.False(rows.Shown);
    }

    [Fact]
    public void AClickOnTheWindowsOwnBodyShowsTheRowsUnderTabOnly()
    {
        var rows = new ChatInputRows { Round = true };
        Assert.False(rows.Click(cursorMode: false, onBody: true));
        Assert.False(rows.Shown);
        // a click on another window, a menu or a modal drawn over the chat, or on one of its buttons or scroll bars, is not a click on its body
        Assert.False(rows.Click(cursorMode: true, onBody: false));
        Assert.False(rows.Shown);
        Assert.True(rows.Click(cursorMode: true, onBody: true));
        Assert.True(rows.Shown);
        rows.Leave();
        Assert.False(rows.Shown);
    }

    [Fact]
    public void TheLobbysWindowAlwaysShowsTheRows()
    {
        var rows = new ChatInputRows();
        Assert.True(rows.Shown);
        rows.Type();
        Assert.False(rows.Sent()); // the lobby's input keeps the keyboard after a send
        Assert.True(rows.Shown);
        rows.Leave();
        Assert.True(rows.Shown);
        rows.Round = true; // not typing: the round's rows hide
        Assert.False(rows.Shown);
        rows.Round = false;
        Assert.True(rows.Shown);
    }

    [Fact]
    public void TheRowsStayShownWhileTheInputHasTheKeyboardWhenTheLobbyBecomesTheRound()
    {
        // the player clicked into the lobby's input (focus gained), or sent a line there and kept typing; then the round starts
        var rows = new ChatInputRows();
        rows.Type();
        Assert.False(rows.Sent());
        rows.Round = true;
        Assert.True(rows.Shown); // never hidden under a focused input
        rows.Round = false;
        rows.Round = true;
        Assert.True(rows.Shown);
        rows.Leave(); // until the input loses the keyboard
        Assert.False(rows.Shown);
    }

    [Fact]
    public void ALineTypedWhenTheInterfaceWasHiddenTakesTheKeyboardBackOnlyIfNothingElseTookIt()
    {
        // taken back: hidden while typing, still pending while hidden, then visible again with nothing else focused
        var rows = new ChatInputRows { Round = true };
        rows.Type();
        rows.LostWhileHidden();
        Assert.True(rows.Shown);
        Assert.Equal(ChatResume.Waiting, rows.Resume(inputVisible: false, otherFocused: false));
        Assert.True(rows.Shown);
        Assert.Equal(ChatResume.TakeBack, rows.Resume(inputVisible: true, otherFocused: false));
        Assert.True(rows.Shown);
        Assert.Equal(ChatResume.None, rows.Resume(inputVisible: true, otherFocused: false)); // once

        // dropped: the player typed in the dev console or a tgui window's field while the interface was hidden
        rows.LostWhileHidden();
        Assert.Equal(ChatResume.Dropped, rows.Resume(inputVisible: false, otherFocused: true));
        Assert.False(rows.Shown);
        Assert.Equal(ChatResume.None, rows.Resume(inputVisible: true, otherFocused: false));

        // dropped too when the other field holds the keyboard as the interface shows again
        rows.Type();
        rows.LostWhileHidden();
        Assert.Equal(ChatResume.Dropped, rows.Resume(inputVisible: true, otherFocused: true));
        Assert.False(rows.Shown);

        // nothing pending when the input was not typing, or after the window closed
        rows.LostWhileHidden();
        Assert.Equal(ChatResume.None, rows.Resume(inputVisible: true, otherFocused: false));
        rows.Type();
        rows.LostWhileHidden();
        rows.Leave();
        Assert.Equal(ChatResume.None, rows.Resume(inputVisible: true, otherFocused: false));
    }

    [Fact]
    public void APlaceOrSizeIsSavedOnlyWhenAMoveOrAResizeChangedIt()
    {
        var at = new HudRect(12, 562, 468.125f, 240);
        Assert.False(ChatPlace.GeometryChanged(at, at)); // a click on the title bar or an edge without moving
        Assert.False(ChatPlace.GeometryChanged(at, new HudRect(12, 562, 468.125f, 240)));
        Assert.True(ChatPlace.GeometryChanged(at, at with { Left = 13 })); // moved
        Assert.True(ChatPlace.GeometryChanged(at, at with { Top = 500 }));
        Assert.True(ChatPlace.GeometryChanged(at, at with { Width = 500 })); // resized
        Assert.True(ChatPlace.GeometryChanged(at, at with { Height = 300 }));
    }

    [Fact]
    public void AnOldLineFadesAfterTheDelayAndARepeatStartsItAgain()
    {
        Assert.Equal(1f, ChatFade.Alpha(60, 60));
        Assert.Equal(0.5f, ChatFade.Alpha(60 + ChatFade.Seconds / 2, 60));
        Assert.Equal(0f, ChatFade.Alpha(60 + ChatFade.Seconds, 60));

        var log = new ChatLog();
        var bands = new List<(int End, float Alpha)>();
        ChatFade.Bands(log.Visible, 0, 60, bands);
        Assert.Empty(bands);
        log.Add(ChatLog.TypeOoc, "a", 0);
        log.Add(ChatLog.TypeOoc, "b", 0);
        log.Add(ChatLog.TypeOoc, "c", 10);
        ChatFade.Bands(log.Visible, 50, 60, bands);
        Assert.Empty(bands); // all whole
        ChatFade.Bands(log.Visible, 62, 60, bands);
        Assert.Equal(new[] { (2, 0.5f) }, bands); // a and b half gone, c whole
        ChatFade.Bands(log.Visible, 72, 60, bands);
        Assert.Equal(new[] { (2, 0f), (3, 0.5f) }, bands);
        log.Add(ChatLog.TypeOoc, "c", 14);
        Assert.Equal(2, log.Visible[2].Times);
        ChatFade.Bands(log.Visible, 72, 60, bands);
        Assert.Equal(new[] { (2, 0f) }, bands); // c came again at 14: whole until 74
    }

    [Fact]
    public void TheFadeNeverHasMoreBandsThanItsShader()
    {
        var log = new ChatLog();
        for (int i = 0; i < 400; i++)
            log.Add(ChatLog.TypeOoc, "line " + i, i % 2 * 100);
        var bands = new List<(int End, float Alpha)>();
        ChatFade.Bands(log.Visible, 110, 60, bands);
        Assert.Equal(ChatFade.MaxBands, bands.Count);
    }
}
