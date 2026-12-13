using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Core.Tests.M4bAudio;
using Xunit;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tests.Gaps;

/// <summary>DEVIATION(DV1089): a typed "*word" that is no emote is a custom emote with that text; known emotes, the help list and forced emotes are tg's.</summary>
public class UnknownEmoteTests
{
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Bob) Room(ulong seed)
    {
        var r = new AudioRoom(11, 9, seed: seed);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(3, 4, "Bob");
        r.Step(Second);
        return (r, feed, bob);
    }

    private static string Diag(AudioRoom r, Feed feed) =>
        "chat: " + string.Join(" | ", feed.Chat.Select(c => c.Html)) + " runtimes: " + string.Join("\n", r.Room.RuntimeText);

    // what the say line does with a leading "*" (tg's check_emote), as a player typing it
    private static void Typed(AudioRoom r, mob who, string text, bool forced = false)
    {
        r.In(() => who.check_emote(text, forced ? TRUE : FALSE));
        r.Step(2);
    }

    [Fact]
    public void AKnownEmoteStaysTgsAndDoesNotBecomeACustomOne()
    {
        var (r, feed, bob) = Room(17360);
        Typed(r, bob, "*scream");
        Assert.True(feed.Any("screams"), Diag(r, feed));
        Assert.False(feed.Any("does not exist"), Diag(r, feed));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnUnknownWordIsACustomEmoteWithTheTextAfterIt()
    {
        var (r, feed, bob) = Room(17361);
        Typed(r, bob, "*waggles happily");
        Assert.True(feed.Any("waggles happily"), Diag(r, feed));
        Assert.False(feed.Any("does not exist"), Diag(r, feed));
        r.Step(5 * Second); // the custom emote has its own cooldown
        Typed(r, bob, "*blorp");
        Assert.True(feed.Any("blorp"), Diag(r, feed));
        r.AssertNoRuntimes();
    }

    // through the say line, which sanitizes the text once before check_emote reads the "*": the custom emote must not sanitize it again
    [Fact]
    public void AnUnknownWordEmoteIsEncodedOnceNotTwice()
    {
        var (r, feed, bob) = Room(17364);
        r.In(() => Waiting.NoSleep(bob.say("*waggles at Bob's door & \"Tom\" <3")));
        r.Step(2);
        Assert.True(feed.Any("waggles at Bob&#39;s door &amp; &quot;Tom&quot; &lt;3"), Diag(r, feed));
        Assert.DoesNotContain(feed.Chat, c => c.Html.Contains("&amp;#", StringComparison.Ordinal) || c.Html.Contains("&amp;amp;", StringComparison.Ordinal) || c.Html.Contains("&amp;lt;", StringComparison.Ordinal));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheHelpListStaysTgsAndABlankEmoteGetsTgsAnswer()
    {
        var (r, feed, bob) = Room(17362);
        Typed(r, bob, "*help");
        Assert.True(feed.Any("Available emotes"), Diag(r, feed));
        feed.Chat.Clear();
        Typed(r, bob, "*");
        Typed(r, bob, "*   ");
        Assert.Equal(2, feed.Chat.Count(c => c.Html.Contains("does not exist", StringComparison.Ordinal)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnEmoteAnotherSystemForcesStillFailsQuietly()
    {
        var (r, feed, bob) = Room(17363);
        feed.Chat.Clear();
        Typed(r, bob, "*waggles happily", forced: true);
        Assert.DoesNotContain(feed.Chat, c => c.Html.Contains("waggles", StringComparison.Ordinal) || c.Html.Contains("does not exist", StringComparison.Ordinal));
        r.AssertNoRuntimes();
    }
}
