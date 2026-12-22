using System.Linq;
using System.Text.RegularExpressions;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).
// Mentions in the chat: a click on a line's speaker puts "@Name" into the input, and the server sends the name of a player who exists in a
// "mention" span (ServerHost.Mentions.cs). The words go through say, the radio and OOC as any do; tg has the same only for admins (adminsay.dm).

/// <summary>Who a click on a line's speaker mentions, and where the line came: its type (<see cref="ChatLog"/>) and its radio label ("Medical"), if any.</summary>
public readonly record struct MentionTarget(string Type, string Radio, string Name);

public static class ChatMentions
{
    /// <summary>The colour of a mentioned name, and of the whole line that mentions the player.</summary>
    public const uint Rgba = 0x7FB8FFFF, OwnRgba = 0xFFDD44FF;

    private static readonly Regex Mentioned = new("<span class='mention'>([^<]*)</span>", RegexOptions.CultureInvariant);

    private const string Scheme = "mention:";

    // "Unknown (as Angel Lacon)", an admin's "key/(shown key)"
    private static readonly Regex NameTail = new(@"\s*/?\(.*$", RegexOptions.CultureInvariant | RegexOptions.Singleline);

    /// <summary>The link of a line's speaker, over the name in its plain text; null when the line has none or the name is a link already (the AI's tracking).</summary>
    public static ChatLink? SpeakerLink(string type, string plain, string html, IReadOnlyList<ChatSpan> spans, IReadOnlyList<ChatLink> links)
    {
        ChatHighlighter.LineRegions regions = ChatHighlighter.LineRegions.Of(plain, html);
        if (regions.SaidEnd <= regions.SaidStart)
            return null;
        int start = regions.NameStart, end = regions.NameEnd;
        if (type == ChatLog.TypeOoc) // "OOC: key: words"
            (start, end) = (plain.IndexOf(':') + 1, plain.LastIndexOf(':', Math.Max(0, regions.SaidStart - 1)));
        // pictures before the name: a language's icon, a commended player's heart
        foreach (ChatSpan span in spans)
        {
            if (span.Style.Image != null && span.Start >= start && span.Start + span.Length <= end)
                start = span.Start + span.Length;
        }
        while (start < end && char.IsWhiteSpace(plain[start]))
            start++;
        if (end <= start)
            return null;
        string name = NameTail.Replace(plain.Substring(start, end - start), "").Trim();
        if (name.Length == 0 || links.Any(l => l.Start < start + name.Length && l.Start + l.Length > start))
            return null;
        string radio = regions.LabelEnd > regions.LabelStart ? plain.Substring(regions.LabelStart, regions.LabelEnd - regions.LabelStart).Trim(' ', '[', ']') : "";
        return new ChatLink(start, name.Length, Scheme + type + "|" + radio + "|" + name);
    }

    /// <summary>Whether <paramref name="href"/> is a speaker's link (<see cref="SpeakerLink"/>), and whom it mentions.</summary>
    public static bool TryTarget(string href, out MentionTarget target)
    {
        target = default;
        if (href == null || !href.StartsWith(Scheme, StringComparison.Ordinal) || href.Substring(Scheme.Length).Split('|', 3) is not { Length: 3 } parts)
            return false;
        target = new MentionTarget(parts[0], parts[1].Length == 0 ? null : parts[1], parts[2]);
        return true;
    }

    /// <summary>Whether a line mentions the player, by one of their <paramref name="own"/> names or a word of it.</summary>
    public static bool Mentions(string html, IReadOnlyCollection<string> own)
    {
        foreach (Match m in Mentioned.Matches(html ?? ""))
        {
            string name = System.Net.WebUtility.HtmlDecode(m.Groups[1].Value);
            if (own.Any(o => o.Equals(name, StringComparison.OrdinalIgnoreCase) || o.Split(' ').Contains(name, StringComparer.OrdinalIgnoreCase)))
                return true;
        }
        return false;
    }
}
