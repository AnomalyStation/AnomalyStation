using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Anomaly.Tools.Locale;

/// <summary>
/// The client's own interface text. The client translates text where it is drawn, by looking the English text up,
/// so the code does not mark its strings: this collects every string literal of the client's code that reads as
/// words for a person. A string wrongly taken costs a line nobody needs to translate; a string wrongly left out
/// shows in English and is found by a run with <c>--locale-misses</c>.
/// </summary>
public static class UiStrings
{
    // the map editor and the developer panels stay English
    static readonly string[] SkippedFolders = { "/Editor/", "/Dev/", "/Shared/Editor/", "/Shared/Dev/" };
    static readonly string[] SkippedFiles = { "DevPanels.cs", "GameScene.Tools.cs", "ClientArgs.cs", "ConsoleCatalog.cs", "GuidebookWikiPages.cs", "ChatHighlights.cs" };
    static readonly string[] SkippedFilePrefixes = { "/GameScene.Editor", "/GameScene.Dev", "/FakeServer" };
    // lines that write to the log or name things for code, not for a player
    static readonly string[] SkippedLines = { "GD.Print", "GD.Push", "throw ", "Errors.Add", "ImGui.", "Debug.", "nameof(", "case \"", "Console.", "problem = ", "StringName", "[Export", "Log(", "GetNode", "HasMeta", "SetMeta", "GetMeta", ".StartsWith(", ".EndsWith(", ".Contains(", ".IndexOf(", ".Replace(", ".Split(", "Environment." };

    static readonly Regex NotWords = new(@"://|^--|^res:|^user:|^/[a-z_]|\.[a-z0-9]{2,5}$|^#[0-9a-fA-F]{3,8}$|^\{|[<>]\w+[=>]|^[a-z0-9_.:\-/]+$|^[A-Za-z]+_[A-Za-z_0-9]+$|^[A-Z][a-z]+[A-Z][A-Za-z]+$|[{}]|^[A-Z]+[+\-:]\d", RegexOptions.Compiled);

    public static Extract.KeySet Collect(string repo)
    {
        // the strings already marked with I18n.T come first, with their places
        Extract.KeySet keys = Extract.Messages(repo, Path.Combine("godot", "scripts"));
        string folder = Path.Combine(repo, "godot", "scripts");
        foreach (string file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
        {
            string rel = Path.GetRelativePath(repo, file).Replace('\\', '/');
            if (SkippedFolders.Any(rel.Contains) || SkippedFiles.Any(rel.EndsWith) || SkippedFilePrefixes.Any(rel.Contains)) continue;
            string text = File.ReadAllText(file);
            foreach ((string value, int at) in Literals(text))
            {
                if (!ReadsAsWords(value)) continue;
                int lineStart = text.LastIndexOf('\n', at) + 1, lineEnd = text.IndexOf('\n', at);
                string line = text.Substring(lineStart, (lineEnd < 0 ? text.Length : lineEnd) - lineStart);
                if (SkippedLines.Any(line.Contains)) continue;
                keys.Add(value, rel + ":" + (text.Take(at).Count(c => c == '\n') + 1));
            }
        }
        return keys;
    }

    /// <summary>True for a text a person would read: it has a word of letters and is not a path, an id, a colour or a format.</summary>
    public static bool ReadsAsWords(string s)
    {
        if (s.Length < 2 || s.Length > 600 || NotWords.IsMatch(s)) return false;
        int letters = s.Count(char.IsLetter);
        if (letters < 2 || s.Any(c => c > 0x2bf && char.IsLetter(c))) return false;      // already not English
        // a long run of small words with no capital and no punctuation is a word list for code (a language's common words)
        if (s.Count(c => c == ' ') >= 9 && !s.Any(c => char.IsUpper(c) || char.IsPunctuation(c))) return false;
        return s.Contains(' ') || char.IsUpper(s[0]);
    }

    /// <summary>Every plain and verbatim string literal of a C# text that is not inside a comment, with where it starts.</summary>
    static IEnumerable<(string Value, int At)> Literals(string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '/') { i = s.IndexOf('\n', i); if (i < 0) yield break; continue; }
            if (c == '/' && i + 1 < s.Length && s[i + 1] == '*') { i = s.IndexOf("*/", i + 2, StringComparison.Ordinal); if (i < 0) yield break; i++; continue; }
            if (c == '\'') { i += i + 1 < s.Length && s[i + 1] == '\\' ? 3 : 2; continue; }
            if (c != '"' && !(c == '@' && i + 1 < s.Length && s[i + 1] == '"')) continue;
            bool interpolated = i > 0 && (s[i - 1] == '$' || (s[i - 1] == '@' && i > 1 && s[i - 2] == '$'));
            if (c == '"' && i + 2 < s.Length && s[i + 1] == '"' && s[i + 2] == '"')
            {
                // a raw literal: skipped whole
                int quotes = 3;
                while (i + quotes < s.Length && s[i + quotes] == '"') quotes++;
                int end = s.IndexOf(new string('"', quotes), i + quotes, StringComparison.Ordinal);
                if (end < 0) yield break;
                i = end + quotes - 1;
                continue;
            }
            int at = i;
            if (!CSharpStrings.TryRead(s, ref at, out string value)) continue;
            if (!interpolated) yield return (value, i);
            i = at - 1;
        }
    }
}
