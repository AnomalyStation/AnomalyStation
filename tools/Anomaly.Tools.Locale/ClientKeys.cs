using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Anomaly.Core.DmShim;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Anomaly.Tools.Locale;

/// <summary>
/// <c>assign-keys --client</c> (docs/ai/specs/localization.md 4.4): gives the interface texts of the client's code
/// keys. A literal that is shown becomes <c>Tx.name.Text</c>; a text joined or interpolated from literals and values
/// becomes <c>Loc.T(Tx.name, values...)</c>; the English goes to <c>locale/en/client/&lt;the code file&gt;.ftl</c>.
/// Whether a literal is shown is read from its place in the syntax tree; what is left is listed with the reason in
/// <c>build/locale/client-left.txt</c>. Run again after new code is written: keys and entries that exist are kept.
/// </summary>
public static class ClientKeys
{
    public const string TextsNamespace = "Anomaly.Client.Texts";

    // Folders with no interface text, beside the map editor and the developer panels: names of models, sounds and icon states,
    // shaders, the wire. Shared/World is the replica of the map but for the two tables of picture options.
    static readonly string[] SkippedFolders = { "Shared/Models/", "Shared/Audio/", "Audio/", "Shared/Icons/", "Icons/", "Shared/Light/", "Light/",
        "Shared/Maptext/", "Shared/Render/", "Render/", "Shared/World/", "Shared/Locale/", "Locale/" };
    static readonly string[] Kept = { "Shared/World/RenderPresets.cs", "Shared/World/PostLook.cs" };
    // Files of the skipped kinds elsewhere: developer panels, the wiki's converter and the check of its pages, the
    // translator's request to its model, theme type names.
    static readonly string[] SkippedFiles = { "GameScene.ZonePainter.cs", "GameScene.Audio.cs", "GameScene.PortStatus.cs", "Shared/Play/ZoneFileGuard.cs",
        "Shared/Play/HeldPose.cs", "Shared/Guidebook/GuidebookAudit.cs", "Shared/Guidebook/PageConverter.cs", "Shared/Guidebook/WikiPictures.cs", "Shared/Speech/ChatTranslation.cs", "Hud/MenuStyle.cs", "Hud/ApngFrames.cs" };

    // the map editor and the developer panels stay English
    static readonly string[] DevFolders = { "/Editor/", "/Dev/", "/Shared/Editor/", "/Shared/Dev/" };
    static readonly string[] DevFiles = { "DevPanels.cs", "GameScene.Tools.cs", "ClientArgs.cs", "ConsoleCatalog.cs", "GuidebookWikiPages.cs", "ChatHighlights.cs" };
    static readonly string[] DevFilePrefixes = { "/GameScene.Editor", "/GameScene.Dev", "/FakeServer" };

    static HashSet<string> Words(string list) => new(list.Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);

    // What a call's argument is when the call is one of these: a line of the log or of the developer console, or a name for code.
    // "Call#1" is the second argument alone.
    static readonly HashSet<string> HiddenCalls = Words("""
        Log AddLog Report Scope DevCommand Message#0 CloseThingsHere#0 Fixture#1
        Str#0 Num#0 Truthy#0 Arr#0 Get#0 Obj#0 Has#0 Bool#0 TryGetValue#0 ContainsKey#0 UseState#0 SetState#0
        StartsWith EndsWith Contains IndexOf LastIndexOf Replace Split Combine IsMatch Match Matches ToString TryParseExact ParseExact Join GetBytes
        GetNode GetNodeOrNull FindChildren HasMeta SetMeta GetMeta SetColor SetFont SetFontSize SetStylebox SetConstant WriteChunk Ensure Css
        Set Claim ActionOf IsOnly AssignKeyboard Invoke ShowSettingsPage Raw OpenContainer Append GetStringSize
        """.Replace("\r", "").Replace('\n', ' '));
    // The same for what is constructed: a keybinding's category and key, a chat type's selector.
    static readonly HashSet<string> HiddenTypes = Words("StringName NodePath Regex SpeechModelFile TgKeybinding#2 TgKeybinding#3 ChatMessageType#3");
    static readonly HashSet<string> HiddenReceivers = Words("GD ImGui Console Debug Errors Environment OS Regex");

