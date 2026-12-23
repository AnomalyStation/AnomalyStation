using System.IO;
using System.Linq;
using Anomaly.Core.Locale;

namespace Anomaly.Tools.Locale;

/// <summary>
/// The localization tool (docs/ai/specs/localization.md).
/// <code>
/// assign-keys   give every I18n.T("English", ...) of the translated code a key: the text goes to locale/en, the call names the key (--list: the calls left without one)
/// extract   write the English template of the interface (godot/assets/locale/templates/ui.pot) from the code; the game's texts are keys with their English in locale/en
/// update    bring every language's ui.po up to the template: new keys added empty, gone keys dropped; and its
///           messages up to locale/en: gone keys move to _obsolete, those whose English changed since --since REF
///           (default HEAD) are marked "needs review"
/// stats     how much of each language is human text, machine draft and untranslated (--machine lists the .po drafts)
/// check     find broken translations (argument numbers, HTML tags) and broken English message files
/// draft-export --file NAME.po   write the untranslated keys as numbered lists for drafting (build/locale/drafts)
/// draft-apply  --file NAME.po   put drafted lists into the file, marked as machine drafts
/// draft-export / draft-apply --file messages   the same for the messages by key, into locale/&lt;code&gt; (--size, --out)
/// import-banda   not available until it is rewritten to fill the messages by key (--selftest checks its converter of DM literals)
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
            case "draft-export": return Catalogs.DraftExport(Path.Combine(locale, lang ?? "ru", Option(args, "--file")), Option(args, "--out") ?? Path.Combine(repo, "build", "locale", "drafts"), int.Parse(Option(args, "--size") ?? "500"));
            case "draft-apply": return Catalogs.DraftApply(Path.Combine(locale, lang ?? "ru", Option(args, "--file")), Option(args, "--out") ?? Path.Combine(repo, "build", "locale", "drafts"));
            case "stats": return Math.Max(Catalogs.Stats(locale, lang, args.Contains("--machine")), Messages.Stats(repo, lang));
            case "check": return Math.Max(Catalogs.Check(locale, lang), Messages.Check(repo, lang));
            case "import-banda":
                if (args.Contains("--selftest")) { DmLiterals.SelfTest(); return 0; }
                Console.Error.WriteLine("import-banda waits to be rewritten for texts by key (locale/ru): it still fills the files that were keyed by the English text, which are gone. Nothing was changed.");
                return 2;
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
        Extract.KeySet keys = UiStrings.Collect(repo);
        keys.ToPot().Save(Path.Combine(templates, "ui.pot"));
        Console.WriteLine($"ui.pot: {keys.Keys.Count} keys, {keys.Keys.Sum(k => k.Id.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length)} words");
        return 0;
    }
}
