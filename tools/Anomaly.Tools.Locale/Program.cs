using System.IO;
using System.Linq;
using Anomaly.Core.Locale;

namespace Anomaly.Tools.Locale;

/// <summary>
/// The localization tool (docs/ai/specs/localization.md).
/// <code>
/// assign-keys   give every I18n.T("English", ...) of the translated code a key: the text goes to locale/en, the call names the key (--list: the calls left without one)
/// extract   write the English templates of names, descriptions and the interface (godot/assets/locale/templates/*.pot) from the code; the messages are keys with their English in locale/en
/// update    bring every language's .po files up to the templates: new keys added empty, gone keys dropped; and its
///           messages up to locale/en: gone keys move to _obsolete, those whose English changed since --since REF
///           (default HEAD) are marked "needs review"
/// stats     how much of each language is human text, machine draft and untranslated (--machine lists the .po drafts)
/// check     find broken translations (argument numbers, HTML tags) and broken English message files
/// draft-export --file NAME.po   write the untranslated keys as numbered lists for drafting (build/locale/drafts)
/// draft-apply  --file NAME.po   put drafted lists into the file, marked as machine drafts
/// draft-export / draft-apply --file messages   the same for the messages by key, into locale/&lt;code&gt; (--size, --out)
/// (--file names drafts the names that have no forms: a draft line lists the forms of --forms and the gender, separated by |)
/// import-banda   fill the Russian files from BandaStation (--banda DIR, --tg DIR; --selftest checks the converter)
/// </code>
/// Options: <c>--repo DIR</c> (default: found by walking up from the working folder), <c>--lang CODE</c> (default: all).
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0) { Console.Error.WriteLine("usage: Anomaly.Tools.Locale extract|update|stats|check|import-banda [--repo DIR] [--lang CODE]"); return 2; }
        string repo = Option(args, "--repo") ?? FindRepo();
        string lang = Option(args, "--lang");
        string locale = Path.Combine(repo, "godot", "assets", "locale");
        switch (args[0])
        {
            case "assign-keys": return AssignKeys.Run(repo, args.Contains("--list"));
            case "extract": return DoExtract(repo, locale);
            case "update": return Math.Max(Catalogs.Update(locale, lang), Messages.Update(repo, lang, Option(args, "--since") ?? "HEAD"));
            case "draft-export" when Option(args, "--file") == "messages":
                return Messages.DraftExport(repo, lang ?? "ru", Option(args, "--out") ?? Path.Combine(repo, "build", "locale", "drafts"), int.Parse(Option(args, "--size") ?? "500"));
            case "draft-apply" when Option(args, "--file") == "messages":
                return Messages.DraftApply(repo, lang ?? "ru", Option(args, "--out") ?? Path.Combine(repo, "build", "locale", "drafts"));
            case "draft-export" when Option(args, "--file") == "names":
                return Catalogs.DraftExportNames(locale, lang ?? "ru", Option(args, "--out") ?? Path.Combine(repo, "build", "locale", "drafts"), int.Parse(Option(args, "--size") ?? "500"));
            case "draft-apply" when Option(args, "--file") == "names":
                return Catalogs.DraftApplyNames(locale, lang ?? "ru", Option(args, "--out") ?? Path.Combine(repo, "build", "locale", "drafts"),
                    (Option(args, "--forms") ?? "nominative,genitive,dative,accusative,instrumental,prepositional").Split(','));
            case "draft-export": return Catalogs.DraftExport(Path.Combine(locale, lang ?? "ru", Option(args, "--file")), Option(args, "--out") ?? Path.Combine(repo, "build", "locale", "drafts"), int.Parse(Option(args, "--size") ?? "500"));
            case "draft-apply": return Catalogs.DraftApply(Path.Combine(locale, lang ?? "ru", Option(args, "--file")), Option(args, "--out") ?? Path.Combine(repo, "build", "locale", "drafts"));
            case "stats": return Math.Max(Catalogs.Stats(locale, lang, args.Contains("--machine")), Messages.Stats(repo, lang));
            case "check": return Math.Max(Catalogs.Check(locale, lang), Messages.Check(repo, lang));
            case "import-banda":
                if (args.Contains("--selftest")) { DmLiterals.SelfTest(); return 0; }
                return BandaImport.Run(repo, locale, Option(args, "--banda") ?? Path.Combine(repo, "..", "BandaStation"), Option(args, "--tg") ?? Path.Combine(repo, "..", "tgstation"));
            default: Console.Error.WriteLine("unknown command " + args[0]); return 2;
        }
    }

    public static string Option(string[] args, string name)
    {
        int at = Array.IndexOf(args, name);
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
    }

    public static string FindRepo()
    {
        for (string dir = Directory.GetCurrentDirectory(); dir != null; dir = Path.GetDirectoryName(dir))
            if (File.Exists(Path.Combine(dir, "AnomalyStation.sln"))) return dir;
        throw new InvalidOperationException("AnomalyStation.sln not found above the working folder; pass --repo");
    }

    static int DoExtract(string repo, string locale)
    {
        string templates = Path.Combine(locale, "templates");
        Directory.CreateDirectory(templates);
        var (names, descriptions) = Extract.TypeDefaults(repo);
        Extract.KeySet ui = UiStrings.Collect(repo);
        Write(templates, "names.pot", names);
        Write(templates, "descriptions.pot", descriptions);
        Write(templates, "ui.pot", ui);
        return 0;
    }

    static void Write(string folder, string name, Extract.KeySet keys)
    {
        keys.ToPot().Save(Path.Combine(folder, name));
        Console.WriteLine($"{name}: {keys.Keys.Count} keys, {keys.Keys.Sum(k => k.Id.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length)} words");
    }
}