    // Properties, variables and methods whose value is not shown.
    static readonly HashSet<string> HiddenNames = Words("""
        Key Name Icon IconState Color LabelColor BorderColor Background FillColor StrokeColor GetActionColor LevelColor fill WindowTheme Theme
        Font FontNames Fonts FontFamily FontSize SansNames Width Height InternalNamespaces LowerCaseWords UpperCaseWords Spaces problem
        InputDevice OutputDevice _settingsPage ThingsHereEnds Follow InterfaceCommand PredictionLine JsNumber IgnoreUnlessLiked CommandJobs Department2Color combo on what
        """.Replace("\r", "").Replace('\n', ' '));

    // Where a text joined from pieces is known to be shown whole: the text properties, the engine's calls and the windows'
    // own helpers that take the shown text, and the variables and methods named for what they show.
    static readonly HashSet<string> TextPlaces = Words("""
        set:Text set:Label set:Tooltip set:Title set:TooltipText set:PlaceholderText set:TextValue
        Window#2 AddItem#0 AddCheckItem#0 SetItemText#1 SetTabTitle#1 T#0
        Paragraph#1 Line#1 Span#1 Text#1 TextItem#1 Item#0 Item#2 Supply#2 Tab#2 Wide#2 Note#0 Entry#0 Bar#3 ConfigRow#2 Cell#1 Render#3 Str#1
        CapitalizeFirst#0 CapitalizeAll#0 GenericUplink#1 Uplink.Item#5 Uplink.Item#7 MessageModal#2 ObjectivePrintout#1 HeaderCell#0 Right#0 Small#0
        ShowHeard#0 ShowStatus#0 Refuse#0
        title tooltip status count notice noticeBoxText costDisplay requirements heading howTo doorText set:buttonTooltip set:howDead set:note
        return:Title return:TitleOf return:Label return:Status return:TextOf return:TvLines return:DockRefusal return:Explain return:BoundMessage
        return:UseInHand return:WalkHold return:FreeCursor return:Mic return:Presets return:InteractToSit return:ActionRowKeys return:PicturesText
        return:PlayerString return:FormatPerSecond return:FormatReagentName return:GetPHMessage return:GetTemperatureMessage return:RangeText
        return:FormatPressure return:FlagName return:FormatCodes return:CheckAttempts return:FloorText return:TagOf return:Tooltip
        """.Replace("\r", "").Replace('\n', ' '));

    // Colours, regular expressions and log lines that hold a space, and tg's data fields named as words (IDName, IDJob).
    static readonly Regex NotText = new(@"^(rgba?|hsla?|linear-gradient|radial-gradient|calc|url)\(|^\[anomaly\]|^ID[A-Z][a-z]+$|\(\?:|\(\[|\\d", RegexOptions.Compiled);
    static readonly Regex Word = new(@"\p{L}{2}", RegexOptions.Compiled);

    public static bool InScope(string rel)
        => Kept.Contains(rel)
            || (!SkippedFolders.Any(f => rel.StartsWith(f, StringComparison.Ordinal))
                && !SkippedFiles.Contains(rel)
                // the files directly in Shared are the connection, the test server and the command line
                && !(rel.StartsWith("Shared/", StringComparison.Ordinal) && rel.IndexOf('/', 7) < 0)
                && !StaysEnglish("/" + rel));

    static bool StaysEnglish(string rel) => DevFolders.Any(rel.Contains) || DevFiles.Any(rel.EndsWith) || DevFilePrefixes.Any(rel.Contains);

