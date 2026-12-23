using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Anomaly.Tools.Locale;

/// <summary>A pair that cannot be converted; the message is the reason the import counts it under.</summary>
public sealed class Reject : Exception
{
    public Reject(string reason) : base(reason) { }
}

/// <summary>A DM string literal split into its text pieces and its embedded <c>[expressions]</c>, with the text as written.</summary>
public sealed class DmLiteral
{
    public readonly List<(bool Expr, string Text)> Parts = new();
    /// <summary>"name" or "desc" when this is the value of a <c>name = "..."</c> / <c>desc = "..."</c> line.</summary>
    public string Assign;

    public IEnumerable<string> Exprs => Parts.Where(p => p.Expr).Select(p => p.Text);
    public string Raw => string.Concat(Parts.Select(p => p.Expr ? "[" + p.Text + "]" : p.Text));

    /// <summary>The key a game message with this text has: expressions as <c>[]</c>, <c>\"</c> and <c>\n</c> resolved, text macros kept.</summary>
    public string Key() => string.Concat(Parts.Select(p => p.Expr ? "[]" : DmLiterals.Unescape(p.Text, false)));
}

/// <summary>Reads the string literals of a line of DM code, and converts a BandaStation Russian literal into a translated template.</summary>
public static class DmLiterals
{
    static readonly Regex Assignment = new(@"^\s*(name|desc)\s*=\s*""", RegexOptions.Compiled);

    /// <summary>
    /// Every string literal of <paramref name="line"/>, in order of the opening quote. A literal nested in an embedded
    /// expression follows the literal that holds it. A literal that does not end on the line is dropped.
    /// </summary>
    public static List<DmLiteral> Scan(string line)
    {
        var list = new List<DmLiteral>();
        for (int i = 0; i < line.Length;)
        {
            char c = line[i];
            if (c == '/' && i + 1 < line.Length && line[i + 1] == '/') break;
            if (c == '"') { i = Read(line, i, list); if (i < 0) break; continue; }
            if (c == '\'') { int end = line.IndexOf('\'', i + 1); if (end < 0) break; i = end + 1; continue; }   // a resource path
            i++;
        }
        Match m = Assignment.Match(line);
        if (m.Success && list.Count > 0) list[0].Assign = m.Groups[1].Value;
        return list;
    }

    /// <summary>Reads the literal that opens at <paramref name="at"/>; the index after it, or -1 (the list is then left as it was).</summary>
    static int Read(string s, int at, List<DmLiteral> list)
    {
        var lit = new DmLiteral();
        int slot = list.Count;
        list.Add(lit);
        var text = new StringBuilder();
        for (int i = at + 1; i < s.Length;)
        {
            char c = s[i];
            if (c == '\\' && i + 1 < s.Length) { text.Append(c).Append(s[i + 1]); i += 2; continue; }
            if (c == '"')
            {
                if (text.Length > 0) lit.Parts.Add((false, text.ToString()));
                return i + 1;
            }
            if (c == '[')
            {
                if (text.Length > 0) { lit.Parts.Add((false, text.ToString())); text.Clear(); }
                int end = Expression(s, i + 1, list);
                if (end < 0) break;
                lit.Parts.Add((true, s.Substring(i + 1, end - i - 1)));
                i = end + 1;
                continue;
            }
            text.Append(c);
            i++;
        }
        list.RemoveRange(slot, list.Count - slot);
        return -1;
    }

