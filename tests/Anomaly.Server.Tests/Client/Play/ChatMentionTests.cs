using System.Collections.Generic;
using System.Linq;
using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>Mentions: a click on a line's speaker puts "@Name" into the input, and the server marks "@Name" of a player who exists.</summary>
public class ChatMentionTests
{
    // tg's say line (say.dm compose_message) and OOC line (ooc.dm), as the port's server writes them
    private static string Say(string speaker, string words, string radio = null) =>
        $"<span class='{(radio != null ? "medradio" : "game say")}' ><span class='name'>{(radio != null ? "[" + radio + "] " : "")}<span class='tooltip_subtle' title='a voice'>{speaker}</span></span> <span class='message'>says, \"<span class=''>{words}</span>\"</span></span>";

    private static string Ooc(string key, string words) =>
        $"<span class='ooc'><span class='prefix'>OOC:</span> <EM>{key}:</EM> <span class='message linkify'>{words}</span></span>";

    private static MentionTarget Target(ChatEntry entry)
    {
        ChatLink link = Assert.Single(entry.Links);
        Assert.True(ChatMentions.TryTarget(link.Href, out MentionTarget who));
        Assert.Equal(who.Name, entry.Plain.Substring(link.Start, link.Length));
        return who;
    }

    [Fact]
    public void ASpeakersNameIsALink()
    {
        var log = new ChatLog();
        Assert.Equal(new MentionTarget(ChatLog.TypeLocalChat, null, "Angel O'Lacon"), Target(log.Add(ChatLog.TypeLocalChat, Say("Angel O&#39;Lacon", "Hello"), 0)));
        Assert.Equal(new MentionTarget(ChatLog.TypeRadio, "Medical", "Bo Li"), Target(log.Add(ChatLog.TypeRadio, Say("Bo Li", "Help: now", "Medical"), 1)));
        Assert.Equal(new MentionTarget(ChatLog.TypeOoc, null, "Chatty"), Target(log.Add(ChatLog.TypeOoc, Ooc("Chatty", "hi: all"), 2)));
        Assert.Equal("Admin", Target(log.Add(ChatLog.TypeOoc, Ooc("Admin/(Hidden)", "hi"), 3)).Name);
        Assert.Equal("Unknown", Target(log.Add(ChatLog.TypeLocalChat, Say("Unknown (as Bo Li)", "Hello"), 4)).Name);

        // the AI's tracking link stays the name's only link, and a line nobody said has none
        ChatEntry tracked = log.Add(ChatLog.TypeLocalChat, Say("<a href='byond://?src=1;track=Bo'>Bo Li (Cook)</a>", "Hello"), 5);
        Assert.Equal("byond://?src=1;track=Bo", Assert.Single(tracked.Links).Href);
        Assert.Null(log.Add(ChatLog.TypeInfo, "<span class='notice'>That's <b>Bo Li</b>.</span>", 6).Links);
    }

    [Theory]
    [InlineData("@Bo Li, come here", "[Bo Li], come here")]
    [InlineData("@bo li come", "[bo li] come")]
    [InlineData("ask @Bo, &#34;@Ann O&#39;Neil&#34;", "ask [Bo], &#34;[Ann O&#39;Neil]&#34;")]
    [InlineData("@hello", "@hello")] // nobody of that name
    [InlineData("@Bob and @Bo Lincoln", "@Bob and [Bo] Lincoln")]
    [InlineData("mail x@Bo or @ Bo", "mail x@Bo or @ Bo")]
    public void OnlyThePlayersWhoExistAreMarked(string words, string expected)
    {
        var names = new[] { "Bo", "Bo Li", "Ann O&#39;Neil" };
        string html = Say("@Bo", words);
        Assert.Equal(Say("@Bo", expected.Replace("[", "<span class='mention'>").Replace("]", "</span>")), ChatMentionMarks.Mark(html, ChatMentionMarks.WordsAt(html), names));
    }

    [Fact]
    public void OnlySaidLinesHoldMentions()
    {
        Assert.Equal(-1, ChatMentionMarks.WordsAt("<span class='notice'>write to @Bo</span>"));
        Assert.Equal(-1, ChatMentionMarks.WordsAt(Say("@Bo", "hi")));
        Assert.True(ChatMentionMarks.IsOoc(Ooc("Chatty", "hi")));
        Assert.False(ChatMentionMarks.IsOoc(Say("Bo", "hi")));
        // the text over a head: the bare name
        Assert.Equal("<span>Bo, @hello</span>", ChatMentionMarks.Mark("<span>@Bo, @hello</span>", 0, new[] { "Bo" }, plain: true));
    }

    [Fact]
    public void AMentionOfThePlayerMarksTheLineSilently()
    {
        var highlighter = new ChatHighlighter(new ChatHighlightOptions { Auto = false }, null);
        ChatHighlight Match(string words) =>
            highlighter.Match(HtmlText.ToPlain(Say("Ann", words)), Say("Ann", words), 10, own: new[] { "Bo Li" });
        ChatHighlight own = Match("<span class='mention'>Bo Li</span>, hi");
        Assert.Equal((ChatMentions.OwnRgba, (string)null), (own.Whole, own.Sound));
        Assert.NotNull(Match("<span class='mention'>bo</span>, hi")); // a part of the name
        Assert.Null(Match("<span class='mention'>Cy</span>, hi"));
        Assert.Null(Match("@Bo Li, hi"));

        var spans = new List<ChatSpan>();
        string plain = HtmlText.ToPlain(Say("Ann", "<span class='mention'>Cy</span>, hi"), new List<ChatLink>(), spans);
        ChatSpan marked = Assert.Single(spans, s => s.Style.Rgba == ChatMentions.Rgba);
        Assert.Equal("Cy", plain.Substring(marked.Start, marked.Length));
    }

    [Fact]
    public void AClickedNameGoesIntoTheLine()
    {
        var input = new ChatInputModel(_ => { });
        input.SetRadioPrefixes(new[] { ":m " });
        var medical = new MentionTarget(ChatLog.TypeRadio, "Medical", "Bo Li");

        // a new line answers where the clicked one was said
        Assert.Equal(8, input.Mention(medical, 0, 0));
        Assert.Equal(("@Bo Li, ", ":m "), (input.Value, input.Prefix));

        // a line being typed keeps its channel, and the name goes in at the caret
        input.Input("ask about it", 1);
        Assert.Equal(11, input.Mention(new MentionTarget(ChatLog.TypeOoc, null, "Chatty"), 3, 1));
        Assert.Equal(("ask @Chatty about it", ":m "), (input.Value, input.Prefix));

        input.Input("", 2);
        input.Mention(new MentionTarget(ChatLog.TypeOoc, null, "Chatty"), 0, 2);
        Assert.Equal((SayChannels.Ooc, "@Chatty, "), (input.Channel, input.Value));
        input.Input("", 3);
        input.Mention(new MentionTarget(ChatLog.TypeLocalChat, null, "Bo Li"), 0, 3);
        Assert.Equal((SayChannels.Say, (string)null), (input.Channel, input.Prefix));
        input.Input("", 4);
        input.SetChannel(ChatInputModel.Whisper);
        input.Mention(new MentionTarget(ChatLog.TypeLocalChat, null, "Bo Li"), 0, 4);
        Assert.Equal(ChatInputModel.Whisper, input.Channel);

        // no room for the whole name: the line stays as it is
        string full = new('x', input.MaxLength - 2);
        input.Input(full, 5);
        Assert.Equal(4, input.Mention(medical, 4, 5));
        Assert.Equal(full, input.Value);
    }
}