    public static int Run(string repo)
    {
        string root = Path.Combine(repo, "godot", "scripts");
        string english = Path.Combine(repo, "locale", "en", "client");
        var classes = new Dictionary<string, string>(StringComparer.Ordinal);
        var left = new List<string>();
        var reasons = new SortedDictionary<string, int>(StringComparer.Ordinal);
        int files = 0, keys = 0, plain = 0, joined = 0, marked = 0, compared = 0;
        foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
        {
            string rel = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (!InScope(rel)) continue;
            string group = "client/" + rel.Substring(0, rel.Length - ".cs".Length);
            string className = AssignKeys.ClassName(group);
            string ftl = Path.Combine(english, rel.Substring(0, rel.Length - ".cs".Length).Replace('/', Path.DirectorySeparatorChar) + ".ftl");
            string code = File.ReadAllText(file);
            var result = new ClientRewriter(code, className, File.Exists(ftl) ? File.ReadAllText(ftl) : "");
            foreach (var (line, text, reason) in result.Left)
            {
                left.Add($"godot/scripts/{rel}:{line}\t{reason}\t{text.Replace("\r", "").Replace("\n", "\\n")}");
                string kind = reason.Split(':')[0];
                reasons[kind] = reasons.GetValueOrDefault(kind) + 1;
            }
            if (result.Code == code) continue;
            if (classes.TryGetValue(className, out string other) && other != group)
                throw new InvalidOperationException($"the groups {other} and {group} would share the class {className}; rename one of the files");
            classes[className] = group;
            AssignKeys.WriteCode(file, result.Code);
            if (result.Entries.Count > 0) FtlFile.Append(ftl, string.Join("\n", result.Entries) + "\n");
            files++;
            keys += result.Entries.Count;
            plain += result.Plain; joined += result.Joined; marked += result.Marked; compared += result.Compared;
        }
        FtlFile.Write(Path.Combine(repo, "build", "locale", "client-left.txt"), string.Join("\n", left) + "\n");
        Console.WriteLine($"{files} files rewritten, {keys} new keys: {plain} literals, {joined} texts with values, {marked} I18n.T calls, {compared} compared values name a key");
        Console.WriteLine($"{left.Count} left (build/locale/client-left.txt):");
        foreach (var reason in reasons.OrderByDescending(r => r.Value)) Console.WriteLine($"  {reason.Value}\t{reason.Key}");
        return 0;
    }

    /// <summary>What a string's place in the code says of it.</summary>
    public enum Use
    {
        /// <summary>Shown to the player, as far as its place tells.</summary>
        Shown,
        /// <summary>Compared with a value of this file, or the value of a window's state: the same key as the shown text, if it is shown too.</summary>
        Compared,
        /// <summary>A piece of a text joined from pieces.</summary>
        Piece,
        /// <summary>Not shown.</summary>
        Hidden,
    }

