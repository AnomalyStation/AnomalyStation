using System.Text;

namespace Anomaly.Core.Locale;

/// <summary>One argument of a translated template.</summary>
public struct LocaleArg
{
    /// <summary>The argument's text: an English name, a number as English shows it, or any text (already translated or not).</summary>
    public string Text;
    /// <summary>The number behind <see cref="Text"/>, when it is one; a number form is chosen by it.</summary>
    public double? Number;
    /// <summary>The gender the game gives the thing named (a mob's own gender), used when the language has no forms for the name.</summary>
    public string Gender;
    /// <summary>True for text that is shown as it is and never looked up: what a player wrote, or text already translated.</summary>
    public bool Raw;

    public LocaleArg(string text, double? number = null, string gender = null) { Text = text; Number = number; Gender = gender; }
}

/// <summary>
/// Renders a translated message template (docs/ai/specs/localization.md 4.3). A translation names its arguments by
/// position, because word order differs between languages, and may ask for a grammatical form:
/// <list type="bullet">
/// <item><c>[]</c>: the next argument in order, as English does.</item>
/// <item><c>[1]</c>: argument 1 in its plain form.</item>
/// <item><c>[1:acc]</c>: the name in the form <c>acc</c> (any form the language's names file has; a prefix is enough).
/// A capital first letter (<c>[1:Acc]</c>) capitalizes the result.</item>
/// <item><c>[1?он|она|оно|они]</c>: a word chosen by the gender of argument 1, in the order of the language's genders.</item>
/// <item><c>[1#лист|листа|листов]</c>: a word chosen by the number in argument 1, by the language's plural rule.</item>
/// <item><c>\[</c>: a literal bracket.</item>
/// </list>
/// Nothing here is specific to one language: the forms, genders and plural rule all come from <see cref="LocaleData"/>.
/// Anything in brackets that is not one of the forms above is left as written.
/// </summary>
public static class LocaleTemplate
{
    public static string Render(string template, IReadOnlyList<LocaleArg> args, LocaleData lang)
    {
        if (template.IndexOf('[') < 0) return template;
        var sb = new StringBuilder(template.Length + 32);
        int next = 0;
        for (int i = 0; i < template.Length; i++)
        {
            char c = template[i];
            if (c == '\\' && i + 1 < template.Length && template[i + 1] == '[') { sb.Append('['); i++; continue; }
            if (c != '[') { sb.Append(c); continue; }
            int close = template.IndexOf(']', i + 1);
            if (close < 0 || !Slot(template.AsSpan(i + 1, close - i - 1), args, lang, ref next, sb)) { sb.Append(c); continue; }
            i = close;
        }
        return sb.ToString();
    }

    /// <summary>The 1-based argument numbers a template uses (<c>[]</c> counts in order), for the checks of translations.</summary>
    public static List<int> Positions(string template)
    {
        var used = new List<int>();
        int next = 0;
        for (int i = 0; i < template.Length; i++)
        {
            if (template[i] == '\\') { i++; continue; }
            if (template[i] != '[') continue;
            int close = template.IndexOf(']', i + 1);
            if (close < 0) break;
            if (Parse(template.AsSpan(i + 1, close - i - 1), out int position, out _, out _, out _))
            {
                used.Add(position == 0 ? ++next : position);
                i = close;
            }
        }
        return used;
    }

    static bool Parse(ReadOnlySpan<char> slot, out int position, out char kind, out ReadOnlySpan<char> rest, out bool valid)
    {
        position = 0; kind = '\0'; rest = default; valid = false;
        int digits = 0;
        while (digits < slot.Length && char.IsAsciiDigit(slot[digits])) digits++;
        if (digits > 3) return false;
        if (digits > 0) position = int.Parse(slot.Slice(0, digits));
        if (digits == slot.Length) return valid = true;
        kind = slot[digits];
        if (digits == 0 || (kind != ':' && kind != '?' && kind != '#')) return false;
        rest = slot.Slice(digits + 1);
        return valid = true;
    }

    static bool Slot(ReadOnlySpan<char> slot, IReadOnlyList<LocaleArg> args, LocaleData lang, ref int next, StringBuilder sb)
    {
        if (!Parse(slot, out int position, out char kind, out ReadOnlySpan<char> rest, out _)) return false;
        if (position == 0) position = ++next;
        if (args == null || position > args.Count) return false;
        LocaleArg arg = args[position - 1];
        string text = arg.Text ?? "";
        NameForms name = arg.Raw ? null : lang.NameOf(text);
        switch (kind)
        {
            case '\0':
                sb.Append(name?.Plain ?? (arg.Raw ? null : lang.Text(text)) ?? text);
                return true;
            case ':':
            {
                string form = rest.ToString();
                string value = name?.Form(form) ?? (arg.Raw ? null : lang.Text(text)) ?? text;
                sb.Append(form.Length > 0 && char.IsUpper(form[0]) ? LocaleData.Capitalize(value) : value);
                return true;
            }
            case '?':
            {
                string gender = name?.Gender ?? arg.Gender;
                int index = gender == null ? 0 : Array.IndexOf(lang.Genders, gender);
                sb.Append(Choice(rest, index));
                return true;
            }
            default:
            {
                double n = arg.Number ?? (double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double parsed) ? parsed : 0);
                sb.Append(Choice(rest, lang.Plural.Index(n)));
                return true;
            }
        }
    }

    /// <summary>The <paramref name="index"/>-th of the words separated by <c>|</c>; the first for an index out of range.</summary>
    static ReadOnlySpan<char> Choice(ReadOnlySpan<char> options, int index)
    {
        ReadOnlySpan<char> first = default;
        for (int i = 0; ; i++)
        {
            int bar = options.IndexOf('|');
            ReadOnlySpan<char> word = bar < 0 ? options : options.Slice(0, bar);
            if (i == 0) first = word;
            if (i == index) return word;
            if (bar < 0) return first;
            options = options.Slice(bar + 1);
        }
    }
}
