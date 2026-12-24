// Translated from tgstation (snapshot 1d99bd7f): code/__HELPERS/_string_lists.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.__HELPERS__string_lists;

namespace Anomaly.Core.Tg;

// The four function-like #defines of this file are defined outside __DEFINES and never #undef'd: GlobalProcs members
// (rules 11.1), each argument evaluated once.

public static partial class GlobalProcs
{
    // tg: code/__HELPERS/_string_lists.dm:1  #define pick_list(FILE, KEY) (pick(strings(FILE, KEY)))
    public static object pick_list(object FILE, object KEY)
    {
        return strings_line(pick(strings(FILE, KEY)));
    }

    // tg: code/__HELPERS/_string_lists.dm:2  #define pick_list_weighted(FILE, KEY) (pick_weight(strings(FILE, KEY)))
    public static object pick_list_weighted(object FILE, object KEY)
    {
        return pick_weight(strings(FILE, KEY) as DmList);
    }

    // tg: code/__HELPERS/_string_lists.dm:3  #define pick_list_replacements(FILE, KEY) (strings_replacement(FILE, KEY))
    public static object pick_list_replacements(object FILE, object KEY)
    {
        return strings_replacement(FILE, KEY);
    }

    // tg: code/__HELPERS/_string_lists.dm:4  #define json_load(FILE) (json_decode(file2text(FILE)))
    public static object json_load(object FILE)
    {
        return json_decode(file2text(FILE));
    }
}

public partial class datum_controller_global_vars
{
    // tg: code/__HELPERS/_string_lists.dm:6  GLOBAL_LIST(string_cache)
    public DmList string_cache;

    // tg: code/__HELPERS/_string_lists.dm:6  (GLOBAL_UNMANAGED(string_cache), __DEFINES/__globals.dm:11)
    public virtual void InitGlobalstring_cache()
    {
        return;
    }

    // tg: code/__HELPERS/_string_lists.dm:7  GLOBAL_VAR(string_filename_current_key)
    public object string_filename_current_key;

    // tg: code/__HELPERS/_string_lists.dm:7  (GLOBAL_UNMANAGED(string_filename_current_key), __DEFINES/__globals.dm:11)
    public virtual void InitGlobalstring_filename_current_key()
    {
        return;
    }
}

public static partial class GlobalProcs
{
    // tg: code/__HELPERS/_string_lists.dm:10
    public static object strings_replacement(object filepath = null, object key = null)
    {
        filepath = sanitize_filepath(filepath);
        load_strings_file(filepath);

        if (Dm.@in(filepath, GLOB.string_cache) && Dm.@in(key, GLOB.string_cache[filepath]))
        {
            // the words picked for the line are the values of its text (strings_line)
            return strings_line(pick(((DmList)GLOB.string_cache[filepath])[key]), "@pick\\((\\D+?)\\)", match => strings_subkey_lookup(match.Value, match.Groups[1].Value));
        }
        else
            throw Dm.CRASH(Dm.text("strings list not found: []/[], index=[]", STRING_DIRECTORY, filepath, key), "code/__HELPERS/_string_lists.dm", 20);
    }

    /// <summary>
    /// <paramref name="line"/>, a line of the strings folder, with each match of <paramref name="marks"/> replaced by what
    /// <paramref name="value"/> gives for it. A line that has an entry (<c>misc/speech</c>, <c>misc/strings</c>) is known by its key with
    /// those values for as long as something keeps it, so a client can show it in its language.
    /// </summary>
    public static object strings_line(object line, string marks = null, Func<System.Text.RegularExpressions.Match, object> value = null)
    {
        if (line is not string source)
            return line;
        if (marks == null)
            return mob_line__keys.TryGetValue(source.Replace("[", "\\["), out TextKey whole) && whole.Shown == source ? whole.Text : line;
        List<object> values = [];
        string said = System.Text.RegularExpressions.Regex.Replace(source, marks, match =>
        {
            values.Add(value(match));
            return Dm.str(values[^1]);
        });
        string template = System.Text.RegularExpressions.Regex.Replace(source.Replace("[", "\\["), marks, "[]");
        if (!mob_line__keys.TryGetValue(template, out TextKey key))
            return said;
        string known = I18n.Kept(key, values.ToArray());
        return known == said ? known : said;
    }

    /// <summary>
    /// The pieces one after another with <paramref name="separator"/> between them, as a text of the game that is kept with the pieces as its
    /// values: a client translates each piece, by its record or by its English, also the parts between the tags of one. For a text that is
    /// put together over several statements (a report, a printed form); what a player wrote goes in as <see cref="I18n.Verbatim"/>.
    /// </summary>
    public static string text_of_pieces(string separator, params object[] pieces)
    {
        if (pieces is [DmList list])
        {
            List<object> listed = [];
            foreach (object piece in Dm.each(list))
                listed.Add(piece);
            pieces = [.. listed];
        }
        const int most = 16; // values of the text "joined"; more pieces than that are a text of texts
        List<object> parts = [];
        foreach (object piece in pieces)
        {
            if (parts.Count > 0 && separator.Length > 0)
                parts.Add(separator);
            parts.Add(piece);
        }
        if (parts.Count == 0)
            return "";
        do
            parts = [.. parts.Chunk(most).Select(some => I18n.Kept(Tx.joined, [.. some, .. Enumerable.Repeat<object>("", most - some.Length)]))];
        while (parts.Count > 1);
        return (string)parts[0];
    }

    // tg: code/__HELPERS/_string_lists.dm:22
    public static object strings(object filepath = null, object key = null, string directory = null)
    {
        directory ??= STRING_DIRECTORY;
        if (Dm.truthy(IsAdminAdvancedProcCall()))
            return null;

        filepath = sanitize_filepath(filepath);
        load_strings_file(filepath, directory);
        if (Dm.@in(filepath, GLOB.string_cache) && Dm.@in(key, GLOB.string_cache[filepath]))
            return ((DmList)GLOB.string_cache[filepath])[key];
        else
            throw Dm.CRASH(Dm.text("strings list not found: []/[], index=[]", directory, filepath, key), "code/__HELPERS/_string_lists.dm", 31);
    }

    // tg: code/__HELPERS/_string_lists.dm:33
    public static object strings_subkey_lookup(object match = null, object group1 = null)
    {
        return pick_list(GLOB.string_filename_current_key, group1);
    }

    // tg: code/__HELPERS/_string_lists.dm:36
    public static void load_strings_file(object filepath = null, string directory = null)
    {
        directory ??= STRING_DIRECTORY;
        if (Dm.truthy(IsAdminAdvancedProcCall()))
            return;

        GLOB.string_filename_current_key = filepath;
        if (Dm.@in(filepath, GLOB.string_cache))
            return; //no work to do

        if (!Dm.truthy(GLOB.string_cache))
            GLOB.string_cache = Dm.list();

        if (Dm.truthy(fexists(Dm.text("[]/[]", directory, filepath))))
            GLOB.string_cache[filepath] = json_load(Dm.text("[]/[]", directory, filepath));
        else
            throw Dm.CRASH(Dm.text("file not found: []/[]", directory, filepath), "code/__HELPERS/_string_lists.dm", 50);
    }
}