    /// <summary>The index of the <c>]</c> that closes the expression starting at <paramref name="i"/>, or -1; nested literals go to <paramref name="list"/>.</summary>
    static int Expression(string s, int i, List<DmLiteral> list)
    {
        int depth = 0;
        for (; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '"') { i = Read(s, i, list); if (i < 0) return -1; i--; }
            else if (c == '[') depth++;
            else if (c == ']') { if (depth == 0) return i; depth--; }
        }
        return -1;
    }

    static readonly string[] Macros = { "improper", "proper", "The", "the", "An", "an", "A", "a" };

    /// <summary>
    /// Resolves the escapes of a literal's text. For a key only <c>\"</c> and <c>\n</c> are resolved, as the code's own
    /// strings have them. For a translation the text macros are dropped with the space after them and <c>\\</c> is one
    /// backslash; <c>\[</c> stays, since the template syntax knows it. Any other macro rejects the pair.
    /// </summary>
    public static string Unescape(string raw, bool translation)
    {
        var sb = new StringBuilder(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (c != '\\' || i + 1 >= raw.Length) { sb.Append(c); continue; }
            char n = raw[++i];
            if (n == '"') sb.Append('"');
            else if (n == 'n') sb.Append('\n');
            else if (!translation) sb.Append('\\').Append(n);
            else if (n == '\\') sb.Append('\\');
            else if (n == '[') sb.Append("\\[");
            else if (!char.IsLetter(n)) sb.Append(n);
            else
            {
                string macro = Macros.FirstOrDefault(m => string.CompareOrdinal(raw, i, m, 0, m.Length) == 0 && (i + m.Length >= raw.Length || !char.IsLetter(raw[i + m.Length])));
                if (macro == null && n == 't' && (i + 1 >= raw.Length || !char.IsLetter(raw[i + 1]))) { sb.Append('\t'); continue; }
                if (macro == null) throw new Reject("unsupported text macro");
                i += macro.Length - 1;
                if (i + 1 < raw.Length && raw[i + 1] == ' ') i++;
            }
        }
        return sb.ToString();
    }

    static string Norm(string s) => Regex.Replace(s, @"\s+", "");

    /// <summary>The 1-based number of the English expression equal to <paramref name="norm"/>: the first one not used yet, else the first; 0 for none.</summary>
    static int Find(Func<string, bool> same, string[] en, bool[] used)
    {
        int first = -1;
        for (int i = 0; i < en.Length; i++)
        {
            if (!same(en[i])) continue;
            if (!used[i]) { used[i] = true; return i + 1; }
            if (first < 0) first = i;
        }
        return first + 1;
    }

    static int FindExpr(string expr, string[] en, bool[] used)
    {
        string norm = Norm(expr);
        return Find(e => e == norm, en, used);
    }

    /// <summary>The argument that stands for an object: the expression itself, else any English expression that starts with <c>obj.</c>.</summary>
    static int FindObject(string obj, string[] en, bool[] used)
    {
        string norm = Norm(obj);
        int n = Find(e => e == norm, en, used);
        return n > 0 ? n : Find(e => e.StartsWith(norm + ".", StringComparison.Ordinal), en, used);
    }

    static readonly Regex Capitalize = new(@"^capitalize\((.*)\)$", RegexOptions.Compiled | RegexOptions.Singleline);
    static readonly Regex Declent = new(@"^(?:(.*)\.)?declent_ru\(\s*(\w*)\s*\)$", RegexOptions.Compiled | RegexOptions.Singleline);
    static readonly Regex Pronoun = new(@"^(?:(.*)\.)?(ru_p_\w+)\((.*)\)$", RegexOptions.Compiled | RegexOptions.Singleline);
    static readonly Regex Helper = new(@"^(genderize_ru|genderize_decode|declension_ru)\((.*)\)$", RegexOptions.Compiled | RegexOptions.Singleline);

    static readonly Dictionary<string, string> Cases = new()
    {
        ["NOMINATIVE"] = "nom", ["GENITIVE"] = "gen", ["DATIVE"] = "dat", ["ACCUSATIVE"] = "acc", ["INSTRUMENTAL"] = "ins", ["PREPOSITIONAL"] = "pre",
    };

    /// <summary>Pronoun helpers of pronouns.dm as the words of male, female, neuter and plural.</summary>
    static readonly Dictionary<string, string[]> Pronouns = new()
    {
        ["ru_p_they"] = new[] { "он", "она", "оно", "они" },
        ["ru_p_them"] = new[] { "его", "её", "их", "их" },
        ["ru_p_themselves"] = new[] { "сам", "сама", "само", "сами" },
        ["ru_p_theirs"] = new[] { "него", "нее", "него", "них" },
        ["ru_p_have"] = new[] { "имеет", "имеет", "имеет", "имеют" },
        ["ru_p_were"] = new[] { "был", "была", "было", "были" },
        ["ru_p_do"] = new[] { "делает", "делает", "делает", "делают" },
    };

    /// <summary>The template of Russian literal <paramref name="ru"/>, its expressions renumbered to those of English literal <paramref name="en"/>.</summary>
    public static string Convert(DmLiteral en, DmLiteral ru)
    {
        string[] enExprs = en.Exprs.Select(Norm).ToArray();
        var used = new bool[enExprs.Length];
        if (enExprs.Length == 0 && ru.Exprs.Any()) throw new Reject("expression count");
        var sb = new StringBuilder();
        foreach (var (isExpr, text) in ru.Parts)
            sb.Append(isExpr ? Slot(text.Trim(), enExprs, used) : Unescape(text, true));
        return sb.ToString();
    }

    static string Slot(string expr, string[] en, bool[] used)
    {
        int n = FindExpr(expr, en, used);
        if (n > 0) return $"[{n}]";
        bool capital = false;
        Match m = Capitalize.Match(expr);
        if (m.Success) { capital = true; expr = m.Groups[1].Value.Trim(); }
        if ((m = Declent.Match(expr)).Success)
        {
            string theCase = m.Groups[2].Value.Length == 0 ? "NOMINATIVE" : m.Groups[2].Value;
            if (!Cases.TryGetValue(theCase, out string form)) throw new Reject("unsupported declension " + theCase);
            string obj = m.Groups[1].Success ? m.Groups[1].Value : "src";
            n = FindExpr(obj, en, used);
            if (n == 0) n = FindExpr(obj + ".name", en, used);
            if (n == 0) throw new Reject("unmatched expression");
            if (form == "nom" && !capital) return $"[{n}]";
            return $"[{n}:{(capital ? char.ToUpperInvariant(form[0]) + form.Substring(1) : form)}]";
        }
        if (capital) throw new Reject("unmatched expression");
        if ((m = Pronoun.Match(expr)).Success)
        {
            if (!Pronouns.TryGetValue(m.Groups[2].Value, out string[] words)) throw new Reject("unsupported helper " + m.Groups[2].Value);
            n = FindObject(m.Groups[1].Success ? m.Groups[1].Value : "src", en, used);
            if (n == 0) throw new Reject("unmatched expression");
            bool upper = m.Groups[3].Value.Contains("TRUE") || m.Groups[3].Value.Trim() == "1";
            return $"[{n}?{string.Join("|", words.Select(w => upper ? char.ToUpperInvariant(w[0]) + w.Substring(1) : w))}]";
        }
        if ((m = Helper.Match(expr)).Success)
        {
            string name = m.Groups[1].Value;
            List<string> args = Split(m.Groups[2].Value);
            bool number = name == "declension_ru";
            if (args.Count != (number ? 4 : 5)) throw new Reject("unsupported helper arguments");
            string[] words = args.Skip(1).Select(Word).ToArray();
            string subject = args[0].Trim();
            if (name == "genderize_ru") subject = Regex.Replace(subject, @"\.gender$", "");
            n = number ? FindExpr(subject, en, used) : FindObject(subject, en, used);
            if (n == 0) throw new Reject("unmatched expression");
            return $"[{n}{(number ? '#' : '?')}{string.Join("|", words)}]";
        }
        throw new Reject("unmatched expression");
    }

    /// <summary>A helper argument that must be a string literal without a template's separators.</summary>
    static string Word(string arg)
    {
        arg = arg.Trim();
        if (arg.Length < 2 || arg[0] != '"' || arg[^1] != '"' || arg.Substring(1, arg.Length - 2).Contains('[')) throw new Reject("unsupported helper arguments");
        string word = Unescape(arg.Substring(1, arg.Length - 2), true);
        if (word.Contains('|') || word.Contains(']')) throw new Reject("unsupported helper arguments");
        return word;
    }

    /// <summary>Splits arguments at the commas outside quotes and brackets.</summary>
    static List<string> Split(string args)
    {
        var parts = new List<string>();
        int depth = 0, start = 0;
        bool quoted = false;
        for (int i = 0; i < args.Length; i++)
        {
            char c = args[i];
            if (c == '\\' && quoted) i++;
            else if (c == '"') quoted = !quoted;
            else if (quoted) continue;
            else if (c == '(' || c == '[') depth++;
            else if (c == ')' || c == ']') depth--;
            else if (c == ',' && depth == 0) { parts.Add(args.Substring(start, i - start)); start = i + 1; }
        }
        parts.Add(args.Substring(start));
        return parts;
    }

    /// <summary>Checks the scanner and the converter on a few cases.</summary>
    public static void SelfTest()
    {
        void Is(object got, object want) { if (!Equals(got, want)) throw new Exception($"selftest: got [{got}] want [{want}]"); }
        string Conv(string en, string ru) => Convert(Scan(en)[0], Scan(ru)[0]);
        string Fails(string en, string ru) { try { Conv(en, ru); return "no"; } catch (Reject r) { return r.Message; } }

        List<DmLiteral> nested = Scan("x(\"a [c ? \"b\" : \"d\"] e\", \"f\") // \"no\"");
        Is(nested.Count, 4);
        Is(nested[0].Key(), "a [] e");
        Is(nested[1].Key() + nested[2].Key() + nested[3].Key(), "bdf");
        Is(Scan("\"say \\\"hi\\\"\\n\"")[0].Key(), "say \"hi\"\n");
        Is(Scan("\"\\The [src] is [a[1]] [b(\"]\")]\"")[0].Key(), "\\The [] is [] []");
        Is(Scan("\"open")  .Count, 0);
        Is(Scan("\tname = \"box\"")[0].Assign, "name");
        Is(Scan("x = \"box\"")[0].Assign, null);

        Is(Conv("\"\\The [src] hits [user]!\"", "\"\\The [capitalize(src.declent_ru(NOMINATIVE))] бьёт [user.declent_ru(ACCUSATIVE)]!\""), "[1:Nom] бьёт [2:acc]!");
        Is(Conv("\"[user] falls\"", "\"[user.declent_ru(GENITIVE)] [genderize_ru(user.gender, \"упал\", \"упала\", \"упало\", \"упали\")]\""), "[1:gen] [1?упал|упала|упало|упали]");
        Is(Conv("\"[n] sheet[n == 1 ? \"\" : \"s\"]\"", "\"[n] лист[declension_ru(n, \"\", \"а\", \"ов\")]\""), "[1] лист[1#|а|ов]");
        Is(Conv("\"[user] hurts [user.p_them()]\"", "\"[user] бьёт [user.ru_p_them()]\""), "[1] бьёт [1?его|её|их|их]");
        Is(Conv("\"[a ? \"x\" : \"y\"] \\[ok]\"", "\"[a ? \"x\" : \"y\"] \\the \\[готово\\]\""), "[1] \\[готово]");
        Is(Fails("\"[a] x\"", "\"[b.declent_ru(GENITIVE)] икс\""), "unmatched expression");
        Is(Fails("\"x\"", "\"[a] икс\""), "expression count");
        Is(Fails("\"[a] x\"", "\"[a.ru_p_yours(ACCUSATIVE)] икс\""), "unsupported helper ru_p_yours");
        Console.WriteLine("selftest ok");
    }
}
