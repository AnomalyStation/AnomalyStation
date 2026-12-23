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
/// form; <c>GENDER($a1)</c>, the gender of what is named, to select by; <c>CAPITALIZE(...)</c>. A number selects
/// by the language's plural rules (<c>{ $a1 -> [one] ... }</c>).
/// </para>
/// </summary>
public sealed class FluentMessages
{
    private readonly string _folder;
    private readonly CultureInfo _culture;
    private readonly Func<string, (string Group, string Name)?> _nameEntry;
    private readonly Dictionary<string, FluentBundle> _groups = new(StringComparer.Ordinal);

    /// <summary>What went wrong while reading or rendering, each problem once: a file's syntax errors, a message's failures.</summary>
    public readonly HashSet<string> Problems = new(StringComparer.Ordinal);

    /// <param name="folder">The language's folder (<c>locale/ru</c>).</param>
    /// <param name="code">The language's code, which chooses the plural rules.</param>
    /// <param name="nameEntry">
    /// Finds the entry of a name by its English text: its value is the name's plain form, its attributes
    /// (<c>.gen</c>, <c>.acc</c>...) the other forms and <c>.gender</c>. Null, or a null answer: the name is shown as it is.
    /// </param>
    public FluentMessages(string folder, string code, Func<string, (string Group, string Name)?> nameEntry)
    {
        _folder = folder;
        _culture = new NamedCulture(code);
        _nameEntry = nameEntry;
    }

    /// <summary>
    /// The message <paramref name="name"/> of <paramref name="group"/> with <paramref name="args"/> as <c>$a1</c>,
    /// <c>$a2</c>...; null when the language has no such message (the caller shows English).
    /// </summary>
    public string Render(string group, string name, IReadOnlyList<LocaleArg> args)
    {
        if (!Has(group, name)) return null;
        var values = new Dictionary<string, IFluentType>(args?.Count ?? 0);
        for (int i = 0; i < (args?.Count ?? 0); i++)
        {
            LocaleArg arg = args[i];
            values["a" + (i + 1).ToString(CultureInfo.InvariantCulture)] =
                arg.Number is double number ? (FluentNumber)number
                : arg.Raw && arg.Gender == null ? (FluentString)(arg.Text ?? "")
                : new NameValue(arg, this);
        }
        return Format(group, name, null, values);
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
            .AddFunction("CASE", Case).AddFunction("GENDER", Gender).AddFunction("CAPITALIZE", Capitalize)
            .Build();
        if (errors is { Count: > 0 }) lock (Problems) Problems.Add(label + ": " + errors[0]);
        return bundle;
    }

    private static IFluentType Case(IList<IFluentType> args, IDictionary<string, IFluentType> named)
    {
        if (args.Count == 0) return (FluentString)"";
        string form = args.Count > 1 ? args[1].AsString() : "";
        return (FluentString)(args[0] is NameValue name ? name.Form(form) : args[0].AsString());
    }

    private static IFluentType Gender(IList<IFluentType> args, IDictionary<string, IFluentType> named)
        => (FluentString)(args.Count > 0 && args[0] is NameValue name ? name.Gender : "other");

    private static IFluentType Capitalize(IList<IFluentType> args, IDictionary<string, IFluentType> named)
        => (FluentString)(args.Count > 0 ? LocaleData.Capitalize(args[0].AsString()) : "");

    // A name as a Fluent value: shown bare it is the name's plain form in the language; the functions read its
    // forms and its gender. A name the language has no entry for is shown as it is, in every form, with the gender
    // the game gave it.
    private sealed class NameValue : IFluentType
    {
        private readonly LocaleArg _arg;
        private readonly FluentMessages _lang;
        private readonly (string Group, string Name)? _entry;

        public NameValue(LocaleArg arg, FluentMessages lang)
        {
            _arg = arg;
            _lang = lang;
            _entry = arg.Raw ? null : arg.Entry ?? lang._nameEntry?.Invoke(arg.Text ?? "");
        }

        private string Read(string attribute) => _entry is var (group, name) ? _lang.Format(group, name, attribute, null) : null;

        public string Gender => Read("gender") ?? _arg.Gender ?? "other";
        // a form is named by its first three letters: "accusative" is .acc
        public string Form(string form) => (form.Length < 3 ? null : Read(form.Substring(0, 3).ToLowerInvariant())) ?? AsString();
        public string AsString() => Read(null) ?? _arg.Text ?? "";
        public IFluentType Copy() => this;
        public bool IsError() => false;
        public bool Matches(IFluentType other, IScope scope) => other.AsString() == AsString();
        public bool Equals(IFluentType other) => other is NameValue name && name.AsString() == AsString();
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
