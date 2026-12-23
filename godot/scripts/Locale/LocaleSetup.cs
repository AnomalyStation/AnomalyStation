using System.IO;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Core.Locale;
using Godot;

namespace Anomaly.Client;

/// <summary>
/// Finds the languages the game has and switches between them. A language is a folder under <c>assets/locale</c>
/// with a <c>language.toml</c>; the folder is read as plain files, so a language can be added to a built game.
/// </summary>
public static class LocaleSetup
{
    /// <summary>The folder of the languages (it may not exist).</summary>
    public static string Root => DataPaths.Find("assets/locale");

    /// <summary>The folder of the game's messages by key, a folder of Fluent files per language (it may not exist).</summary>
    public static string MessagesRoot
    {
        get
        {
            string found = DataPaths.Find("locale");
            // a development run started from another folder: the repository's, beside the project
            return Directory.Exists(found) ? found : Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "locale"));
        }
    }

    private static LocaleTranslation _translation;

    /// <summary>The languages a player can choose, English first, as (code, own name).</summary>
    public static List<(string Code, string Name)> Languages()
    {
        var list = new List<(string, string)> { ("en", "English") };
        list.AddRange(LocaleData.List(Root).FindAll(l => l.Code != "en"));
        return list;
    }

    /// <summary>
    /// Switches to the language <paramref name="code"/>; an empty code means the system's language. A language the
    /// game does not have, or one whose files do not load, leaves English.
    /// </summary>
    public static void Apply(string code)
    {
        string use = string.IsNullOrEmpty(code) ? OS.GetLocaleLanguage() : code;
        if (use == Loc.Code) return;
        LocaleData data = null;
        string folder = Path.Combine(Root, use);
        if (use != "en" && File.Exists(Path.Combine(folder, "language.toml")))
        {
            try
            {
                ulong started = Time.GetTicksMsec();
                data = LocaleData.Load(folder);
                GD.Print($"[anomaly] language: {data.Name} ({data.Code}), {data.Count} texts, loaded in {Time.GetTicksMsec() - started} ms");
            }
            catch (System.Exception e)
            {
                GD.PrintErr($"[anomaly] language {use}: {e.Message}; staying in English");
            }
        }
        if (_translation != null)
            TranslationServer.RemoveTranslation(_translation);
        _translation = null;
        Loc.Set(data, data == null ? null : new FluentMessages(Path.Combine(MessagesRoot, use), use, Loc.EntryOf));
        if (data != null)
        {
            _translation = new LocaleTranslation { Locale = data.Code };
            TranslationServer.AddTranslation(_translation);
        }
        // setting the locale makes every control translate its text again
        TranslationServer.SetLocale(data?.Code ?? "en");
    }

    /// <summary>The fallback font files of <paramref name="faceFile"/>: its own (<c>Face.anything.ttf</c>) first, then the other faces'.</summary>
    public static List<string> FontFallbacks(string faceFile)
    {
        var own = new List<string>();
        var others = new List<string>();
        string folder = Path.Combine(Root, "fonts");
        if (!Directory.Exists(folder)) return own;
        string face = Path.GetFileNameWithoutExtension(faceFile) + ".";
        string[] files = Directory.GetFiles(folder, "*.ttf");
        System.Array.Sort(files, System.StringComparer.Ordinal);
        foreach (string file in files)
            (Path.GetFileName(file).StartsWith(face, System.StringComparison.OrdinalIgnoreCase) ? own : others).Add(file);
        own.AddRange(others);
        return own;
    }

    /// <summary>Writes the texts shown in English during this run, as a PO template, when the run collected them.</summary>
    public static void SaveMisses(string path)
    {
        if (Loc.Missed == null || string.IsNullOrEmpty(path)) return;
        var po = new PoFile { Header = "Content-Type: text/plain; charset=UTF-8\n" };
        string[] texts;
        lock (Loc.Missed) texts = new List<string>(Loc.Missed).ToArray();
        System.Array.Sort(texts, System.StringComparer.Ordinal);
        foreach (string text in texts) po.Entries.Add(new PoEntry { Id = text });
        po.Save(path);
        GD.Print($"[anomaly] language: {texts.Length} untranslated texts written to {path}");
    }
}
