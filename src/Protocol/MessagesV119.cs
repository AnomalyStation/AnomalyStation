using System.Text;

namespace Anomaly.Protocol;

// Protocol version 119 (docs/ai/specs/protocol.md section 123; the codec: Codec.V119.cs).
// - ServerFile (server to client, Media channel): a file of the server's that BYOND would hand the client as a resource. tg plays an uploaded file
//   as a sound (a jukebox's track, sound(file), the round end sound an admin set) and gives an admin a file with ftp(). The server sends only files it chose, up to a cap, and only
//   of the kinds the client takes: an Ogg Vorbis or WAV sound kept in memory for the sounds that name it, or a file the player is offered to save
//   (a sound, a map's text or a preferences file's text). The client never runs or opens what it gets; a saved file goes only where the player's own save dialog says.

/// <summary>What a <see cref="ServerFileMessage"/> asks of the client.</summary>
public enum ServerFileKind : byte
{
    /// <summary>Keep the sound in memory under its resource path: the sounds that name that path play it.</summary>
    Sound = 0,

    /// <summary>Offer the player's save dialog with the name as the suggested file name.</summary>
    Save = 1,
}

/// <summary>
/// Version 119: a file of the server's. For <see cref="ServerFileKind.Sound"/>, <see cref="Name"/> is the sound's resource path (one under
/// <see cref="ServerSoundFolders"/>) and <see cref="Bytes"/> an Ogg Vorbis or WAV file; for <see cref="ServerFileKind.Save"/>, the base name the save
/// dialog suggests (a <c>.ogg</c> or <c>.wav</c> sound, or UTF-8 text: a <c>.as3dmap</c> map or a <c>.json</c> preferences file). <see cref="Check"/> says what is allowed.
/// </summary>
public sealed record ServerFileMessage(ServerFileKind Kind, string Name, byte[] Bytes)
{
    /// <summary>The folders of the server's files that its sounds may name: the jukebox's uploaded tracks and the uploaded round end sounds.</summary>
    public static readonly string[] ServerSoundFolders = { "config/jukebox_music/sounds/", "data/round_end_sounds/" };

    /// <summary>Whether a sound path names a file of the server's (sent in a <see cref="ServerFileMessage"/>), not one of the client's sound files.</summary>
    public static bool IsServerSound(string path)
    {
        if (string.IsNullOrEmpty(path) || path.Contains("..", StringComparison.Ordinal) || path.Contains('\\'))
            return false;
        foreach (string folder in ServerSoundFolders)
        {
            if (path.Length > folder.Length && path.StartsWith(folder, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    /// <summary>Whether the bytes are an Ogg file (<c>OggS</c>) or a WAV file (<c>RIFF....WAVE</c>).</summary>
    public static bool IsSound(ReadOnlySpan<byte> bytes)
        => bytes.Length >= 4 && bytes[..4].SequenceEqual("OggS"u8)
           || bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes.Slice(8, 4).SequenceEqual("WAVE"u8);

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>
    /// Null when a file may go to a client as this kind under this name, else why not: the size is 1 to <see cref="Limits.MaxServerFileBytes"/>; a
    /// sound's name is a server sound's path and its bytes a sound; a saved file's name is a plain file name (no folder, drive or leading dot) ending in
    /// <c>.ogg</c> or <c>.wav</c> with a sound's bytes, or in <c>.as3dmap</c> or <c>.json</c> with UTF-8 text and no NUL.
    /// </summary>
    public static string Check(ServerFileKind kind, string name, ReadOnlySpan<byte> bytes)
    {
        if (!Enum.IsDefined(kind))
            return "a kind that is neither a sound nor a saved file";
        if (string.IsNullOrEmpty(name) || Encoding.UTF8.GetByteCount(name) > Limits.MaxServerFileNameBytes)
            return "a name of 0 or over " + Limits.MaxServerFileNameBytes + " bytes";
        if (bytes.Length < 1 || bytes.Length > Limits.MaxServerFileBytes)
            return "a file of " + bytes.Length + " bytes";
        foreach (char c in name)
        {
            if (char.IsControl(c))
                return "a name with a control character";
        }

        if (kind == ServerFileKind.Sound)
            return !IsServerSound(name) ? "a sound outside the server's sound folders" : !IsSound(bytes) ? "a sound that is neither Ogg nor WAV" : null;

        if (name[0] == '.' || name.IndexOfAny(['/', '\\', ':']) >= 0)
            return "a saved file's name that is not a plain file name";
        string extension = System.IO.Path.GetExtension(name).ToLowerInvariant();
        if (extension is ".ogg" or ".wav")
            return IsSound(bytes) ? null : "a saved sound that is neither Ogg nor WAV";
        if (extension is not (".as3dmap" or ".json"))
            return "a saved file that is neither a sound, a map nor a preferences file";
        if (bytes.Contains((byte)0))
            return "a saved text file with a NUL";
        try
        {
            StrictUtf8.GetCharCount(bytes);
        }
        catch (DecoderFallbackException)
        {
            return "a saved text file that is not UTF-8 text";
        }
        return null;
    }
}
