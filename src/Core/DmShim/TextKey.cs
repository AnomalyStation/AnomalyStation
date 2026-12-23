using System.IO;
using System.Reflection;
using System.Text;
using Linguini.Syntax.Ast;
using Linguini.Syntax.Parser;

namespace Anomaly.Core.DmShim;

/// <summary>
/// One text of the game by its key (docs/ai/specs/localization.md 3.1). Code names a text by a key; the English
/// behind it is read from <c>locale/en</c> like any other language's text, so it changes without a rebuild. The keys
/// are the fields of the classes a source generator makes from the <c>en</c> files (<c>Texts.&lt;group&gt;</c>): a
/// key with no English text does not compile.
/// </summary>
public sealed class TextKey
{
    /// <summary>The group and the name: <c>game/objects/items/tools/crowbar/you-start-prying</c>. Never changes once given.</summary>
    public readonly string Id;

    /// <summary>What names the key on the wire: <see cref="HashOf"/> of <see cref="Id"/>.</summary>
    public readonly ulong Hash;

    /// <summary>The English text as a <c>Dm.text</c> template: <c>[]</c> for each argument, tg's text macros kept.</summary>
    public readonly string Template;

    // Which of the call's arguments each [] of the template takes, when the English text does not use them in the
    // order the code passes them; null when it does.
    private readonly int[] _order;

    // The text with no arguments: the same every time.
    private string _plain;
    // whether code has asked for that text: from then on the string is known by its key (I18n.OfString)
    private bool _noted;

    internal TextKey(string id, string template, int[] order)
    {
        Id = id;
        Hash = HashOf(id);
        Template = template;
        _order = order;
    }

    /// <summary>FNV-1a, 64 bits, over the id's UTF-16 units, low byte first.</summary>
    public static ulong HashOf(string id)
    {
        ulong hash = 14695981039346656037UL;
        foreach (char c in id ?? "")
        {
            hash = (hash ^ (byte)c) * 1099511628211UL;
            hash = (hash ^ (byte)(c >> 8)) * 1099511628211UL;
        }
        return hash;
    }

    /// <summary>The English text with <paramref name="args"/>, exactly as <c>Dm.text</c> renders the template.</summary>
    internal string Render(object[] args)
    {
        if (args is { Length: 0 })
        {
            if (_noted) return _plain;
            I18n.NoteKeyText(this, Plain);
            _noted = true;
            return _plain;
        }
        if (_order != null)
        {
            args ??= Dm.OneNull();
            var ordered = new object[_order.Length];
            for (int i = 0; i < ordered.Length; i++) ordered[i] = _order[i] < args.Length ? args[_order[i]] : null;
            args = ordered;
        }
        return DmTextRender.Template(Template, args);
    }

    /// <summary>The English text of a key that takes no arguments, rendered once (a type's name or description).</summary>
    public string Text => Render([]);

    /// <summary>
    /// The English text as a player sees it, without the marks of <c>\improper</c> and <c>\proper</c>; null for a text
    /// that takes arguments.
    /// </summary>
    public string Shown => Template.Replace("\\[", "").Contains('[') ? null : DmTextRender.StripMarkers(Plain);

    private string Plain => _plain ??= Template.IndexOf('[') < 0 && Template.IndexOf('\\') < 0 ? Template : DmTextRender.Template(Template, []);

    /// <summary>
    /// Every key of the given generated classes (<c>TextKeyClasses.All</c> lists an assembly's), by <see cref="Hash"/>:
    /// what a client needs to find the text a server named. Reads every group's file, so a caller keeps the result.
    /// </summary>
    public static Dictionary<ulong, TextKey> All(IEnumerable<Type> groups)
    {
        var all = new Dictionary<ulong, TextKey>();
        foreach (Type type in groups)
        {
            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                if (field.FieldType == typeof(TextKey) && field.GetValue(null) is TextKey key) all[key.Hash] = key;
        }
        return all;
    }

    public override string ToString() => Id;
}

/// <summary>
/// The English texts of one group: one file of <c>locale/en</c>, named as the code file whose texts it holds. The
/// file beside the program wins (or the one of a development checkout, up the folder tree); the copy built into the
/// assembly is used when there is none, so a missing folder breaks neither a test run nor a server.
/// </summary>
public sealed class TextGroup
{
    private readonly string _name;
    private readonly Dictionary<string, (string Template, int[] Order)> _texts;
    private readonly Assembly _assembly;
    private Dictionary<string, (string Template, int[] Order)> _builtIn;

    private TextGroup(string name, Dictionary<string, (string, int[])> texts, Assembly assembly)
    {
        _name = name; _texts = texts; _assembly = assembly;
    }