    /// <summary>
    /// The use of an expression's value, with the reason for one that is not shown, and whether the place is one where
    /// a text joined from pieces is shown whole. The value is followed up through what only passes it on: <c>?:</c>,
    /// <c>??</c>, parentheses, a switch's arms, lists, tuples.
    /// </summary>
    public static (Use Use, string Reason, bool Whole) UseOf(ExpressionSyntax e)
    {
        SyntaxNode at = e;
        bool list = false;
        while (true)
        {
            SyntaxNode up = at.Parent;
            switch (up)
            {
                case ParenthesizedExpressionSyntax or CastExpressionSyntax or PostfixUnaryExpressionSyntax: at = up; continue;
                case ConditionalExpressionSyntax c when c.Condition != at: at = up; continue;
                case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.CoalesceExpression): at = up; continue;
                case SwitchExpressionArmSyntax arm when arm.Expression == at: at = arm.Parent; continue;
                // a dictionary's { key, value }
                case InitializerExpressionSyntax i when i.IsKind(SyntaxKind.ComplexElementInitializerExpression) && i.Expressions[0] == at: return Hide("dictionary key");
                case InitializerExpressionSyntax or ExpressionElementSyntax or CollectionExpressionSyntax or ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax
                    or BaseObjectCreationExpressionSyntax or ArgumentSyntax { Parent: TupleExpressionSyntax } or TupleExpressionSyntax:
                    list = true; at = up; continue;
                // a value inside a joined text is shown where that text is
                case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.AddExpression):
                    if (at == e) return (Use.Piece, "piece of a joined text", false);
                    while (up.Parent is BinaryExpressionSyntax more && more.IsKind(SyntaxKind.AddExpression)) up = up.Parent;
                    at = up; list = true; continue;
                case InterpolationSyntax: at = up.Parent; list = true; continue;
            }
            var (use, reason, whole) = PlaceOf(up, at);
            return use != Use.Hidden && Sent(up) is { } call ? Hide(call) : (use, reason, whole && !list);
        }
    }

    static (Use, string, bool) Hide(string reason) => (Use.Hidden, reason, false);

    // The call around a place that makes everything in it a log line, an error or data for the server; null for none.
    static string Sent(SyntaxNode at)
    {
        for (; at is not (null or StatementSyntax or LambdaExpressionSyntax or MemberDeclarationSyntax); at = at.Parent)
            switch (at)
            {
                case ThrowExpressionSyntax: return "error";
                case BaseObjectCreationExpressionSyntax { Parent: ThrowStatementSyntax }: return "error";
                case ObjectCreationExpressionSyntax o when o.Type.ToString().EndsWith("Exception", StringComparison.Ordinal): return "error";
                case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: SimpleNameSyntax r } } when HiddenReceivers.Contains(r.Identifier.Text): return "call: " + r.Identifier.Text;
                case InvocationExpressionSyntax i when Last(i.Expression) == "Act" && !MakesAButton(i): return "call: Act";
            }
        return at is ThrowStatementSyntax ? "error" : null;
    }

    // Act(...) alone, where a local function of that name returns something: it makes a button and is no call to the server.
    static bool MakesAButton(InvocationExpressionSyntax call) => call.Expression is IdentifierNameSyntax && call.SyntaxTree.GetRoot().DescendantNodes()
        .OfType<LocalFunctionStatementSyntax>().Any(f => f.Identifier.Text == "Act" && f.ReturnType.ToString() != "void");

    static (Use, string, bool) PlaceOf(SyntaxNode up, SyntaxNode at)
    {
        switch (up)
        {
            case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.EqualsExpression) || b.IsKind(SyntaxKind.NotEqualsExpression):
                return FromServer(b.Left == at ? b.Right : b.Left) ? Hide("compared with the server's data") : (Use.Compared, "comparison", false);
            case BinaryExpressionSyntax: return Hide("operand");
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.AddAssignmentExpression): return (Use.Piece, "piece of a joined text", false);
            case AssignmentExpressionSyntax a: return Named(Last(a.Left), "set:");
            case EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax v }:
                SyntaxTokenList modifiers = v.Parent?.Parent switch { FieldDeclarationSyntax f => f.Modifiers, LocalDeclarationStatementSyntax l => l.Modifiers, _ => default };
                return modifiers.Any(SyntaxKind.ConstKeyword) ? Hide("constant") : Named(v.Identifier.Text, "");
            case EqualsValueClauseSyntax { Parent: PropertyDeclarationSyntax p }: return Named(p.Identifier.Text, "");
            case EqualsValueClauseSyntax { Parent: ParameterSyntax }: return Hide("default value");
            case ArgumentSyntax { Parent: BracketedArgumentListSyntax }: return Hide("dictionary key");
            case ArgumentSyntax { Parent: BaseArgumentListSyntax { Parent: { } call } list } arg:
                string name = call switch
                {
                    InvocationExpressionSyntax i => Last(i.Expression),
                    ObjectCreationExpressionSyntax o => o.Type.ToString(),
                    _ => ListedType(call),
                };
                string place = name + "#" + list.Arguments.IndexOf(arg);
                if (arg.NameColon != null && HiddenNames.Contains(arg.NameColon.Name.Identifier.Text)) return Hide("name: " + arg.NameColon.Name);
                if (call is not InvocationExpressionSyntax && (HiddenTypes.Contains(name) || HiddenTypes.Contains(place))) return Hide("call: " + name);
                if (HiddenCalls.Contains(place) || (call is InvocationExpressionSyntax && HiddenCalls.Contains(name))) return Hide("call: " + name);
                if (name is "UseState" or "SetState") return (Use.Compared, "window state", false);
                return (Use.Shown, place, TextPlaces.Contains(place));
            case AttributeArgumentSyntax: return Hide("attribute");
            case ConstantPatternSyntax or CaseSwitchLabelSyntax: return Hide("pattern");
            case MemberAccessExpressionSyntax: return Hide("receiver of a call");
            case ReturnStatementSyntax or ArrowExpressionClauseSyntax:
                foreach (SyntaxNode a in up.Ancestors())
                {
                    if (a is LocalFunctionStatementSyntax l) return Named(l.Identifier.Text, "return:");
                    if (a is MethodDeclarationSyntax m) return Named(m.Identifier.Text, "return:");
                    if (a is PropertyDeclarationSyntax p) return Named(p.Identifier.Text, "return:");
                    if (a is LambdaExpressionSyntax) break;
                }
                return Hide("in doubt: value of a lambda");
            case ForEachVariableStatementSyntax or YieldStatementSyntax: return (Use.Shown, "list", false);
            default: return Hide("in doubt: " + up.Kind());
        }
    }

    // The type of a new(...) in a list, as the list's own declaration names it.
    static string ListedType(SyntaxNode created)
    {
        foreach (SyntaxNode a in created.Ancestors())
        {
            TypeSyntax type = a switch { ArrayCreationExpressionSyntax c => c.Type, VariableDeclarationSyntax v => v.Type, PropertyDeclarationSyntax p => p.Type, _ => null };
            if (type != null) return type is ArrayTypeSyntax array ? array.ElementType.ToString() : type.ToString();
            if (a is StatementSyntax or LambdaExpressionSyntax) break;
        }
        return "new";
    }

    static (Use, string, bool) Named(string name, string how)
        => HiddenNames.Contains(name) ? Hide("name: " + name) : (Use.Shown, how + name, TextPlaces.Contains(how + name));

    // data.Str("mode"), or a variable that holds it: the value is the server's English, not a text of this file.
    static bool FromServer(ExpressionSyntax value)
    {
        while (value is ParenthesizedExpressionSyntax p) value = p.Expression;
        if (value is BinaryExpressionSyntax b && b.IsKind(SyntaxKind.CoalesceExpression)) return FromServer(b.Left);
        if (value is InvocationExpressionSyntax i) return Last(i.Expression) == "Str";
        if (value is not IdentifierNameSyntax name) return false;
        SyntaxNode body = value.Ancestors().FirstOrDefault(a => a is BaseMethodDeclarationSyntax);
        return body?.DescendantNodes().OfType<VariableDeclaratorSyntax>()
            .Any(v => v.Identifier.Text == name.Identifier.Text && v.Initializer != null && v.Initializer.Value is not IdentifierNameSyntax && FromServer(v.Initializer.Value)) == true;
    }

    internal static string Last(ExpressionSyntax e) => e switch
    {
        MemberAccessExpressionSyntax m => m.Name.Identifier.Text,
        MemberBindingExpressionSyntax m => m.Name.Identifier.Text,
        SimpleNameSyntax s => s.Identifier.Text,
        ElementAccessExpressionSyntax x => Last(x.Expression),
        _ => e.Kind().ToString(),
    };

    static readonly Regex NotWords = new(@"://|^--|^res:|^user:|^/[a-z_]|\.[a-z0-9]{2,5}$|^#[0-9a-fA-F]{3,8}$|^\{|[<>]\w+[=>]|^[a-z0-9_.:\-/]+$|^[A-Za-z]+_[A-Za-z_0-9]+$|^[A-Z][a-z]+[A-Z][A-Za-z]+$|[{}]|^[A-Z]+[+\-:]\d", RegexOptions.Compiled);

    /// <summary>True for a text a person would read: it has a word of letters and is not a path, an id, a colour or a format.</summary>
    static bool ReadsAsWords(string s)
    {
        if (s.Length < 2 || NotWords.IsMatch(s)) return false;
        int letters = s.Count(char.IsLetter);
        if (letters < 2 || s.Any(c => c > 0x2bf && char.IsLetter(c))) return false;      // already not English
        // a long run of small words with no capital and no punctuation is a word list for code (a language's common words)
        if (s.Count(c => c == ' ') >= 9 && !s.Any(c => char.IsUpper(c) || char.IsPunctuation(c))) return false;
        return s.Contains(' ') || char.IsUpper(s[0]);
    }

    // a long text is judged by its start
    internal static bool IsText(string s) => ReadsAsWords(s.Length > 600 ? s.Substring(0, 600) : s) && !NotText.IsMatch(s);
    // a text with values: words beside the values
    internal static bool HasWords(string template) => Word.IsMatch(template) && !template.Contains("://") && !NotText.IsMatch(template);
}

