using System.Text;

namespace Anomaly.Core.Locale;

/// <summary>
/// Translates the text inside a line of the game's HTML by whole-text lookup (docs/ai/specs/localization.md 4.4,
/// level 1): the line itself, else each of the lines a <c>&lt;br&gt;</c>, a line feed or a box's title parts it into, else the inside of
/// each element, else each run of text between tags, whichever is a key of the language. Tags are never changed but for the text of a tooltip (<c>data-content</c>), and text that is no key stays English.
/// </summary>
public static class LocaleHtml
{
    /// <summary>
    /// The line with its texts replaced: <paramref name="lookup"/> is asked for each candidate text (trimmed, and with
    /// HTML character references resolved) and answers its replacement or null. A lookup that always answers null
    /// sees every candidate of the line, which is how a server finds the parts of a line it has records for.
    /// </summary>
    /// <param name="html">The English line.</param>
    /// <param name="lookup">Answers a text's replacement, or null.</param>
    /// <param name="missed">Called with each run of text that has letters and no translation.</param>
    public static string Translate(string html, Func<string, string> lookup, Action<string> missed = null)
    {
        if (lookup == null || string.IsNullOrEmpty(html)) return html;
        if (html.IndexOf('<') < 0) return Text(html, lookup, missed);
        string whole = Lookup(html, lookup);
        if (whole != null) return whole;
        int marks = NeverClosed(html);
        if (marks > 0) return html.Substring(0, marks) + Translate(html.Substring(marks), lookup, missed);
        return LineEnd(html, 0) < html.Length ? Lines(html, lookup, missed) : Elements(html, lookup, missed);
    }

    // How long the opening tags are that the line begins with and that nothing closes. An examine box has one round all its lines when a line in it
    // forgot to close its own: what follows such a tag is read as it would be without it.
    static int NeverClosed(string html)
    {
        int at = 0;
        while (at < html.Length && html[at] == '<' && TagName(html, at) is { } name && name is not ("img" or "br" or "hr" or "input"))
        {
            int end = html.IndexOf('>', at);
            if (end < 0 || end + 1 == html.Length || html[end - 1] == '/' || MatchingClose(html, end + 1, name) >= 0) break;
            at = end + 1;
        }
        return at;
    }

    // A block of several lines (an examine box: a title and sentences joined by <br>; a job's greeting: a list joined by line feeds): each line is a text of its own.
    static string Lines(string html, Func<string, string> lookup, Action<string> missed)
    {
        var sb = new StringBuilder(html.Length + 16);
        for (int i = 0; i < html.Length;)
        {
            int end = LineEnd(html, i);
            if (end == i) // the break itself
            {
                end = BreakEnd(html, i);
                sb.Append(html, i, end - i);
                i = end;
                continue;
            }
            if (end < html.Length && (html[end] == '\n' || TagName(html, end) == "br"))
            {
                // one text may hold a <br> itself ("It contains:<br>Nothing."): two lines are asked for together first
                int both = LineEnd(html, BreakEnd(html, end));
                if (Lookup(html.Substring(i, both - i), lookup) is { } pair)
                {
                    sb.Append(pair);
                    i = both;
                    continue;
                }
            }
            string line = html.Substring(i, end - i);
            // what is one element is asked for by its inside only: "<i>description</i>" as a text would hide the description's own
            sb.Append(IsOneElement(line) ? Elements(line, lookup, missed) : Translate(line, lookup, missed));
            i = end;
        }
        return sb.ToString();
    }

    // Where the line that starts at <from> ends: at the next <br> or line feed outside any element, or after a box's title (<legend>).
    static int LineEnd(string html, int from)
    {
        int i = NextMark(html, from);
        while (i >= 0)
        {
            if (html[i] == '\n') return i;
            int tagEnd = html.IndexOf('>', i);
            if (tagEnd < 0) break;
            string name = TagName(html, i);
            if (name == "br") return i;
            int close = name == null || html[tagEnd - 1] == '/' ? -1 : MatchingClose(html, tagEnd + 1, name);
            int next = close < 0 ? tagEnd + 1 : html.IndexOf('>', close) + 1;
            if (next == 0) break; // the closing tag is cut off
            if (name == "legend" && close >= 0) return next;
            i = NextMark(html, next);
        }
        return html.Length;
    }

    static int NextMark(string html, int from) => from < html.Length ? html.AsSpan(from).IndexOfAny('<', '\n') is var at and >= 0 ? from + at : -1 : -1;

    static int BreakEnd(string html, int at) => html[at] == '\n' ? at + 1 : html.IndexOf('>', at) + 1;

    static bool IsOneElement(string html)
    {
        if (html[0] != '<' || TagName(html, 0) is not { } name) return false;
        int tagEnd = html.IndexOf('>');
        int close = tagEnd < 0 || html[tagEnd - 1] == '/' ? -1 : MatchingClose(html, tagEnd + 1, name);
        return close >= 0 && html.IndexOf('>', close) == html.Length - 1;
    }

    // The inside of each element and each run of text between them.
    static string Elements(string html, Func<string, string> lookup, Action<string> missed)
    {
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
            AppendTag(sb, html, open, tagEnd + 1, lookup);
            sb.Append(Translate(html.Substring(tagEnd + 1, close - tagEnd - 1), lookup, missed));
            sb.Append(html, close, closeEnd + 1 - close);
            i = closeEnd + 1;
        }
        return sb.ToString();
    }

    const string Tip = " data-content=\"";

    // An opening tag. It is kept as it is, but for the text that hovering over the element shows.
    static void AppendTag(StringBuilder sb, string html, int open, int end, Func<string, string> lookup)
    {
        int tip = html.IndexOf(Tip, open, end - open, StringComparison.Ordinal);
        int from = tip + Tip.Length, to = tip < 0 ? -1 : html.IndexOf('"', from, end - from);
        if (to < 0 || Lookup(html.Substring(from, to - from), lookup) is not { } found)
        {
            sb.Append(html, open, end - open);
            return;
        }
        sb.Append(html, open, from - open).Append(found.Replace("\"", "&quot;")).Append(html, to, end - to);
    }

    /// <summary>A run of text: translated as a whole, keeping the white space around it.</summary>
    static string Text(string text, Func<string, string> lookup, Action<string> missed)
    {
        string found = Lookup(text, lookup);
        if (found != null) return found;
        if (missed != null && HasLetter(text)) missed(text.Trim());
        return text;
    }

    // what the game puts before each item of a list
    const string Bullet = "&bull; ";

    static string Lookup(string text, Func<string, string> lookup)
    {
        int start = 0, end = text.Length;
        while (start < end && char.IsWhiteSpace(text[start])) start++;
        while (end > start && char.IsWhiteSpace(text[end - 1])) end--;
        if (start == end) return null;
        string core = start == 0 && end == text.Length ? text : text.Substring(start, end - start);
        string found = lookup(core);
        if (found == null && core.StartsWith(Bullet, StringComparison.Ordinal) && lookup(core.Substring(Bullet.Length)) is { } item) found = Bullet + item;
        if (found == null && core.IndexOf('&') >= 0)
        {
            // the line writes some characters as references (&#39;): the key has the characters themselves
            string decoded = System.Net.WebUtility.HtmlDecode(core);
            if (decoded != core && lookup(decoded) is { } plain) found = System.Net.WebUtility.HtmlEncode(plain);
        }
        // the line keeps its own white space, so the one a message begins or ends with is not added to it
        return found == null ? null : text.Substring(0, start) + found.Trim() + text.Substring(end);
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
