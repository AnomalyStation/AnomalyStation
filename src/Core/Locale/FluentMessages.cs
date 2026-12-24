using System.Globalization;
using System.IO;
using Linguini.Bundle;
using Linguini.Bundle.Builder;
using Linguini.Bundle.Errors;
using Linguini.Shared.Types.Bundle;

namespace Anomaly.Core.Locale;

/// <summary>
/// A language's game messages (docs/ai/specs/localization.md 3.5): the Fluent files of <c>locale/&lt;code&gt;</c>,
/// one per group of keys, read through Linguini. A message's name is unique only inside its group, so each group is
/// a bundle of its own, made when one of its messages is first asked for.
/// <para>
/// A translation may use Fluent's selectors and these functions: <c>CASE($a1, "acc")</c>, the name in a grammatical
/// form; <c>GENDER($a1)</c>, the gender of what is named, to select by; <c>WORD($a1)</c>, a word of the game's English
/// in the language; <c>CAPITALIZE(...)</c>. A number selects by the language's plural rules
/// (<c>{ $a1 -> [one] ... }</c>).
/// </para>
/// <para>
/// Code puts sentences together from small English words too ("he", "left arm", "slashes"). Such an argument is
/// plain text, no different from what a player wrote, so it is shown as it is; only the three functions look it up
/// among the word groups (<see cref="IsWords"/>), where the translation says that the argument is a word.
/// </para>
/// </summary>
public sealed class FluentMessages
{
    private readonly string _folder;
    private readonly CultureInfo _culture;
    private readonly Func<string, (string Group, string Name)?> _nameEntry;
    private readonly Func<string, bool, (string Group, string Name)?> _wordEntry;
    private readonly Dictionary<string, FluentBundle> _groups = new(StringComparer.Ordinal);

    /// <summary>What went wrong while reading or rendering, each problem once: a file's syntax errors, a message's failures.</summary>
    public readonly HashSet<string> Problems = new(StringComparer.Ordinal);

    /// <param name="folder">The language's folder (<c>locale/ru</c>).</param>
    /// <param name="code">The language's code, which chooses the plural rules.</param>
    /// <param name="nameEntry">
    /// Finds the entry of a name by its English text: its value is the name's plain form, its attributes
    /// (<c>.gen</c>, <c>.acc</c>...) the other forms and <c>.gender</c>. Null, or a null answer: the name is shown as it is.
    /// </param>
    /// <param name="wordEntry">
    /// Finds the entry of a word (<see cref="IsWords"/>) by exactly its English text, as <paramref name="nameEntry"/> does a name's. Its second
    /// argument is true when the translation asks for a form or a gender: English has words that are a noun and a verb ("cut").
    /// </param>
    public FluentMessages(string folder, string code, Func<string, (string Group, string Name)?> nameEntry, Func<string, bool, (string Group, string Name)?> wordEntry = null)
    {
        _folder = folder;
        _culture = new NamedCulture(code);
        _nameEntry = nameEntry;
        _wordEntry = wordEntry;
    }

    /// <summary>
    /// True for a group of words that code passes into sentences: pronouns, body zones, attack verbs, job titles, say verbs, radio channels, phrases of the types' data. Their entries are
    /// like a name's, and are found by a translation's functions only, never as the translation of a whole text.
    /// </summary>
    public static bool IsWords(string group) => group is "misc/pronouns" or "misc/zones" or "misc/verbs" or "misc/jobs" or "misc/says" or "misc/channels" or "misc/phrases" or "misc/things" or "misc/tastes";

    /// <summary>
    /// The message <paramref name="name"/> of <paramref name="group"/> with <paramref name="args"/> as <c>$a1</c>,
    /// <c>$a2</c>...; null when the language has no such message (the caller shows English).
    /// </summary>
    public string Render(string group, string name, IReadOnlyList<LocaleArg> args)
    {
        return Has(group, name) ? Format(group, name, null, Values(args)) : null;
    }

    private Dictionary<string, IFluentType> Values(IReadOnlyList<LocaleArg> args)
    {
        var values = new Dictionary<string, IFluentType>(args?.Count ?? 0);
        for (int i = 0; i < (args?.Count ?? 0); i++)
        {
            LocaleArg arg = args[i];
            values["a" + (i + 1).ToString(CultureInfo.InvariantCulture)] =
                arg.Number is double number ? (FluentNumber)number
                : new NameValue(arg, this);
        }
        return values;
    }

    /// <summary>True when the language has the message <paramref name="name"/> of <paramref name="group"/>.</summary>
    public bool Has(string group, string name) => BundleOf(group)?.HasMessage(name) == true;

    private FluentBundle BundleOf(string group)
    {
        lock (_groups)
        {
            if (!_groups.TryGetValue(group, out FluentBundle bundle)) _groups[group] = bundle = Load(group);
            return bundle;
        }
    }

    // A message of the language, or one of its attributes; null when there is none.
    private string Format(string group, string name, string attribute, Dictionary<string, IFluentType> values)
    {
        FluentBundle bundle = BundleOf(group);
        if (bundle == null || (attribute != null && !bundle.HasAttrMessage(name + "." + attribute))) return null;
        bool ok;
        string text;
        IList<FluentError> errors;
        lock (bundle) ok = bundle.TryGetMessage(name, attribute, values, out errors, out text);
        if (errors is { Count: > 0 }) lock (Problems) Problems.Add(group + "/" + name + ": " + errors[0]);
        return ok ? text : null;
    }

    private FluentBundle Load(string group)
    {
        string file = Path.Combine(_folder, group.Replace('/', Path.DirectorySeparatorChar) + ".ftl");
        return File.Exists(file) ? Bundle(File.ReadAllText(file), group) : null;
    }

