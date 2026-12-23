using System.Text.RegularExpressions;
using Anomaly.Core.DmShim;
using Anomaly.Core.Tg;

namespace Anomaly.Server;

/// <summary>
/// Mentions in the chat: "@Name" in what someone says becomes the name in a "mention" span, which the client draws marked. Only the server knows
/// who exists, so it decides: "@" before any other word stays as it was typed.
/// </summary>
public static class ChatMentionMarks
{
    // tg's element of what is said (say.dm compose_message, ooc.dm, mob_say.dm's deadchat), and tg's classes of an OOC line
    private static readonly Regex Said = new(@"<span class=['""]message\b[^>]*>", RegexOptions.CultureInvariant);
    private static readonly Regex OocLine = new(@"<span class=['""](?:ooc|oocplain|adminooc|adminobserverooc)['""]", RegexOptions.CultureInvariant);

    /// <summary>The place of a said line's words in its HTML when they may hold a mention, else -1.</summary>
    public static int WordsAt(string html) =>
        html.Contains('@') && Said.Match(html) is { Success: true } said && html.IndexOf('@', said.Index + said.Length) >= 0 ? said.Index + said.Length : -1;

    public static bool IsOoc(string html) => OocLine.IsMatch(html);

    private static readonly Regex Mention = new(@"<span class='mention'>(.*?)</span>", RegexOptions.CultureInvariant);

    /// <summary>The text as it was before <see cref="Mark"/> marked the mentions in it; the same string when it has none.</summary>
    public static string Unmark(string html) => html.Contains("<span class='mention'>") ? Mention.Replace(html, "@$1") : html;

    /// <summary>The line with each "@name" from <paramref name="from"/> on, for the longest of the HTML-encoded <paramref name="names"/> that stands there whole, as the name alone, in a "mention" span unless <paramref name="plain"/>.</summary>
    public static string Mark(string html, int from, IReadOnlyCollection<string> names, bool plain = false)
    {
        var sb = new System.Text.StringBuilder(html.Length + 64);
        int copied = 0;
        for (int at = html.IndexOf('@', from); at >= 0; at = html.IndexOf('@', at + 1))
        {
            // after a tag, an entity (a quote) or a space: not the "@" of an address or inside a link
            if (at > 0 && html[at - 1] is not ('>' or ';' or '"' or '(' or ',') && !char.IsWhiteSpace(html[at - 1]))
                continue;
            int length = 0;
            foreach (string name in names)
            {
                int end = at + 1 + name.Length;
                if (name.Length > length && end <= html.Length && string.Compare(html, at + 1, name, 0, name.Length, StringComparison.OrdinalIgnoreCase) == 0
                    && (end == html.Length || !char.IsLetterOrDigit(html[end])))
                    length = name.Length;
            }
            if (length == 0)
                continue;
            sb.Append(html, copied, at - copied).Append(plain ? "" : "<span class='mention'>").Append(html, at + 1, length).Append(plain ? "" : "</span>");
            copied = at + 1 + length;
            at += length;
        }
        return copied == 0 ? html : sb.Append(html, copied, html.Length - copied).ToString();
    }
}

public sealed partial class ServerHost
{
    // the names that can be mentioned, collected once in a tick (a line goes to every hearer)
    private readonly HashSet<string> _mentionable = new(StringComparer.OrdinalIgnoreCase), _mentionableKeys = new(StringComparer.OrdinalIgnoreCase);
    private long _mentionableAt = -1;

    private string MarkMentions(string html)
    {
        int words = ChatMentionMarks.WordsAt(html);
        return words < 0 ? html : ChatMentionMarks.Mark(html, words, ChatMentionMarks.IsOoc(html) ? Mentionable().Keys : Mentionable().Names);
    }

    // the text over a speaker's head: the name without its "@" there too
    private string BareMentions(string maptext) =>
        maptext?.Contains('@') == true ? ChatMentionMarks.Mark(maptext, 0, Mentionable().Names, plain: true) : maptext;

    private (HashSet<string> Names, HashSet<string> Keys) Mentionable()
    {
        if (_mentionableAt != Tick)
        {
            _mentionableAt = Tick;
            CollectMentionable();
        }
        return (_mentionable, _mentionableKeys);
    }

    private void CollectMentionable()
    {
        _mentionable.Clear();
        _mentionableKeys.Clear();
        // OOC knows the players by their keys, a hidden admin by the shown one only
        foreach (client c in Dm.each<client>(GlobalProcs.GLOB.clients))
            _mentionableKeys.Add(Dm.html_encode(Dm.truthy(c.holder?.fakekey) ? c.holder.fakekey : c.key));
        // in character: the names each player's mob goes by, its voice's too, so a borrowed name is marked like any other and gives nothing away
        foreach (mob m in Dm.each<mob>(GlobalProcs.GLOB.mob_list))
        {
            if (m is mob_dead_new_player || !Dm.truthy(m.key) && !Dm.truthy(m.mind?.key))
                continue;
            foreach (object known in new[] { m.name, m.real_name, m.get_voice() })
            {
                if (Dm.str(known) is not { Length: > 1 } name || name == "Unknown")
                    continue;
                _mentionable.Add(Dm.html_encode(name));
                foreach (string part in name.Split(' ')) // "Zig" for Zig Zax
                {
                    if (part.Length > 2)
                        _mentionable.Add(Dm.html_encode(part));
                }
            }
        }
        _mentionable.Remove("the");
        _mentionableKeys.Remove("");
    }
}