/// <summary>One code file with its shown texts named by key (<see cref="ClientKeys"/>).</summary>
public sealed class ClientRewriter
{
    /// <summary>The rewritten code; the same string when nothing changed.</summary>
    public readonly string Code;
    /// <summary>The new lines of the file's English.</summary>
    public readonly List<string> Entries = new();
    public readonly List<(int Line, string Text, string Reason)> Left = new();
    public int Plain, Joined, Marked, Compared;

    readonly string _code, _className, _loc;
    readonly Dictionary<string, string> _byTemplate = new(StringComparer.Ordinal);
    readonly HashSet<string> _names = new(StringComparer.Ordinal);
    readonly HashSet<string> _shown;                       // the templates shown in this file
    List<(TextSpan Span, string With)> _edits = new();

    public ClientRewriter(string code, string className, string english) : this(code, className, english, Shown(code, className, english)) { }

    // The texts the file shows are needed before its comparisons are read, so the file is gone through twice.
    static HashSet<string> Shown(string code, string className, string english)
    {
        var shown = new HashSet<string>(StringComparer.Ordinal);
        _ = new ClientRewriter(code, className, english, shown);
        return shown;
    }

    ClientRewriter(string code, string className, string english, HashSet<string> shown)
    {
        _code = code;
        _className = className;
        _shown = shown;
        foreach (var pair in TextGroup.Parse(english, null))
        {
            _names.Add(pair.Key);
            if (pair.Value.Order == null && _byTemplate.TryAdd(pair.Value.Template, pair.Key)) shown.Add(pair.Value.Template);
        }
        SyntaxNode root = CSharpSyntaxTree.ParseText(code).GetRoot();
        bool near = code.Contains("namespace Anomaly.Client.Shared", StringComparison.Ordinal) || code.Contains("using Anomaly.Client.Shared;", StringComparison.Ordinal);
        _loc = near ? "Loc.T" : "Anomaly.Client.Shared.Loc.T";
        Walk(root);
        Code = _edits.Count == 0 ? code : AssignKeys.WithAlias(Apply(new TextSpan(0, code.Length)), ClientKeys.TextsNamespace, className);
    }

