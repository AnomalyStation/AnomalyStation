using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The chat's flattened pictures through the real server: a player examines a wallet holding the captain's spare ID. The examine's
/// title starts with the wallet's flat icon (wallets.dm:82, getFlatIcon), a recipe of its layers (the wallet, the card with its trim,
/// the wallet's flap) that the client draws stacked from its own icons, where the bare wallet's picture shows no card. With the emoji
/// on, a :word: of the emoji set said in OOC reaches the hearer's chat as the set's picture (emoji_parse.dm), and a line in a language the
/// hearer lacks shows the language's icon in front of its runechat text (chatmessage.dm:177).
/// </summary>
public class ChatIconsGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static ClickTarget On(atom a) => new(TargetKind.Entity, a.dm_id, 0, 0, 0, 16, 16);

    private static turf Beside(mob me) => Dm.each(range(1, me)).OfType<turf>()
        .Where(t => t is turf_open && !Dm.truthy(t.density) && t != me.loc && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density)))
        .First();

    [Fact]
    public void An_examined_wallet_shows_its_card_in_its_chat_picture()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19122, TimeoutSteps = 4000 });
        RealHeadlessWorld.Player p = w.Join("Examiner");
        var me = (mob_living_carbon_human)w.MobOf(p);
        var chat = new List<ServerText>();
        p.Client.ServerTextReceived += chat.Add;
        w.Run(10);
        var wallet = In(w, () =>
        {
            var made = Dm.@new<obj_item_storage_wallet>(Beside(me));
            Waiting.NoSleep(Dm.@new<obj_item_card_id_advanced_gold_captains_spare>(made.loc).forceMove(made));
            return made;
        });
        w.Run(Second);
        int bootRuntimes = w.World.RuntimeErrorCount;

        chat.Clear();
        Assert.True(p.Session.Click(On(wallet), ClickButton.Left, ClickModifiers.Shift));
        w.Run(Second);
        ServerText line = chat.LastOrDefault(t => t.Html.Contains("<img", StringComparison.Ordinal) && t.Html.Contains("wallet", StringComparison.Ordinal));
        Assert.True(line.Html != null, "no examine picture: " + string.Join(" | ", chat.Select(t => t.Html)));

        // the client's chat reads the line's picture as tg's icon-sized image, its source the flat icon's recipe
        var spans = new List<ChatSpan>();
        HtmlText.ToPlain(line.Html, null, spans);
        string source = spans.Select(s => s.Style.Image).First(i => i != null);
        output.WriteLine("the wallet's picture: " + source);
        Assert.StartsWith(IconOps.Prefix + "icons/blanks/32x32.dmi|nothing|", source, StringComparison.Ordinal);
        string recipe = Uri.UnescapeDataString(source);
        Assert.Contains("storage.dmi,wallet|", recipe, StringComparison.Ordinal);
        Assert.Contains("card.dmi,card_gold|", recipe, StringComparison.Ordinal);
        Assert.Contains("storage.dmi,wallet_overlay|", recipe, StringComparison.Ordinal);
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);

        string root = Anomaly.Server.Tests.M3Maps.I1d.MetaPictureTests.IconRoot();
        if (root == null)
        {
            output.WriteLine("no converted icons (tools/Anomaly.Tools.Icons): the picture is not drawn");
            return;
        }
        var library = new IconLibrary(new DirectoryIconFiles(root));
        Raster Drawn(string resource, string state)
        {
            IIconState shown = null;
            Assert.True(library.TryGetIcon(resource, out IIcon icon) && icon.TryGetShown(state, out shown), string.Join("; ", library.Problems));
            return shown.Get(0, 0);
        }
        Raster flat = Drawn(source, ""), bare = Drawn("icons/obj/storage/storage.dmi", "wallet");
        Assert.Empty(library.Problems);
        Assert.Equal((bare.Width, bare.Height), (flat.Width, flat.Height));
        int differing = 0;
        for (int y = 0; y < flat.Height; y++)
            for (int x = 0; x < flat.Width; x++)
                if (flat.Get(x, y) != bare.Get(x, y))
                    differing++;
        output.WriteLine($"the card and the flap change {differing} pixels of the wallet's picture");
        Assert.True(differing > 0, "the card is drawn over the wallet");
    }

    [Fact]
    public void An_ooc_emoji_and_a_foreign_languages_icon_reach_the_hearer()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19126, TimeoutSteps = 4000 });
        RealHeadlessWorld.Player speaker = w.Join("Speaker"), hearer = w.Join("Hearer");
        var speakerMob = (mob_living_carbon_human)w.MobOf(speaker);
        var hearerMob = (mob_living_carbon_human)w.MobOf(hearer);
        var chat = new List<ServerText>();
        var runes = new List<RunechatMessage>();
        hearer.Client.ServerTextReceived += chat.Add;
        hearer.Client.RunechatReceived += runes.Add;
        w.Run(4 * Second);
        In(w, () =>
        {
            ((datum_config_entry)config.entries_by_type[typeof(datum_config_entry_flag_emojis)]).config_entry_value = 1f;
            Waiting.NoSleep(hearerMob.forceMove(Beside(speakerMob)));
            speakerMob.grant_language(typeof(datum_language_draconic));
            return 0;
        });
        w.Run(Second);
        int bootRuntimes = w.World.RuntimeErrorCount;

        // an emoji in an OOC line (ooc.dm:57): the hearer's chat line holds the emoji set's picture, which its client reads as an icon-sized image
        chat.Clear();
        speaker.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Ooc, "look :ai: here", false));
        w.Run(Second);
        ServerText said = chat.LastOrDefault(t => t.Html.Contains("look", StringComparison.Ordinal));
        Assert.True(said.Html != null, "the line was not heard: " + string.Join(" | ", chat.Select(t => t.Html)));
        var spans = new List<ChatSpan>();
        string plain = HtmlText.ToPlain(said.Html, null, spans);
        Assert.DoesNotContain(":ai:", plain, StringComparison.Ordinal);
        string emoji = spans.Select(s => s.Style.Image).FirstOrDefault(i => i != null && i.Contains("emoji.dmi", StringComparison.Ordinal));
        Assert.True(emoji != null, said.Html);
        Assert.StartsWith(IconOps.Prefix + "icons/ui/chat/emoji.dmi|ai|", emoji, StringComparison.Ordinal);

        // a draconic line: the hearer, who lacks Draconic, sees its icon in front of the runechat text over the speaker
        runes.Clear();
        In(w, () => { Waiting.NoSleep(speakerMob.say("hsss", language: typeof(datum_language_draconic))); return 0; });
        w.Run(Second);
        long speakerId = In(w, () => speakerMob.dm_id);
        RunechatMessage rune = runes.LastOrDefault(m => m.Target == speakerId);
        Assert.True(rune.Maptext != null, "no runechat line over the speaker");
        List<string> pictures = RunechatModel.PicturesOf(rune.Maptext);
        output.WriteLine("the runechat line: " + rune.Maptext);
        Assert.Single(pictures);
        Assert.StartsWith(IconOps.Prefix + "icons/ui/chat/language.dmi|lizard|", pictures[0], StringComparison.Ordinal);
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);

        string root = Anomaly.Server.Tests.M3Maps.I1d.MetaPictureTests.IconRoot();
        if (root == null)
        {
            output.WriteLine("no converted icons (tools/Anomaly.Tools.Icons): the pictures are not drawn");
            return;
        }
        var library = new IconLibrary(new DirectoryIconFiles(root));
        foreach ((string resource, int size) in new[] { (emoji, 16), (pictures[0], 9) })
        {
            IIconState shown = null;
            Assert.True(library.TryGetIcon(resource, out IIcon icon) && icon.TryGetShown("", out shown), string.Join("; ", library.Problems));
            Raster drawn = shown.Get(0, 0);
            Assert.Equal((size, size), (drawn.Width, drawn.Height)); // emoji.dmi is 16 px; the language icon is at tg's CHAT_MESSAGE_ICON_SIZE
            Assert.Contains(Enumerable.Range(0, drawn.Width * drawn.Height), i => drawn.Get(i % drawn.Width, i / drawn.Width) != default);
        }
        Assert.Empty(library.Problems);
    }

    /// <summary>DV1742: a player whose chat translator is on has its picture in front of their name, but not under a borrowed voice.</summary>
    [Fact]
    public void A_player_with_the_chat_translator_has_its_picture_by_their_name()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19127, TimeoutSteps = 4000 });
        RealHeadlessWorld.Player speaker = w.Join("Speaker"), hearer = w.Join("Hearer");
        var speakerMob = (mob_living_carbon_human)w.MobOf(speaker);
        var hearerMob = (mob_living_carbon_human)w.MobOf(hearer);
        var chat = new List<ServerText>();
        hearer.Client.ServerTextReceived += chat.Add;
        w.Run(4 * Second);
        In(w, () => { Waiting.NoSleep(hearerMob.forceMove(Beside(speakerMob))); return 0; });
        w.Run(Second);
        int bootRuntimes = w.World.RuntimeErrorCount;

        // the heard line's words are "marker"; its picture is the translator's, and the name after it is still the link that mentions the speaker
        void Heard(string marker, string type, bool picture, string name)
        {
            w.Run(4 * Second); // a station-bounced radio waits 2 s for the telecomms, which this world lacks
            ServerText line = chat.LastOrDefault(t => t.Html.Contains(marker, StringComparison.OrdinalIgnoreCase));
            Assert.True(line.Html != null, marker + " was not heard: " + string.Join(" | ", chat.Select(t => t.Html)));
            output.WriteLine(line.Html);
            ChatEntry entry = new ChatLog().Add(type, line.Html, 0);
            ChatSpan[] pictures = (entry.Spans ?? new List<ChatSpan>()).Where(s => s.Style.Image?.Contains("chat_translation.dmi", StringComparison.Ordinal) == true).ToArray();
            Assert.Equal(picture ? 1 : 0, pictures.Length);
            if (picture)
                Assert.False(string.IsNullOrEmpty(pictures[0].Style.Tip), "the picture has a tooltip");
            ChatLink link = Assert.Single(entry.Links, l => ChatMentions.TryTarget(l.Href, out _));
            Assert.Equal(name, entry.Plain.Substring(link.Start, link.Length));
            if (picture)
                Assert.True(pictures[0].Start < link.Start, "the picture stands in front of the name");
        }
        void Say(string words) => In(w, () => { Waiting.NoSleep(speakerMob.say(words)); return 0; });
        obj_item_radio radio = In(w, () => Dm.@new<obj_item_radio>(hearerMob.loc));
        void Radio(string words) => In(w, () => radio.talk_into(speakerMob, words));

        string own = In(w, () => Dm.str(speakerMob.real_name));
        Say("before");
        Heard("before", ChatLog.TypeLocalChat, false, own);

        speaker.Session.Options.ChatTranslation = true;
        w.Run(Second);
        Say("aloud");
        Heard("aloud", ChatLog.TypeLocalChat, true, own);
        Radio("over the radio");
        Heard("over the radio", ChatLog.TypeRadio, true, own);
        speaker.Session.Say(new SayOut(SayTypes.Entry, SayChannels.Ooc, "out of character", false));
        Heard("out of character", ChatLog.TypeOoc, true, "Speaker");

        In(w, () => { speakerMob.override_voice = "Somebody Else"; return 0; });
        Radio("borrowed voice");
        Heard("borrowed voice", ChatLog.TypeRadio, false, "Somebody Else");
        In(w, () => { speakerMob.override_voice = ""; return 0; });

        speaker.Session.Options.ChatTranslation = false;
        w.Run(Second);
        Say("off again");
        Heard("off again", ChatLog.TypeLocalChat, false, own);

        speaker.Session.Options.ChatTranslation = true;
        w.Run(Second);
        In(w, () => { hearerMob.ghostize(Dm.FALSE); return 0; });
        w.Run(Second);
        In(w, () => speakerMob.say_dead("from beyond"));
        Heard("from beyond", ChatLog.TypeDeadChat, true, own);
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);

        string root = Anomaly.Server.Tests.M3Maps.I1d.MetaPictureTests.IconRoot();
        if (root != null)
            Assert.True(new IconLibrary(new DirectoryIconFiles(root)).TryGetIcon("icons/obj/custom/chat_translation.dmi", out IIcon icon) && icon.TryGetState("on", out _));
    }
}