    // locale/en beside the program, else in the checkout the program was built in; null when there is neither.
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        string beside = Path.Combine(AppContext.BaseDirectory, "locale", "en");
        if (Directory.Exists(beside)) return beside;
        for (DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            string here = Path.Combine(dir.FullName, "locale", "en");
            if (Directory.Exists(here) && File.Exists(Path.Combine(dir.FullName, "AnomalyStation.sln"))) return here;
        }
        return null;
    }

    /// <summary>The group <paramref name="name"/> (<c>game/objects/items/tools/crowbar</c>) of <paramref name="assembly"/>'s code.</summary>
    public static TextGroup Load(string name, Assembly assembly)
    {
        string file = Root == null ? null : Path.Combine(Root, name.Replace('/', Path.DirectorySeparatorChar) + ".ftl");
        return new TextGroup(name, file != null && File.Exists(file) ? Parse(File.ReadAllText(file), null) : null, assembly);
    }

    /// <summary>The key <paramref name="name"/> of this group. A key with no text anywhere shows its id.</summary>
    public TextKey Key(string name)
    {
        string id = _name + "/" + name;
        if (_texts != null && _texts.TryGetValue(name, out var text)) return new TextKey(id, text.Template, text.Order);
        _builtIn ??= BuiltIn();
        if (_builtIn.TryGetValue(name, out text)) return new TextKey(id, text.Template, text.Order);
        Console.Error.WriteLine($"text key {id} has no English text in locale/en");
        return new TextKey(id, id, null);
    }

    private Dictionary<string, (string, int[])> BuiltIn()
    {
        using Stream stream = _assembly?.GetManifestResourceStream("locale/en/" + _name + ".ftl");
        if (stream == null) return new Dictionary<string, (string, int[])>();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return Parse(reader.ReadToEnd(), null);
    }

    /// <summary>
    /// The English texts of a Fluent file, each as a <c>Dm.text</c> template with the order of its arguments (null:
    /// the order given). An English text is plain text with <c>{ $a1 }</c>, <c>{ $a2 }</c>... for the arguments and
    /// quoted text (<c>{" "}</c>) for what Fluent would trim; an entry with anything else (a selector, a function, a
    /// reference) is left out and named in <paramref name="problems"/>.
    /// </summary>
    public static Dictionary<string, (string Template, int[] Order)> Parse(string ftl, List<string> problems)
    {
        var texts = new Dictionary<string, (string, int[])>(StringComparer.Ordinal);
        Resource resource = LinguiniParser.FromFragment(ftl).Parse();
        foreach (var error in resource.Errors) problems?.Add($"line {error.Row}: {error.Message}");
        var sb = new StringBuilder();
        var order = new List<int>();
        foreach (IEntry entry in resource.Entries)
        {
            if (entry is not AstMessage message) continue;
            string id = message.GetId();
            if (message.Value == null) { problems?.Add(id + ": no text"); continue; }
            sb.Clear();
            order.Clear();
            bool good = true;
            foreach (IPatternElement element in message.Value.Elements)
            {
                if (element is TextLiteral text) sb.Append(text.Value.Span);
                else if (element is Placeable { Expression: TextLiteral quoted }) Unescape(sb, quoted.Value.Span);
                else if (element is Placeable { Expression: VariableReference variable } && ArgumentNumber(variable.Id.Name.Span) is int number)
                {
                    sb.Append("[]");
                    order.Add(number - 1);
                }
                else good = false;
            }
            if (!good) { problems?.Add(id + ": an English text takes only { $a1 }, { $a2 }... and quoted text"); continue; }
            bool natural = true;
            for (int i = 0; i < order.Count; i++) natural &= order[i] == i;
            if (!texts.TryAdd(id, (sb.ToString(), natural ? null : order.ToArray()))) problems?.Add(id + ": given twice");
        }
        return texts;
    }

    // "a12" is 12; anything else is not an argument of ours
    private static int? ArgumentNumber(ReadOnlySpan<char> name)
        => name.Length > 1 && name[0] == 'a' && int.TryParse(name.Slice(1), System.Globalization.NumberStyles.None, null, out int n) && n > 0 ? n : null;

    // A Fluent string literal's escapes: \\ \" \uHHHH \UHHHHHH
    private static void Unescape(StringBuilder sb, ReadOnlySpan<char> s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] != '\\' || i + 1 >= s.Length) { sb.Append(s[i]); continue; }
            char e = s[++i];
            int digits = e == 'u' ? 4 : e == 'U' ? 6 : 0;
            if (digits > 0 && i + digits < s.Length && int.TryParse(s.Slice(i + 1, digits), System.Globalization.NumberStyles.HexNumber, null, out int code))
            {
                sb.Append(char.ConvertFromUtf32(code));
                i += digits;
            }
            else sb.Append(e);
        }
    }
}
