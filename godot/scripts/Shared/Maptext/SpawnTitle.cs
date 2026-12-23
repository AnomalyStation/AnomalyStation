namespace Anomaly.Client.Shared.Maptext;

/// <summary>
/// The title at the round's start in the client's language (tg's <c>show_spawn_text_overlay</c>, modules/client/spawn_text_overlay.dm): the
/// lines "NAME - JOB", the station, the area and the date, in capitals, which the server types out a letter at a time.
/// </summary>
public static class SpawnTitle
{
    // MAPTEXT_PIXELLARI's font, then the break before the first line
    private const string Font = "\"Pixellari\"", Break = "\n\t\t", End = "</span>";

    /// <summary>
    /// <paramref name="maptext"/> with the job and the area in the language in use; any other maptext, or any in English, as it is. The name
    /// and the station's name stay. A part of a job's or an area's name has no translation, so each shows once its line is typed whole.
    /// </summary>
    public static string InLanguage(string maptext)
    {
        int start = maptext.IndexOf('>') + 1;
        if (Loc.Messages == null || !maptext.EndsWith(End, StringComparison.Ordinal) || !maptext.AsSpan(0, start).Contains(Font, StringComparison.Ordinal)
            || string.CompareOrdinal(maptext, start, Break, 0, Break.Length) != 0)
            return maptext;
        string[] lines = maptext.Substring(start, maptext.Length - start - End.Length).Split(Break); // the first is empty
        string Shown(int line, string text, string ids) => line < lines.Length - 1 ? Loc.Capitals(text, ids) : "";
        if (lines[1].LastIndexOf(" - ", StringComparison.Ordinal) is var at and >= 0)
            lines[1] = lines[1].Substring(0, at + 3) + Shown(1, lines[1].Substring(at + 3), "misc/jobs/");
        if (lines.Length > 3)
            lines[3] = Shown(3, lines[3], "types/area");
        return maptext.Substring(0, start) + string.Join(Break, lines) + End;
    }
}
