using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Anomaly.Core.DmShim;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Anomaly.Tools.Locale;

/// <summary>
/// The small English words the game's code puts into its sentences (docs/ai/specs/localization.md 4.5): the word files
/// kept up to the types' data (<c>words</c>), and the list of the messages that take such words (<c>pieces</c>).
/// </summary>
public static class Words
{
    // The variables and parameters that hold attack verbs, by the code's names for them.
    const string Verbs = @"\w*attack_verbs?(?:_\w+)?|(?:current_)?atk_verb|hitverb|blobbernaut_message|alt_continuous|alt_simple";
    // A value of theirs: a list of literals or one literal, set directly or given to Dm.named("attack_verb_simple_on", ...).
    static Regex Values(string names) => new($@"\b(?:{names})""?\s*(?:=|,)\s*(?:string_list\(\s*)?(?:Dm\.list\((?<list>[^)]*)\)|(?<list>""(?:[^""\\]|\\.)*""))", RegexOptions.Compiled);
    // A job's title, its superiors, the job on an ID card: these names mean other things in other types.
    static readonly Regex JobFiles = new(@"[\\/](datum\.(job|id_trim)\.g\.cs|modules[\\/]jobs[\\/].*|id_trim[\\/].*)$", RegexOptions.Compiled);
    // The verbs of a say line, on a thing, its tongue or a mob's own; a radio channel's name is a constant.
    const string Says = @"verb_(?:say|ask|exclaim|whisper|sing|yell)|(?:temp_)?say_mod";
    static readonly Regex Channels = new(@"\bRADIO_CHANNEL_\w+ = (?<list>""[^""]*"")", RegexOptions.Compiled);
    // An emote's texts: "message" means other things in other files. %t is what the emote is aimed at.
    const string EmoteTexts = @"message(?:_mime|_alien|_larva|_robot|_AI|_monkey|_animal_or_basic|_param)?";
    static readonly Regex EmoteFiles = new(@"[\\/](datum\.emote[^\\/]*\.g|emotes?|imaginary_friend)\.cs$", RegexOptions.Compiled);
    static readonly Regex Literal = new(@"""((?:[^""\\]|\\.)*)""", RegexOptions.Compiled);

    static IEnumerable<string> Code(string repo) =>
        Directory.EnumerateFiles(Path.Combine(repo, "src", "Core", "Tg"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f, @"[\\/](obj|bin)[\\/]")).OrderBy(f => f, StringComparer.Ordinal);

    /// <summary>Adds to the word files (<c>misc/verbs</c>, <c>misc/zones</c>, <c>misc/jobs</c>, <c>misc/says</c>, <c>misc/channels</c>) and to <c>misc/emote_messages</c> of <c>locale/en</c> the values the code has and they lack; an entry that is there stays.</summary>
    public static int Collect(string repo)
    {
        var groups = new (string Name, Regex Values, Regex Files, SortedSet<string> Found)[]
        {
            ("misc/verbs", Values(Verbs), null, new(StringComparer.Ordinal)),
            ("misc/zones", Values("plaintext_zone"), null, new(StringComparer.Ordinal)),
            ("misc/jobs", Values("title|supervisors|assignment|intern_alt_name"), JobFiles, new(StringComparer.Ordinal)),
            ("misc/says", Values(Says), null, new(StringComparer.Ordinal)),
            ("misc/channels", Channels, null, new(StringComparer.Ordinal)),
            ("misc/emote_messages", Values(EmoteTexts), EmoteFiles, new(StringComparer.Ordinal)),
        };
        foreach (string file in Code(repo))
        {
            string text = Regex.Replace(File.ReadAllText(file), @"//[^\n]*", "");
            foreach (var (_, values, files, found) in groups)
                foreach (Match value in files?.IsMatch(file) == false ? [] : values.Matches(text).AsEnumerable())
                    foreach (Match m in Literal.Matches(value.Groups["list"].Value))
                        // a word with "_" is the name of a parameter in a list of names, not a value
                        if (m.Groups[1].Value is { Length: > 0 } word && !word.Contains('[') && !word.Contains('\\') && !word.Contains('_') && word.Replace("%t", "").Any(char.IsLetter)) found.Add(word.Replace("%t", "[]"));
        }
        foreach (var (name, _, _, found) in groups) Add(repo, name, found);
        return 0;
    }

