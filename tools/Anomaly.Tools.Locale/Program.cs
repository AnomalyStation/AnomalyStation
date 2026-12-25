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
/// draft-export  write the keys with no translation as numbered lists for drafting (build/locale/drafts; --size, --out; --only REGEX and --skip REGEX choose the groups;
///               --name NAME names the lists, default messages). --keys FILE lists the keys of that file instead, translated or not,
///               each with the translation it has now
/// draft-apply   put the answered lists (--name) into locale/&lt;code&gt;, marked as machine drafts; --replace: also over a translation that is there
/// words         add the attack verbs, body zones, job titles, say verbs, radio channels, emote texts, mobs' lines and whole texts of the types' data and of ../tgstation/strings that locale/en/misc lacks (after the types are generated anew)
/// pieces        list the messages whose call passes a bare English word as a value, for draft-export --keys (build/locale/pieces.txt);
///               --keyed also takes a value that is a short text with a key of its own (build/locale/pieces-keyed.txt)
/// unkeyed       list the messages the code shows to a player with no key (build/locale/unkeyed.txt); --wrap writes I18n.T around those that can take one, for assign-keys
/// wiki-pages    ask the wiki that --lang names in its guidebook.toml what it calls the guidebook's pages, and write their titles there (uses the network)
/// import-banda   not available until it is rewritten to fill the messages by key (--selftest checks its converter of DM literals)
/// </code>
/// Options: <c>--repo DIR</c> (default: found by walking up from the working folder), <c>--lang CODE</c> (default: all; ru for the drafts).
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0) { Console.Error.WriteLine("usage: Anomaly.Tools.Locale assign-keys [--client]|update|stats|check|draft-export|draft-apply|words|pieces|unkeyed|wiki-pages|import-banda [--repo DIR] [--lang CODE]"); return 2; }
        string repo = Option(args, "--repo") ?? FindRepo();
        string lang = Option(args, "--lang");
        string name = Option(args, "--name") ?? "messages";
        string drafts = Option(args, "--out") ?? Path.Combine(repo, "build", "locale", "drafts");
        switch (args[0])
        {
            case "assign-keys" when args.Contains("--client"): return ClientKeys.Run(repo);
            case "assign-keys": return AssignKeys.Run(repo, args.Contains("--list"));
            case "update": return Messages.Update(repo, lang, Option(args, "--since") ?? "HEAD");
            case "draft-export": return Messages.DraftExport(repo, lang ?? "ru", drafts, name, int.Parse(Option(args, "--size") ?? "500"), Option(args, "--only"), Option(args, "--skip"), Option(args, "--keys"));
            case "draft-apply": return Messages.DraftApply(repo, lang ?? "ru", drafts, name, args.Contains("--replace"));
            case "words": return Words.Collect(repo);
            case "pieces": return Words.Pieces(repo, Path.Combine(repo, "build", "locale", args.Contains("--keyed") ? "pieces-keyed.txt" : "pieces.txt"), args.Contains("--keyed"));
            case "unkeyed": return Unkeyed.Run(repo, args.Contains("--wrap"));
            case "wiki-pages": return WikiPages.Run(repo, lang ?? "ru");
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
