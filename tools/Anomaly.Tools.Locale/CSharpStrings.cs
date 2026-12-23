using System.Text;

namespace Anomaly.Tools.Locale;

/// <summary>Reads C# string literals out of source text, without a compiler: enough for the literals the game's code uses.</summary>
public static class CSharpStrings
{
    /// <summary>
    /// Reads the string literal that starts at <paramref name="i"/> (after any white space), with any literals joined
    /// to it by <c>+</c>. On success <paramref name="i"/> is just past it. False when no literal starts there.
    /// </summary>
    public static bool TryRead(string s, ref int i, out string value)
    {
        value = null;
        int at = i;
        var sb = new StringBuilder();
        while (true)
        {
            SkipSpace(s, ref at);
            if (!One(s, ref at, sb)) return false;
            int after = at;
            SkipSpace(s, ref after);
            if (after >= s.Length || s[after] != '+') break;
            after++;
            SkipSpace(s, ref after);
            if (after >= s.Length || (s[after] != '"' && s[after] != '@')) break;
            at = after;
        }
        i = at;
        value = sb.ToString();
        return true;
    }

    /// <summary>The next character that is not white space, at or after <paramref name="i"/>; 0 at the end.</summary>
    public static char Peek(string s, int i)
    {
        SkipSpace(s, ref i);
        return i < s.Length ? s[i] : '\0';
    }

    static void SkipSpace(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

    static bool One(string s, ref int i, StringBuilder sb)
    {
        if (i >= s.Length) return false;
        if (s[i] == '@' && i + 1 < s.Length && s[i + 1] == '"')
        {
            for (i += 2; i < s.Length; i++)
            {
                if (s[i] != '"') { sb.Append(s[i]); continue; }
                if (i + 1 < s.Length && s[i + 1] == '"') { sb.Append('"'); i++; continue; }
                i++;
                return true;
            }
            return false;
        }
        if (s[i] != '"' || (i + 2 < s.Length && s[i + 1] == '"' && s[i + 2] == '"')) return false;      // raw literals are not read
        for (i++; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '"') { i++; return true; }
            if (c == '\n') return false;
            if (c != '\\' || i + 1 >= s.Length) { sb.Append(c); continue; }
            c = s[++i];
            switch (c)
            {
                case 'n': sb.Append('\n'); break;
                case 't': sb.Append('\t'); break;
                case 'r': sb.Append('\r'); break;
                case '0': sb.Append('\0'); break;
                case 'a': sb.Append('\a'); break;
                case 'u':
                    if (i + 4 < s.Length && int.TryParse(s.AsSpan(i + 1, 4), System.Globalization.NumberStyles.HexNumber, null, out int code)) { sb.Append((char)code); i += 4; }
                    break;
                case 'x':
                {
                    int n = 0, value = 0;
                    while (n < 4 && i + 1 < s.Length && Uri.IsHexDigit(s[i + 1])) { value = value * 16 + Convert.ToInt32(s[i + 1].ToString(), 16); i++; n++; }
                    sb.Append((char)value);
                    break;
                }
                default: sb.Append(c); break;
            }
        }
        return false;
    }
}
