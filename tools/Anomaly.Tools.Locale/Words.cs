using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Anomaly.Core.DmShim;
using Anomaly.Core.Locale;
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
    // The variables and parameters that hold attack verbs, and those of a touch, a push and a hit an animal gets, by the code's names for them.
    const string Verbs = @"\w*attack_verbs?(?:_\w+)?|(?:current_)?atk_verb|hitverb|blobbernaut_message|alt_continuous|alt_simple|response_(?:help|disarm|harm)_(?:continuous|simple)";
    // Phrases of the types' data that sentences take: how a wound happens, looks and is treated, what a magazine's rounds are called, how a thrown thing bounces off a beast.
    const string Phrases = "occur_text|examine_desc|(?:simple_|homemade_)?treat_text|treat_text_short|simple_desc|casing_phrasing|throw_blocked_message|throw_message";
    // Where a thing was put on a person ("in your backpack").
    static readonly Regex Places = new(@"\bLOCATION_\w+ = (?<list>""[^""]*"")", RegexOptions.Compiled);
    // A value of theirs: a list of literals or one literal, set directly or given to Dm.named("attack_verb_simple_on", ...).
    static Regex Values(string names) => new($@"\b(?:{names})""?\s*(?:=|,)\s*(?:string_list\(\s*)?(?:Dm\.list\((?<list>[^)]*)\)|(?<list>""(?:[^""\\]|\\.)*""))", RegexOptions.Compiled);
    // A job's title, its superiors, the job on an ID card: these names mean other things in other types.
    static readonly Regex JobFiles = new(@"[\\/](datum\.(job|id_trim)\.g\.cs|modules[\\/]jobs[\\/].*|id_trim[\\/].*)$", RegexOptions.Compiled);
    // The verbs of a say line, on a thing, its tongue or a mob's own; a radio channel's name is a constant.
    const string Says = @"verb_(?:say|ask|exclaim|whisper|sing|yell)|(?:temp_)?say_mod|speak_emote";
    static readonly Regex Channels = new(@"\bRADIO_CHANNEL_\w+ = (?<list>""[^""]*"")", RegexOptions.Compiled);
    // Whole lines that mobs without a player say, and the emotes they do: an animal's, a restaurant robot's, a trader's, a bot's.
    const string Speech = @"speak|emote_(?:see|hear)|BB_EMOTE_(?:SAY|SEE|HEAR)\]?|BB_speech_lines|(?:found_seat|cant_find_seat|wait_for_food|leave_happy|leave_mad|say)_lines"
        + "|(?:friendly_pull|wrong_item|first_warning|second_warning|self_defense|summon)_line|bane_quotes|emotion_list|fat_facts|say_phrases|rampant_speeches|cry_(?:alone|still)_messages|toysay|vend_reply|BB_(?:eat_)?emotes|speech_list|winlines";
    // An emote's texts: "message" means other things in other files. %t is what the emote is aimed at.
    const string EmoteTexts = @"message(?:_mime|_alien|_larva|_robot|_AI|_monkey|_animal_or_basic|_param)?";
    static readonly Regex EmoteFiles = new(@"[\\/](datum\.emote[^\\/]*\.g|emotes?|imaginary_friend)\.cs$", RegexOptions.Compiled);
    // Whole messages of the types' data that a player is sent as they are: a client finds them by their English.
    const string Sent = "gain_text|lose_text|text_(?:gain|lose)_indication|(?:de)?activate_message|(?:de)?active_msg|chosen_message|unlock_text|mix_message|harvest_message_(?:low|med|high)|playstyle_string|you_are_text|flavour_text";
    static readonly Regex MoodFiles = In(@"datum\.mood_event\.g");
    // a message whole in one span is known by what is in it
    static readonly Regex Span = new(@"^<span[^>]*>((?:(?!</?span).)*)</span>$", RegexOptions.Compiled);
    // A trader's lines: each kind of them is a list of its own.
    static readonly Regex TraderLines = new(@"\bDm\.kv\(""(?:\w+_PHRASE|TRADER_\w+)"", Dm\.list\((?<list>[^;]*?)\)\)", RegexOptions.Compiled);
    static readonly Regex TraderFiles = In(@"datum\.trader_data\.g|datum\.g|trader[\\/].*");
    static readonly Regex Literal = new(@"""((?:[^""\\]|\\.)*)""", RegexOptions.Compiled);

    // Values of the types' data that the server's windows show as they are, and what separates several in one text:
    // a program's name and what it does, a research node, a circuit component, a crate's group, an access, a design's categories, a wire, a
    // vending machine's shelves and what it advertises.
    static readonly (Regex Files, Regex Values, char Separator)[] Labels =
    [
        (In(@"datum\.computer_file\.g|file_system[\\/].*"), Values("filedesc|extended_desc"), '\0'),
        (In(@"datum\.techweb_node\.g"), Values("display_name|description"), '\0'),
        (In(@"obj\.item\.circuit_component\.g"), Values("display_name|category"), '\0'),
        (In(@"datum\.supply_pack\.g"), Values("group"), '\0'),
        (In(@"id_access"), new(@"\bdesc_by_access\[\w+\] = (?<list>""[^""]*"")", RegexOptions.Compiled), '\0'),
        (In(@"research_categories\.g"), new(@"\bRND_\w+ = (?<list>""/?[A-Z][^""]*"")", RegexOptions.Compiled), '/'),
        (In(@"wires\.g"), new(@"\bWIRE_\w+ = (?<list>""[^""]*"")", RegexOptions.Compiled), '\0'),
        (In(@"obj\.machinery\.vending\.g|vending[\\/].*"), Values("product_slogans|product_ads"), ';'),
        // a window's choices (code compares the answer with them, so they are not keyed in the code), a circuit component's ports
        (new(@"^(?!.*[\\/](?:admin|debug|Generated)[\\/])", RegexOptions.Compiled), new(@"\btgui_(?:alert|input_list)\((?:[^;""]|""(?:[^""\\]|\\.)*"")*?\bDm\.list\((?<list>(?:""(?:[^""\\]|\\.)*""(?:, )?)+)\)", RegexOptions.Compiled), '\0'),
        (In(@"wiremod[\\/].*"), new(@"\badd_(?:input|output|option)_port\((?<list>""[^""]*"")", RegexOptions.Compiled), '\0'),
        (In(@"obj\.machinery\.vending\.g|vending[\\/].*"), new(@"\bDm\.kv\(""name"", (?<list>""[^""]*"")\)", RegexOptions.Compiled), '\0'),
    ];

    static Regex In(string file) => new($@"[\\/](?:{file})\.cs$", RegexOptions.Compiled);

    static IEnumerable<string> Code(string repo) =>
        Directory.EnumerateFiles(Path.Combine(repo, "src", "Core", "Tg"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !Regex.IsMatch(f, @"[\\/](obj|bin)[\\/]")).OrderBy(f => f, StringComparer.Ordinal);

    /// <summary>Adds to the word files (<c>misc/verbs</c>, <c>misc/zones</c>, <c>misc/jobs</c>, <c>misc/says</c>, <c>misc/channels</c>, <c>misc/phrases</c>), to <c>misc/speech</c>, <c>misc/messages</c> and <c>misc/emote_messages</c> of <c>locale/en</c> the values the code has and they lack, and to <c>misc/labels</c> the values windows show that no entry has; an entry that is there stays.</summary>
    public static int Collect(string repo)
    {
        var groups = new (string Name, Regex Values, Regex Files, SortedSet<string> Found)[]
        {
            ("misc/verbs", Values(Verbs), null, new(StringComparer.Ordinal)),
            ("misc/zones", Values("plaintext_zone"), null, new(StringComparer.Ordinal)),
            ("misc/jobs", Values("title|supervisors|assignment|intern_alt_name"), JobFiles, new(StringComparer.Ordinal)),
            ("misc/says", Values(Says), null, new(StringComparer.Ordinal)),
            ("misc/channels", Channels, null, new(StringComparer.Ordinal)),
            ("misc/phrases", Values(Phrases), null, new(StringComparer.Ordinal)),
            ("misc/phrases", Places, null, new(StringComparer.Ordinal)),
            ("misc/speech", Values(Speech), null, new(StringComparer.Ordinal)),
            ("misc/speech", TraderLines, TraderFiles, new(StringComparer.Ordinal)),
            ("misc/messages", Values(Sent), null, new(StringComparer.Ordinal)),
            ("misc/messages", Values("description"), MoodFiles, new(StringComparer.Ordinal)),
            ("misc/emote_messages", Values("death_message"), null, new(StringComparer.Ordinal)), // what a mob's last gasp looks like
            ("misc/emote_messages", Values(EmoteTexts), EmoteFiles, new(StringComparer.Ordinal)),
        };
        var labels = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string file in Code(repo))
        {
            string text = Regex.Replace(File.ReadAllText(file), @"//[^\n]*", "");
            foreach (var (files, values, separator) in Labels)
                if (files.IsMatch(file))
                    foreach (Match value in values.Matches(text))
                        foreach (Match m in Literal.Matches(value.Groups["list"].Value))
                            foreach (string label in m.Groups[1].Value.Split(separator, StringSplitOptions.TrimEntries))
                                if (!label.Contains('\\') && !label.Contains('[') && label.Any(char.IsLetter)) labels.Add(label);
            foreach (var (_, values, files, found) in groups)
                foreach (Match value in files?.IsMatch(file) == false ? [] : values.Matches(text).AsEnumerable())
                    foreach (Match m in Literal.Matches(value.Groups["list"].Value))
                        // a word with "_" is the name of a parameter in a list of names, not a value
                        if (m.Groups[1].Value is { Length: > 0 } word && !word.Contains('[') && !word.Contains('\\') && !word.Contains('_') && word.Replace("%t", "").Any(char.IsLetter)) found.Add(Span.Replace(word, "$1").Replace("%t", "[]"));
        }
        foreach (var (name, _, _, found) in groups)
        {
            if (name == "misc/messages") RemoveShown(repo, found);
            Add(repo, name, found);
        }
        RemoveShown(repo, labels);
        Add(repo, "misc/labels", labels);
        return 0;
    }

    // Leaves the labels that no entry has. A client finds a whole text by its English: a name of a type whatever its capitals, any other text as it is.
    static void RemoveShown(string repo, SortedSet<string> labels)
    {
        string root = Path.Combine(repo, "locale", "en");
        var texts = new HashSet<string>(StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in Directory.EnumerateFiles(root, "*.ftl", SearchOption.AllDirectories))
        {
            string group = Path.GetRelativePath(root, path).Replace('\\', '/').Replace(".ftl", "");
            if (FluentMessages.IsWords(group) && group != "misc/jobs") continue;
            foreach (var (name, text) in TextGroup.Parse(FtlFile.ReadText(path), null))
                (group.StartsWith("types/", StringComparison.Ordinal) && !name.EndsWith("--desc", StringComparison.Ordinal) ? names : texts)
                    .Add(Regex.Replace(text.Template, @"\\(im)?proper ?", ""));
        }
        labels.RemoveWhere(label => texts.Contains(label) || names.Contains(label));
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
    static readonly Regex WordNames = new($@"^(?:{Verbs}|{Says}|{Phrases}|plaintext_zone|body_zone|\w*preposition|prep|message_verb_\w+)$", RegexOptions.Compiled);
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
