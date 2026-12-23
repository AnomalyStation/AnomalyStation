using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Anomaly.Tools.Locale;

/// <summary>
/// <c>unkeyed</c> (docs/ai/specs/localization.md 3.6): finds the messages that the game gives a player with no key, a bare
/// literal or a <c>Dm.text</c> where a call shows it, and lists them in <c>build/locale/unkeyed.txt</c>. With <c>--wrap</c>
/// it writes <c>I18n.T</c> around those whose text stays the same for certain; <c>assign-keys</c> then gives them their keys.
/// </summary>
public static class Unkeyed
{
    /// <summary>One text with no key: its line, the call or list that shows it, why it is not wrapped (null: it can be), and its code.</summary>
    public readonly record struct Found(int Line, string Place, string Reason, string Code);

    static HashSet<string> Words(string list) => new(list.Split((char[])null, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);

    // The arguments that a player reads, by their number or their name. A window's choices are not here: code compares the answer
    // with them, so they are words of misc/labels (Words.Collect).
    static readonly HashSet<string> Shown = Words("""
        to_chat#1 to_chat:html to_chat:text to_chat_immediate#1 show_message#0 send_to_playing_players#0
        visible_message#0 visible_message#1 visible_message#2 visible_message:message visible_message:self_message visible_message:blind_message
        audible_message#0 audible_message#1 audible_message:message audible_message:self_message audible_message:deaf_message
        balloon_alert#1 balloon_alert_to_viewers#0 balloon_alert_to_viewers#1 balloon_alert_to_hearers#0 loc_balloon_alert#1 loc_balloon_alert#2
        say#0 say:message speak#0 speak:message manual_emote#0 radio_message#0 bank_card_talk#0 atom_say#0
        priority_announce#0 priority_announce#1 priority_announce:text priority_announce:title priority_announce:sender_override
        minor_announce#0 minor_announce#1 minor_announce:message minor_announce:title level_announce#0
        notify_ghosts#0 notify_ghosts:header notify_ghosts:message deadchat_broadcast#0 deadchat_broadcast#1 notify_revival#0
        poll_ghost_candidates#0 poll_ghost_candidates:question poll_ghost_candidates:role_name_text poll_ghosts_for_target#0
        poll_ghosts_for_target:question poll_ghosts_for_target:role_name_text poll_candidates#0 poll_candidates:role_name_text
        tgui_alert#1 tgui_alert#2 tgui_alert:message tgui_alert:title tgui_input_text#1 tgui_input_text#2 tgui_input_text:message tgui_input_text:title
        tgui_input_list#1 tgui_input_list#2 tgui_input_list:message tgui_input_list:title tgui_input_number#1 tgui_input_number#2
        tgui_input_number:message tgui_input_number:title tgui_color_picker#1 tgui_color_picker#2
        conditional_tooltip#0 conditional_tooltip#1 set:context[] set:examine_list[] set:explanation_text
        """);
    // Lists a player reads, by the variable's name and the method that fills it.
    static readonly Regex ShownList = new(@"^append:\w+@(?:\w*examine\w*|healthscan|chemscan|scan_cadaver|check_self_for_injuries|check_for_injuries|roundend_report)$", RegexOptions.Compiled);

    // Calls whose answer is their argument, or one of what it holds.
    static readonly HashSet<string> Through = Words("str capitalize full_capitalize LOWER_TEXT lowertext uppertext pick list string_list ToString EXAMINE_HINT boxed_message custom_boxed_message examine_block separator_hr");

    // What only admins and developers see (it stays English), and code that shows nothing.
    static readonly Regex SkippedFiles = new(@"(?:^|/)(?:obj|bin|Generated|Infrastructure|BehaviorTrees|Builtin|__DEFINES|admin|debug|unit_tests|tgs|buildmode|logging|view_variables|asset_cache|error_handler|vv_outfit)(?:/|\.cs$)|debug|admin_|^controllers/(?:admin|configuration|master|failsafe|globals|subsystem\.)"
        + @"|^controllers/subsystem/(?:mapping|explosions|air|dynamic/.*)\.cs|^__HELPERS/(?:atoms|files|hallucinations|cmp)\.cs|procedural_mapping/|podlauncher|request_manager|datums/votes/custom_vote", RegexOptions.Compiled);
    static readonly Regex SkippedMethods = new(@"^(?:vv_|admin_|Admin|debug_|cmd_|log_|edit_faction)", RegexOptions.Compiled);

    static readonly Regex Word = new(@"\p{L}{2}", RegexOptions.Compiled);
    // what a template holds beside its words: tags, entities, text macros
    static readonly Regex NotWords = new(@"<[^>]*>|&#?\w+;|\\\w+", RegexOptions.Compiled);

    static string NameOf(ExpressionSyntax e) => e switch
    {
        SimpleNameSyntax name => name.Identifier.ValueText,
        MemberAccessExpressionSyntax member => NameOf(member.Name),
        MemberBindingExpressionSyntax bound => NameOf(bound.Name),
        ElementAccessExpressionSyntax element => NameOf(element.Expression) + "[]",
        _ => "",
    };

    static bool IsDmText(SyntaxNode n) => n is InvocationExpressionSyntax call && call.Expression.ToString() == "Dm.text";
    static bool IsKeyed(SyntaxNode n) => n is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "I18n" } } };

    // Where a value ends up: a call and its argument, a variable, a list, "compared". joined: it is a part of a longer text put
    // together with +. text: the nearest text that takes it as a value.
    static string PlaceOf(SyntaxNode n, out bool joined, out SyntaxNode text)
    {
        joined = false;
        text = null;
        while (true)
        {
            SyntaxNode at = n;
            n = n.Parent;
            switch (n)
            {
                case ParenthesizedExpressionSyntax or CastExpressionSyntax or SwitchExpressionArmSyntax: continue;
                case SwitchExpressionSyntax choice when choice.GoverningExpression != at: continue;
                case ConditionalExpressionSyntax choice when choice.Condition != at: continue;
                case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.CoalesceExpression) || (binary.IsKind(SyntaxKind.AsExpression) && binary.Left == at): continue;
                case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AddExpression): joined = true; continue;
                case SwitchExpressionSyntax or ConditionalExpressionSyntax or BinaryExpressionSyntax or ConstantPatternSyntax or CaseSwitchLabelSyntax: return "compared";
                case EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax variable }: return "set:" + variable.Identifier.ValueText;
                case AssignmentExpressionSyntax set when set.Right == at:
                    joined |= set.IsKind(SyntaxKind.AddAssignmentExpression);
                    return "set:" + NameOf(set.Left);
                case MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ToString", Parent: InvocationExpressionSyntax call }: n = call; continue;
                case ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } args } argument:
                {
                    int index = args.Arguments.IndexOf(argument);
                    if (IsDmText(call) || IsKeyed(call))
                    {
                        if (index == 0) return "template";
                        text ??= call;
                        n = call;
                        continue;
                    }
                    string name = NameOf(call.Expression);
                    if (name == "custom_boxed_message" && index == 0) return "";   // the box's class
                    if (Through.Contains(name) || name.StartsWith("span_", StringComparison.Ordinal)) { n = call; continue; }
                    if (name == "eq") return "compared";
                    if (name == "append" && index > 0)
                        return "append:" + NameOf(args.Arguments[0].Expression) + "@" + MethodOf(call)?.Identifier.ValueText;
                    return name + (argument.NameColon != null ? ":" + argument.NameColon.Name : "#" + index);
                }
                default: return "";
            }
        }
    }

    static MethodDeclarationSyntax MethodOf(SyntaxNode n) => n.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault();

    static bool IsShown(string place) => Shown.Contains(place) || ShownList.IsMatch(place);

    // The variables of a method that go whole into a call that shows them, each with the call; not those that code compares with a text.
    static Dictionary<string, string> ShownVariables(MethodDeclarationSyntax method)
    {
        var own = method.DescendantNodes().OfType<VariableDeclaratorSyntax>().Select(v => v.Identifier.ValueText).ToHashSet(StringComparer.Ordinal);
        var shown = new Dictionary<string, string>(StringComparer.Ordinal);
        var compared = new HashSet<string>(StringComparer.Ordinal);
        foreach (IdentifierNameSyntax use in method.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            if (!own.Contains(use.Identifier.ValueText)) continue;
            string place = PlaceOf(use, out bool joined, out SyntaxNode text);
            if (place == "compared" && text == null) compared.Add(use.Identifier.ValueText);
            else if (IsShown(place) && !joined && text == null) shown.TryAdd(use.Identifier.ValueText, place);
        }
        foreach (string name in compared) shown.Remove(name);
        return shown;
    }

    static bool HasWords(string template) => Word.IsMatch(NotWords.Replace(template, " "));

    /// <summary>The texts of <paramref name="code"/> that a player sees and no key names; <paramref name="wrapped"/> is the code with <c>I18n.T</c> around those that can take it.</summary>
    public static List<Found> Scan(string code, out string wrapped)
    {
        SyntaxNode root = CSharpSyntaxTree.ParseText(code).GetRoot();
        var found = new List<Found>();
        var edits = new List<(int Start, int End, string With)>();
        var variables = new Dictionary<MethodDeclarationSyntax, Dictionary<string, string>>();
        var taken = new HashSet<SyntaxNode>();   // the Dm.text calls that get a key
        foreach (ExpressionSyntax n in root.DescendantNodes().OfType<ExpressionSyntax>())
        {
            bool literal = n.IsKind(SyntaxKind.StringLiteralExpression);
            if (!literal && !IsDmText(n)) continue;
            string place = PlaceOf(n, out bool joined, out SyntaxNode text);
            if (place is "" or "compared" or "template") continue;
            MethodDeclarationSyntax method = MethodOf(n);
            if (method == null) continue;
            if (!IsShown(place))
            {
                if (!variables.TryGetValue(method, out var shown)) variables[method] = shown = ShownVariables(method);
                if (!place.StartsWith("set:", StringComparison.Ordinal) || !shown.TryGetValue(place.Substring(4), out string call)) continue;
                place += " in " + call;
            }
            // a value of a text that has a key already is a word its translation knows (the pieces command lists those)
            if (text != null && !taken.Contains(text)) continue;
            if (SkippedMethods.IsMatch(method.Identifier.ValueText) || (method.Parent as TypeDeclarationSyntax)?.Identifier.ValueText.Contains("_admin", StringComparison.Ordinal) == true
                || method.ToString().Contains("check_rights(", StringComparison.Ordinal)) continue;

            var args = (n as InvocationExpressionSyntax)?.ArgumentList.Arguments;
            string template = literal ? ((LiteralExpressionSyntax)n).Token.ValueText
                : args.Value.Count > 0 && args.Value[0].Expression is LiteralExpressionSyntax { Token.Value: string first } ? first : null;
            // a message made of values alone ("[] []!", a thing and what it does): whether it needs a key is for a person to say
            bool values = template != null && !HasWords(template);
            if (values && (text != null || literal || joined || args.Value.Count < 3)) continue;
            // one word put into a sentence stays a value the translation chooses by
            if (literal && text != null && !template.Trim().Contains(' ')) continue;
            // what is put on the end of a message (message += "...") becomes one sentence with it: message = I18n.T("[]...", message)
            var added = text == null && n.Parent is AssignmentExpressionSyntax { Left: IdentifierNameSyntax } end && end.IsKind(SyntaxKind.AddAssignmentExpression) ? end : null;
            string reason = template == null ? "made at run time"
                : values ? "values alone"
                : joined && added == null ? "a piece joined with +"
                : literal && template.AsSpan().IndexOfAny('[', '\\') >= 0 ? "a bracket or a backslash in a literal"
                : null;
            found.Add(new Found(n.GetLocation().GetLineSpan().StartLinePosition.Line + 1, place, reason, Regex.Replace(n.ToString(), @"\s+", " ")));
            if (reason != null) continue;
            // an objective is read long after it is set: a text with values must keep its record
            string give = place == "set:explanation_text" && (args?.Count > 1 || added != null) ? "I18n.Kept" : "I18n.T";
            if (added != null)
            {
                SyntaxNode start = literal ? n : args.Value[0].Expression;
                edits.Add((added.OperatorToken.SpanStart, start.SpanStart, "= " + give + "("));
                edits.Add((start.SpanStart + 1, start.SpanStart + 1, "[]"));
                edits.Add((start.Span.End, start.Span.End, ", " + added.Left + (literal ? ")" : "")));
                taken.Add(n);
            }
            else if (literal) edits.Add((n.SpanStart, n.Span.End, "I18n.T(" + n + ")"));
            else
            {
                ExpressionSyntax callee = ((InvocationExpressionSyntax)n).Expression;
                edits.Add((callee.SpanStart, callee.Span.End, give));
                taken.Add(n);
            }
        }
        wrapped = code;
        foreach (var (from, to, with) in edits.OrderByDescending(e => e.Start)) wrapped = wrapped.Remove(from, to - from).Insert(from, with);
        return found;
    }

    public static int Run(string repo, bool wrap)
    {
        string root = Path.Combine(repo, "src", "Core", "Tg"), output = Path.Combine(repo, "build", "locale", "unkeyed.txt");
        var lines = new List<string>();
        var calls = new SortedDictionary<string, int>(StringComparer.Ordinal);
        int can = 0;
        foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
        {
            string rel = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (SkippedFiles.IsMatch(rel)) continue;
            string code = File.ReadAllText(file);
            List<Found> found = Scan(code, out string wrapped);
            foreach (Found one in found)
            {
                lines.Add($"src/Core/Tg/{rel}:{one.Line}\t{one.Place}\t{one.Reason ?? "-"}\t{one.Code}\n");
                string call = Regex.Match(one.Place, @"[\w@:\[\]]+(?=[#:]\w+$|$)").Value;
                calls[call] = calls.GetValueOrDefault(call) + 1;
                if (one.Reason == null) can++;
            }
            if (wrap && wrapped != code) AssignKeys.WriteCode(file, wrapped);
        }
        FtlFile.Write(output, string.Concat(lines));
        foreach (var (call, count) in calls.OrderByDescending(c => c.Value)) Console.WriteLine($"{count,6}  {call}");
        Console.WriteLine($"{lines.Count} shown texts have no key, {can} of them can take one{(wrap ? " and are wrapped now: run assign-keys" : "")}: {output}");
        return 0;
    }
}
