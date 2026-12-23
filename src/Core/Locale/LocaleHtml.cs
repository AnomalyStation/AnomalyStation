using System.Text;

namespace Anomaly.Core.Locale;

/// <summary>
/// Translates the text inside a line of the game's HTML by whole-text lookup (docs/ai/specs/localization.md 4.4,
/// level 1): the line itself, else the inside of each element, else each run of text between tags, whichever is a
/// key of the language. Tags are never changed, and text that is no key stays English.
/// </summary>
public static class LocaleHtml
{
    /// <param name="html">The English line.</param>
    /// <param name="missed">Called with each run of text that has letters and no translation.</param>
    public static string Translate(string html, LocaleData lang, Action<string> missed = null) =>
        lang == null ? html : Translate(html, s => lang.Text(s), missed);

    /// <summary>
    /// The same walk with any lookup: <paramref name="lookup"/> is asked for each candidate text (trimmed, and with
    /// HTML character references resolved) and answers its replacement or null. A lookup that always answers null
    /// sees every candidate of the line, which is how a server finds the parts of a line it has records for.
    /// </summary>
    public static string Translate(string html, Func<string, string> lookup, Action<string> missed = null)
    {
        if (lookup == null || string.IsNullOrEmpty(html)) return html;
        if (html.IndexOf('<') < 0) return Text(html, lookup, missed);
        string whole = Lookup(html, lookup);
        if (whole != null) return whole;

        var sb = new StringBuilder(html.Length + 16);
        int i = 0;
        while (i < html.Length)
        {
            int open = html.IndexOf('<', i);
            if (open < 0) { sb.Append(Text(html.Substring(i), lookup, missed)); break; }
            if (open > i) sb.Append(Text(html.Substring(i, open - i), lookup, missed));
            int tagEnd = html.IndexOf('>', open);
            if (tagEnd < 0) { sb.Append(html, open, html.Length - open); break; }
            string name = TagName(html, open);
            int close = name == null || html[tagEnd - 1] == '/' ? -1 : MatchingClose(html, tagEnd + 1, name);
            if (close < 0)
            {
                // a closing tag, a tag that holds nothing (<br>), or one never closed: kept as it is
                sb.Append(html, open, tagEnd + 1 - open);
                i = tagEnd + 1;
                continue;
            }
            int closeEnd = html.IndexOf('>', close);
            sb.Append(html, open, tagEnd + 1 - open);
            sb.Append(Translate(html.Substring(tagEnd + 1, close - tagEnd - 1), lookup, missed));
            sb.Append(html, close, closeEnd + 1 - close);
            i = closeEnd + 1;
        }
        return sb.ToString();
    }

    /// <summary>A run of text: translated as a whole, keeping the white space around it.</summary>
    static string Text(string text, Func<string, string> lookup, Action<string> missed)
    {
        string found = Lookup(text, lookup);
        if (found != null) return found;
        if (missed != null && HasLetter(text)) missed(text.Trim());
        return text;
    }

    static string Lookup(string text, Func<string, string> lookup)
    {
        int start = 0, end = text.Length;
        while (start < end && char.IsWhiteSpace(text[start])) start++;
        while (end > start && char.IsWhiteSpace(text[end - 1])) end--;
        if (start == end) return null;
        string core = start == 0 && end == text.Length ? text : text.Substring(start, end - start);
        string found = lookup(core);
        if (found == null && core.IndexOf('&') >= 0)
        {
            // the line writes some characters as references (&#39;): the key has the characters themselves
            string decoded = System.Net.WebUtility.HtmlDecode(core);
            if (decoded != core && lookup(decoded) is { } plain) found = System.Net.WebUtility.HtmlEncode(plain);
        }
        return found == null ? null : text.Substring(0, start) + found + text.Substring(end);
    }

    static bool HasLetter(string text)
    {
        foreach (char c in text) if (char.IsLetter(c)) return true;
        return false;
    }

    /// <summary>The name of the opening tag at <paramref name="open"/>, lower case; null for a closing tag, a comment or anything else.</summary>
    static string TagName(string html, int open)
    {
        int i = open + 1, start = i;
        while (i < html.Length && char.IsAsciiLetterOrDigit(html[i])) i++;
        return i == start ? null : html.Substring(start, i - start).ToLowerInvariant();
    }

    /// <summary>Where the closing tag of an element named <paramref name="name"/> starts, counting nested elements of the same name; -1 when there is none.</summary>
    static int MatchingClose(string html, int from, string name)
    {
        int depth = 1;
        for (int i = html.IndexOf('<', from); i >= 0; i = html.IndexOf('<', i + 1))
        {
            bool closing = i + 1 < html.Length && html[i + 1] == '/';
            int at = closing ? i + 2 : i + 1;
            if (string.Compare(html, at, name, 0, name.Length, StringComparison.OrdinalIgnoreCase) != 0) continue;
            int after = at + name.Length;
            if (after < html.Length && char.IsAsciiLetterOrDigit(html[after])) continue;       // a longer name (<b> against <br>)
            if (!closing) { depth++; continue; }
            if (--depth == 0) return i;
        }
        return -1;
    }
}
