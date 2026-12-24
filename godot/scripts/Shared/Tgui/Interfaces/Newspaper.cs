using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_Newspaper;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/Newspaper.tsx (silicons SI6b, D326: the printed
// newspaper): the previous and next page buttons, the title page with its table of contents, a channel's page with its stories, the
// last page's wanted issue, and a page's scribble. The stories' HTML is drawn as tg's processed text; the photos' images are drawn
// from their image resources. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class Newspaper
{
    // tg: Newspaper.tsx:38
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        IReadOnlyList<UiValue> channels = data.Get("channels")?.Items ?? Array.Empty<UiValue>();
        double currentPage = data.Num("current_page");
        string scribble = data.Str("scribble_message");

        var content = new UiNode(UiKind.Box) { Key = "paper", Background = "#858387" }.With(
            new UiNode(UiKind.Section) { Key = "pages" }.With(
                new UiNode(UiKind.Button) { Key = "prev", Icon = "arrow-left", Width = "49%", Disabled = currentPage == 0, Text = Tx.previous_page.Text, OnClick = () => c.Act("prev_page") },
                new UiNode(UiKind.Button) { Key = "next", Icon = "arrow-right", Width = "50%", Disabled = currentPage == channels.Count + 1, Text = Tx.next_page.Text, OnClick = () => c.Act("next_page") }),
            currentPage == channels.Count + 1 ? Ending(data) : currentPage != 0 ? Channel(data) : Intro(data, channels));
        if (!string.IsNullOrEmpty(scribble))
            content.With(new UiNode(UiKind.Box) { Key = "scribble", Rule = true, Text = scribble });
        return c.Window(300, 400, null, content);
    }

    // tg: Newspaper.tsx:85
    private static UiNode Intro(UiValue data, IReadOnlyList<UiValue> channels)
    {
        var section = new UiNode(UiKind.Section) { Key = "intro" }.With(
            new UiNode(UiKind.Box) { Key = "title", Bold = true, FontSize = "30px", Text = Tx.the_griffon.Text },
            new UiNode(UiKind.Box) { Key = "subtitle", Bold = true, FontSize = "15px", Text = Tx.for_use_on_space_facilities_only.Text },
            new UiNode(UiKind.Box) { Key = "contents", FontSize = "12px", Text = Tx.table_of_contents.Text });
        foreach (UiValue channel in channels)
            section.With(new UiNode(UiKind.Box) { Key = "page:" + TguiFormat.JsNumber(channel.Num("page_number")), Text = Loc.T(Tx.page, TguiFormat.JsNumber(channel.Num("page_number")), channel.Str("name")) });
        if (data.Truthy("wanted_criminal"))
            section.With(new UiNode(UiKind.Box) { Key = "wanted", Bold = true, Text = Tx.last_page_important_security_announcemen.Text });
        return section;
    }

    // tg: Newspaper.tsx:110
    private static UiNode Channel(UiValue data)
    {
        bool hasMessages = data.Truthy("channel_has_messages");
        var section = new UiNode(UiKind.Section) { Key = "channel" };
        foreach (UiValue channel in data.Get("channel_data")?.Items ?? Array.Empty<UiValue>())
        {
            var box = new UiNode(UiKind.Box) { Key = "channel:" + channel.Str("channel_name") }.With(
                new UiNode(UiKind.Box) { Key = "name", Bold = true, FontSize = "15px", Text = channel.Str("channel_name") },
                new UiNode(UiKind.Box) { Key = "author", FontSize = "12px", Text = Loc.T(Tx.channel_made_by, channel.Str("author_name")) });
            if (hasMessages)
            {
                int index = 0;
                foreach (UiValue message in channel.Get("channel_messages")?.Items ?? Array.Empty<UiValue>())
                {
                    // tg: {!!message.photo && <Image src={message.photo} />}: the story's photo, drawn from its image resource
                    box.With(
                        new UiNode(UiKind.Box) { Key = "message:" + index }.With(
                            new UiNode(UiKind.Html) { Key = "text", TextValue = Loc.TextOf(message.Str("message") ?? "") },
                            string.IsNullOrEmpty(message.Str("photo")) ? null : new UiNode(UiKind.Box) { Key = "photo", DmIcon = message.Str("photo"), DmIconState = "", Width = "160px", Height = "160px" },
                            new UiNode(UiKind.Box) { Key = "writer", Text = Loc.T(Tx.written_by, message.Str("author")) }),
                        new UiNode(UiKind.Divider) { Key = "divider:" + index });
                    index++;
                }
            }
            else
                box.With(new UiNode(UiKind.Box) { Key = "empty", Text = Tx.no_feed_stories_stem_from_this_channel.Text });
            section.With(box);
        }
        return section;
    }

    // tg: Newspaper.tsx:144
    private static UiNode Ending(UiValue data)
    {
        string criminal = data.Str("wanted_criminal");
        if (string.IsNullOrEmpty(criminal))
            return new UiNode(UiKind.Section) { Key = "ending" }.With(new UiNode(UiKind.Box) { Key = "ads", Text = Tx.apart_from_some_uninteresting_classified.Text });
        // tg: {!!wanted_photo && <Image src={wanted_photo} />}: the wanted photo, drawn from its image resource
        return new UiNode(UiKind.Section) { Key = "ending" }.With(
            new UiNode(UiKind.Box) { Key = "wanted", Bold = true, FontSize = "15px", Text = Tx.wanted_issue.Text },
            new UiNode(UiKind.Box) { Key = "criminal", FontSize = "12px", Text = Loc.T(Tx.criminal_name, criminal) },
            new UiNode(UiKind.Box) { Key = "body", Text = Loc.T(Tx.description, data.Str("wanted_body")) },
            string.IsNullOrEmpty(data.Str("wanted_photo")) ? null : new UiNode(UiKind.Box) { Key = "photo", DmIcon = data.Str("wanted_photo"), DmIconState = "", Width = "160px", Height = "160px" });
    }
}