    /// <summary>A bundle of one Fluent text with the language's functions; its syntax errors go to <see cref="Problems"/>.</summary>
    public FluentBundle Bundle(string ftl, string label)
    {
        var (bundle, errors) = LinguiniBuilder.Builder().CultureInfo(_culture).AddResource(ftl).SetUseIsolating(false)
            .AddFunction("CASE", Case).AddFunction("GENDER", Gender).AddFunction("WORD", Word).AddFunction("CAPITALIZE", Capitalize)
            .Build();
        if (errors is { Count: > 0 }) lock (Problems) Problems.Add(label + ": " + errors[0]);
        return bundle;
    }

    private static IFluentType Case(IList<IFluentType> args, IDictionary<string, IFluentType> named)
    {
        if (args.Count == 0) return (FluentString)"";
        string form = args.Count > 1 ? args[1].AsString() : "";
        return (FluentString)(args[0] is NameValue name ? name.Case(form) : args[0].AsString());
    }

    private static IFluentType Gender(IList<IFluentType> args, IDictionary<string, IFluentType> named)
        => (FluentString)(args.Count > 0 && args[0] is NameValue name ? name.Gender : "other");

    private static IFluentType Word(IList<IFluentType> args, IDictionary<string, IFluentType> named)
        => (FluentString)(args.Count == 0 ? "" : args[0] is NameValue name ? name.Word : args[0].AsString());

    private static IFluentType Capitalize(IList<IFluentType> args, IDictionary<string, IFluentType> named)
        => (FluentString)(args.Count > 0 ? LocaleData.Capitalize(args[0].AsString()) : "");

    // A text argument as a Fluent value. A name shown bare is its plain form in the language; the functions read its
    // forms and its gender. A name the language has no entry for is shown as it is, in every form, with the gender
    // the game gave it. A raw text is shown bare as it is; the functions look it up as a word. For Linguini it is a
    // string, the only text a selector compares with its variants: the English one, whatever is shown.
    private sealed record NameValue : FluentString, IFluentType
    {
        private readonly LocaleArg _arg;
        private readonly FluentMessages _lang;
        private readonly (string Group, string Name)? _entry;

        public NameValue(LocaleArg arg, FluentMessages lang) : base((arg.English ?? arg.Text ?? "").AsSpan())
        {
            _arg = arg;
            _lang = lang;
            _entry = arg.Raw ? null : arg.Entry ?? lang._nameEntry?.Invoke(arg.Text ?? "");
        }

        private string Read((string Group, string Name)? entry, string attribute)
            => entry is var (group, name) ? _lang.Format(group, name, attribute, entry == _arg.Entry && _arg.EntryArgs != null ? _lang.Values(_arg.EntryArgs) : null) : null;

        // What the functions read: a name's own entry, else that of the word the English text is, else that of the
        // text's own key. tg capitalizes words in code, so "He" is the word "he" with a capital.
        private ((string Group, string Name)? Entry, bool Capital) Known(bool noun)
        {
            if (_arg.Verbatim) return (null, false);
            string english = (_arg.English ?? _arg.Text)?.TrimEnd(); // code picks a word with the space after it ("inner ")
            if (_entry != null || !(_arg.Raw || _arg.English != null) || string.IsNullOrEmpty(english)) return (_entry, false);
            if (_lang._wordEntry?.Invoke(english, noun) is { } word) return (word, false);
            return char.IsUpper(english[0]) && _lang._wordEntry?.Invoke(char.ToLowerInvariant(english[0]) + english.Substring(1), noun) is { } lower
                ? (lower, true) : (_arg.Entry, false);
        }

        private string Form(string attribute, bool orPlain)
        {
            var (entry, capital) = Known(noun: attribute != null);
            string text = Read(entry, attribute) ?? (orPlain ? Read(entry, null) : null);
            if (string.IsNullOrEmpty(text)) return text ?? AsString();
            string english = _arg.English ?? _arg.Text ?? "";
            string space = entry == _arg.Entry ? "" : english.Substring(english.TrimEnd().Length);
            // a plant's name or a job, which its entry has with a capital, in small letters
            if (entry is ("misc/things" or "misc/jobs", _) && !Array.Exists(english.ToCharArray(), char.IsUpper)) return char.ToLowerInvariant(text[0]) + text.Substring(1) + space;
            return (capital ? LocaleData.Capitalize(text) : text) + space;
        }

        public string Gender => Read(Known(noun: true).Entry, "gender") ?? _arg.Gender ?? "other";
        // a phrase the code joined from words ("ineffectively" and a verb) has no entry as a whole: it is said word by word
        public string Word => _arg.Raw && !_arg.Verbatim && Known(noun: false).Entry == null && (_arg.English ?? _arg.Text) is { } phrase && phrase.Contains(' ')
            ? string.Join(' ', Array.ConvertAll(phrase.Split(' '), part => new NameValue(new LocaleArg(part) { Raw = true }, _lang).Word))
            : Form(null, false);
        // a form is named by its first three letters: "accusative" is .acc
        public string Case(string form) => Form(form.Length < 3 ? null : form.Substring(0, 3).ToLowerInvariant(), true);
        public string AsString() => Read(_entry, null) ?? _arg.Text ?? "";
        public new IFluentType Copy() => this;
        // equal to a variant's plain string of the same text
        protected override Type EqualityContract => typeof(FluentString);
    }

    // Linguini finds a language's plural rules by the culture's two-letter name. A culture that only answers the
    // language's code gives it its own rule table where the runtime has no culture data (InvariantGlobalization,
    // an exported client), so the rules never depend on the system.
    private sealed class NamedCulture : CultureInfo
    {
        private readonly string _code;
        public NamedCulture(string code) : base("") { _code = code; }
        public override string Name => _code;
        public override string TwoLetterISOLanguageName => _code;
    }
}
