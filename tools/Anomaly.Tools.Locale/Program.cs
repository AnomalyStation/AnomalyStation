using System.IO;
using System.Linq;

namespace Anomaly.Tools.Locale;

/// <summary>
/// The localization tool (docs/ai/specs/localization.md).
/// <code>
/// assign-keys   give every I18n.T("English", ...) of the translated code a key: the text goes to locale/en, the call names the key (--list: the calls left without one)
///               --client: the same for the texts the client's own code shows (locale/en/client); what is left is listed
///               in build/locale/client-left.txt
/// update    bring every translation up to locale/en: gone keys move to _obsolete, those whose English changed since
///           --since REF (default HEAD) are marked "needs review". It makes no files: a new language starts with
///           draft-export, or with files written by hand
/// stats     how much of each language is human text, machine draft and missing
/// check     find broken translations (arguments, HTML tags, forms of names) and broken English files
/// draft-export  write the keys with no translation as numbered lists for drafting (build/locale/drafts; --size, --out; --only REGEX and --skip REGEX choose the groups)
/// draft-apply   put the answered lists into locale/&lt;code&gt;, marked as machine drafts
/// import-banda   not available until it is rewritten to fill the messages by key (--selftest checks its converter of DM literals)
/// </code>
/// Options: <c>--repo DIR</c> (default: found by walking up from the working folder), <c>--lang CODE</c> (default: all; ru for the drafts).
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0) { Console.Error.WriteLine("usage: Anomaly.Tools.Locale assign-keys [--client]|update|stats|check|draft-export|draft-apply|import-banda [--repo DIR] [--lang CODE]"); return 2; }
        string repo = Option(args, "--repo") ?? FindRepo();
        string lang = Option(args, "--lang");
        string drafts = Option(args, "--out") ?? Path.Combine(repo, "build", "locale", "drafts");
        switch (args[0])
        {
            case "assign-keys" when args.Contains("--client"): return ClientKeys.Run(repo);
            case "assign-keys": return AssignKeys.Run(repo, args.Contains("--list"));
            case "update": return Messages.Update(repo, lang, Option(args, "--since") ?? "HEAD");
            case "draft-export": return Messages.DraftExport(repo, lang ?? "ru", drafts, int.Parse(Option(args, "--size") ?? "500"), Option(args, "--only"), Option(args, "--skip"));
            case "draft-apply": return Messages.DraftApply(repo, lang ?? "ru", drafts);
            case "stats": return Messages.Stats(repo, lang);
            case "check": return Messages.Check(repo, lang);
            case "import-banda":
                if (args.Contains("--selftest")) { DmLiterals.SelfTest(); return 0; }
                Console.Error.WriteLine("import-banda waits to be rewritten for texts by key (locale/ru). Nothing was changed.");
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
}