    void Walk(SyntaxNode node)
    {
        switch (node)
        {
            case InvocationExpressionSyntax call when IsMark(call): Mark(call); return;
            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression): Literal(literal, literal.Token.ValueText); return;
            case BinaryExpressionSyntax add when add.IsKind(SyntaxKind.AddExpression) && Pieces(add) is { } pieces: Join(add, pieces); return;
            case InterpolatedStringExpressionSyntax text: Join(text, Pieces(text)); return;
        }
        foreach (SyntaxNode child in node.ChildNodes()) Walk(child);
    }

    // I18n.T("English", values...): the text is a template already
    static bool IsMark(InvocationExpressionSyntax call)
        => call.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "T" } m && ClientKeys.Last(m.Expression) == "I18n"
            && call.ArgumentList.Arguments.Count > 0 && call.ArgumentList.Arguments[0].Expression is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression);

    void Mark(InvocationExpressionSyntax call)
    {
        var arguments = call.ArgumentList.Arguments;
        string template = ((LiteralExpressionSyntax)arguments[0].Expression).Token.ValueText;
        string key = Key(template);
        Marked++;
        _edits.Add((call.Span, arguments.Count == 1 ? key + ".Text" : _loc + "(" + key + ", " + string.Join(", ", arguments.Skip(1).Select(a => Emit(a.Expression))) + ")"));
    }

    void Literal(ExpressionSyntax node, string value)
    {
        var (use, reason, whole) = ClientKeys.UseOf(node);
        string template = Escape(value);
        bool text = ClientKeys.IsText(value);
        if (use == ClientKeys.Use.Shown && text)
        {
            if (I18n.T(template) != value) throw new InvalidOperationException($"the text does not survive as a template: {value}");
            _shown.Add(template);
            Plain++;
            _edits.Add((node.Span, Key(template) + ".Text"));
        }
        else if (use == ClientKeys.Use.Compared && _shown.Contains(template))
        {
            Compared++;
            _edits.Add((node.Span, Key(template) + ".Text"));
        }
        else if (use == ClientKeys.Use.Shown)
        {
            if (whole && value.Count(char.IsLetter) > 1) Leave(node, value, "a word in small letters or a name for code");
        }
        else if (text || _shown.Contains(template)) Leave(node, value, _shown.Contains(template) ? reason.Split(':')[0] + ", shown in this file too" : reason);
    }

    // One piece of a joined text: literal text, or a value (its expression; Format holds an interpolation's ",5:0.0").
    readonly record struct Piece(string Text, ExpressionSyntax Value, string Format = "");

    // The pieces of a + b + "c"; null when no piece is known to be text, so that it may be a sum.
    static List<Piece> Pieces(BinaryExpressionSyntax add)
    {
        var operands = new List<ExpressionSyntax>();
        ExpressionSyntax left = add;
        for (; left is BinaryExpressionSyntax b && b.IsKind(SyntaxKind.AddExpression); left = b.Left) operands.Insert(0, b.Right);
        operands.Insert(0, left);
        int first = operands.FindIndex(o => o is InterpolatedStringExpressionSyntax || o.IsKind(SyntaxKind.StringLiteralExpression));
        if (first < 0) return null;
        var pieces = new List<Piece>();
        // what stands before the first text may be a sum of numbers: it stays one value
        if (first > 0) pieces.Add(new Piece(null, first == 1 ? operands[0] : (ExpressionSyntax)operands[first].Parent is BinaryExpressionSyntax p ? p.Left : operands[0]));
        foreach (ExpressionSyntax operand in operands.Skip(first))
        {
            if (operand is InterpolatedStringExpressionSyntax text) pieces.AddRange(Pieces(text));
            else if (operand is LiteralExpressionSyntax l && (l.IsKind(SyntaxKind.StringLiteralExpression) || l.IsKind(SyntaxKind.CharacterLiteralExpression))) pieces.Add(new Piece(l.Token.ValueText, null));
            else pieces.Add(new Piece(null, operand));
        }
        return pieces;
    }

    static List<Piece> Pieces(InterpolatedStringExpressionSyntax text)
        => text.Contents.Select(part => part is InterpolationSyntax hole
            ? new Piece(null, hole.Expression, hole.AlignmentClause?.ToString() + hole.FormatClause)
            // the token's value has its escapes read, but not the doubled braces
            : new Piece(((InterpolatedStringTextSyntax)part).TextToken.ValueText.Replace("{{", "{").Replace("}}", "}"), null)).ToList();

    void Join(ExpressionSyntax node, List<Piece> pieces)
    {
        string template = string.Concat(pieces.Select(p => p.Value != null ? "[]" : Escape(p.Text)));
        if (pieces.TrueForAll(p => p.Value == null))
        {
            Literal(node, string.Concat(pieces.Select(p => p.Text)));
            return;
        }
        var (use, reason, whole) = ClientKeys.UseOf(node);
        bool words = ClientKeys.HasWords(string.Join(' ', pieces.Where(p => p.Value == null).Select(p => p.Text)));
        // a comment between the pieces would be lost
        bool comment = node.DescendantTrivia().Any(t => (t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia))
            && node.Span.Contains(t.Span) && !pieces.Exists(p => p.Value?.Span.Contains(t.Span) == true));
        if (whole && use == ClientKeys.Use.Shown && words && !comment)
        {
            var values = pieces.Where(p => p.Value != null).Select(p => p.Format.Length > 0 ? "$\"{" + Emit(p.Value) + p.Format + "}\"" : Emit(Bare(p.Value)));
            Joined++;
            _edits.Add((node.Span, _loc + "(" + Key(template) + ", " + string.Join(", ", values) + ")"));
            return;
        }
        if (words) Leave(node, template, use == ClientKeys.Use.Shown ? (comment ? "comment inside a joined text" : "joined text, in doubt: " + reason) : use == ClientKeys.Use.Piece ? "piece of a joined text" : reason);
        // the pieces stay; the values among them may hold texts of their own
        foreach (Piece piece in pieces)
            if (piece.Value != null) Walk(piece.Value);
    }

    static ExpressionSyntax Bare(ExpressionSyntax e) => e is ParenthesizedExpressionSyntax p ? p.Expression : e;

    void Leave(SyntaxNode node, string text, string reason) => Left.Add((node.GetLocation().GetLineSpan().StartLinePosition.Line + 1, text, reason));

    // The source of a node with the edits inside it made.
    string Emit(SyntaxNode node)
    {
        var outer = _edits;
        _edits = new();
        Walk(node);
        string source = Apply(node.Span);
        _edits = outer;
        return source;
    }

    string Apply(TextSpan span)
    {
        var sb = new StringBuilder(_code, span.Start, span.Length, span.Length + 256);
        foreach (var (at, with) in _edits.OrderByDescending(e => e.Span.Start))
            sb.Remove(at.Start - span.Start, at.Length).Insert(at.Start - span.Start, with);
        return sb.ToString();
    }

    // A plain text as a Dm.text template
    static string Escape(string text) => text.Replace("\\", "\\\\").Replace("[", "\\[");

    string Key(string template)
    {
        string pattern = Ftl.Pattern(template, out string normal);
        if (!_byTemplate.TryGetValue(normal, out string name))
        {
            name = AssignKeys.Unique(AssignKeys.Slug(template), _names, _className);
            string line = name + " = " + pattern;
            // what is written must read back as the text the code had
            if (!TextGroup.Parse(line + "\n", null).TryGetValue(name, out var back) || back.Template != normal || back.Order != null)
                throw new InvalidOperationException($"the text does not survive its Fluent form:\n  {template}\n  {line}");
            _byTemplate[normal] = name;
            Entries.Add(line);
        }
        return "Tx." + AssignKeys.FieldName(name);
    }
}