    static void Add(string repo, string group, SortedSet<string> words)
    {
        string path = Messages.FileOf(repo, "en", group);
        var have = File.Exists(path) ? TextGroup.Parse(FtlFile.ReadText(path), null) : new();
        var texts = have.Values.Select(v => v.Template).ToHashSet(StringComparer.Ordinal);
        var names = have.Keys.ToHashSet(StringComparer.Ordinal);
        var added = words.Where(w => !texts.Contains(w))
            .Select(w => AssignKeys.Unique(AssignKeys.Slug(w), names, AssignKeys.ClassName(group)) + " = " + Ftl.Pattern(w, out _) + "\n").ToList();
        if (added.Count > 0) FtlFile.Append(path, string.Concat(added));
        Console.WriteLine($"en/{group}: {added.Count} words added to {have.Count}");
    }

    // The code's names for values that are such a word.
    static readonly Regex WordNames = new($@"^(?:{Verbs}|{Says}|plaintext_zone|body_zone|\w*preposition|prep|message_verb_\w+)$", RegexOptions.Compiled);
    static readonly Regex WordCalls = new(@"^(?:p_[A-Za-z]+|plural_s|parse_zone\w*)$", RegexOptions.Compiled);
    // Calls whose answer is their argument, or one of what it holds.
    static readonly HashSet<string> Through = new(StringComparer.Ordinal) { "str", "capitalize", "LOWER_TEXT", "lowertext", "uppertext", "pick", "list", "ToString" };

    static string NameOf(ExpressionSyntax e) => e switch
    {
        IdentifierNameSyntax id => id.Identifier.ValueText,
        MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax bound => bound.Name.Identifier.ValueText,
        _ => "",
    };

    // set for a listing that also takes a text with a key of its own and no values as such a piece (pieces --keyed)
    static bool _keyed;

