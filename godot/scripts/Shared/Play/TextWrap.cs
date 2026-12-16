using System.Text;

namespace Anomaly.Client.Shared.Play;

/// <summary>Engine-free greedy word wrap: breaks a text into lines no wider than a width, measured by the caller's font.</summary>
public static class TextWrap
{
    /// <summary>
    /// <paramref name="text"/> with line breaks put between words so that no line is wider than <paramref name="maxWidth"/> by
    /// <paramref name="measure"/>; the text's own line breaks stay, and a single word wider than the width keeps a line of its own.
    /// </summary>
    public static string Wrap(string text, float maxWidth, Func<string, float> measure)
    {
        if (string.IsNullOrEmpty(text) || measure(text) <= maxWidth)
            return text;
        var sb = new StringBuilder(text.Length + 8);
        string[] paragraphs = text.Split('\n');
        for (int p = 0; p < paragraphs.Length; p++)
        {
            if (p > 0)
                sb.Append('\n');
            string line = "";
            foreach (string word in paragraphs[p].Split(' '))
            {
                string candidate = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && measure(candidate) > maxWidth)
                {
                    sb.Append(line).Append('\n');
                    line = word;
                }
                else
                    line = candidate;
            }
            sb.Append(line);
        }
        return sb.ToString();
    }
}