    // true when the value is a bare piece of English: no key names it, so a client shows it as it is
    static bool IsWord(ExpressionSyntax e, HashSet<string> locals) => e switch
    {
        LiteralExpressionSyntax literal => literal.IsKind(SyntaxKind.StringLiteralExpression) && literal.Token.ValueText.Any(char.IsLetter),
        ParenthesizedExpressionSyntax inner => IsWord(inner.Expression, locals),
        CastExpressionSyntax cast => IsWord(cast.Expression, locals),
        BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AsExpression) => IsWord(binary.Left, locals),
        BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.CoalesceExpression) || binary.IsKind(SyntaxKind.AddExpression)
            => IsWord(binary.Left, locals) || IsWord(binary.Right, locals),
        ConditionalExpressionSyntax choice => IsWord(choice.WhenTrue, locals) || IsWord(choice.WhenFalse, locals),
        SwitchExpressionSyntax choice => choice.Arms.Any(arm => IsWord(arm.Expression, locals)),
        ConditionalAccessExpressionSyntax access => IsWord(access.WhenNotNull, locals),
        ElementAccessExpressionSyntax element => IsWord(element.Expression, locals),
        InvocationExpressionSyntax call => IsWordCall(call, locals),
        _ => NameOf(e) is { Length: > 0 } name && (WordNames.IsMatch(name) || (e is IdentifierNameSyntax && locals.Contains(name))),
    };

    static bool IsWordCall(InvocationExpressionSyntax call, HashSet<string> locals)
    {
        string name = NameOf(call.Expression);
        var args = call.ArgumentList.Arguments;
        if (WordCalls.IsMatch(name)) return true;
        // a short text with a key of its own, put into another sentence: translated by itself, it may not fit there
        if (_keyed && args.Count == 1 && (call.Expression.ToString() == "I18n.T" || name == "EXAMINE_HINT" || name.StartsWith("span_", StringComparison.Ordinal)))
            return call.Expression.ToString() == "I18n.T" || IsWord(args[0].Expression, locals);
        if (name == "get_var") return args.Count > 1 && args[1].Expression is LiteralExpressionSyntax field && WordNames.IsMatch(field.Token.ValueText);
        if (name == "text") return args.Skip(1).Any(a => IsWord(a.Expression, locals)); // Dm.text("[]", value)
        return Through.Contains(name) && (args.Any(a => IsWord(a.Expression, locals))
            || (name == "ToString" && call.Expression is MemberAccessExpressionSyntax member && IsWord(member.Expression, locals)));
    }

    // the variables of a method that are given such a word anywhere in it
    static HashSet<string> LocalsOf(SyntaxNode method)
    {
        var given = method.DescendantNodes().OfType<VariableDeclaratorSyntax>().Where(v => v.Initializer != null)
            .Select(v => (Name: v.Identifier.ValueText, Value: v.Initializer.Value))
            .Concat(method.DescendantNodes().OfType<AssignmentExpressionSyntax>().Where(a => a.Left is IdentifierNameSyntax)
                .Select(a => (Name: NameOf(a.Left), Value: a.Right))).ToList();
        var locals = new HashSet<string>(StringComparer.Ordinal);
        for (int before = -1; before != locals.Count;)
        {
            before = locals.Count;
            foreach (var (name, value) in given) if (IsWord(value, locals)) locals.Add(name);
        }
        return locals;
    }

    /// <summary>
    /// Lists the messages whose call passes a bare piece of English as a value: a line for each such call, the key, a
    /// tab and the place in the code. What <c>draft-export --keys</c> reads.
    /// </summary>
    public static int Pieces(string repo, string output, bool keyed = false)
    {
        _keyed = keyed;
        string root = Path.Combine(repo, "src", "Core", "Tg");
        var lines = new List<string>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (string file in Code(repo))
        {
            string group = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (group.StartsWith("Generated/", StringComparison.Ordinal)) continue;
            group = group.Substring(0, group.Length - ".cs".Length);
            string text = File.ReadAllText(file), english = Messages.FileOf(repo, "en", group);
            if (!Regex.IsMatch(text, @"I18n\.(T|Kept)\(Tx\.") || !File.Exists(english)) continue;
            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (FtlFile.Block entry in FtlFile.Load(english).Entries) fields.TryAdd(entry.Name.Replace('-', '_'), entry.Name);
            SyntaxNode tree = CSharpSyntaxTree.ParseText(text).GetRoot();
            var known = new Dictionary<SyntaxNode, HashSet<string>>();
            foreach (InvocationExpressionSyntax call in tree.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                var args = call.ArgumentList.Arguments;
                if (call.Expression.ToString() is not ("I18n.T" or "I18n.Kept") || args.Count < 2
                    || args[0].Expression is not MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "Tx" } } key) continue;
                SyntaxNode method = call.Ancestors().OfType<MemberDeclarationSyntax>().First();
                if (!known.TryGetValue(method, out var locals)) known[method] = locals = LocalsOf(method);
                if (!args.Skip(1).Any(a => IsWord(a.Expression, locals))) continue;
                if (!fields.TryGetValue(key.Name.Identifier.ValueText, out string name)) { Console.Error.WriteLine($"{group}: no entry for {key}"); continue; }
                keys.Add(group + "/" + name);
                lines.Add($"{group}/{name}\tsrc/Core/Tg/{group}.cs:{call.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {Regex.Replace(call.ToString(), @"\s+", " ")}\n");
            }
        }
        FtlFile.Write(output, string.Concat(lines));
        Console.WriteLine($"{keys.Count} messages take a bare English word, in {lines.Count} calls: {output}");
        return 0;
    }
}
