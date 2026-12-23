using System.IO;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_GameScene_ServerFiles;

namespace Anomaly.Client;

// Protocol version 107 (DV1072, DV1070): what the server sends a player outside the world's picture. A file prompt (tg's input() as file, the
// admin's Upload Music and Lua file verbs) opens the player's own file dialog and answers with the file they pick, or with the refusal to pick
// one; an internet sound (tg's Play Internet Sound) is the track the server fetched, played at the player's music volume until it ends or is stopped.
// Protocol version 119: a server file is either a sound the server's sounds name (a jukebox's uploaded track), kept in memory by the sound library,
// or a file tg hands the player with ftp() (the jukebox moderation's Download), offered through the player's own save dialog and written only where
// that dialog says. The codec already refused any other kind or content; nothing received is ever run or opened.
public partial class GameScene
{
    private FileDialog _fileDialog;
    private FilePromptMessage _filePrompt;
    private FileDialog _saveDialog;
    private ServerFileMessage _saving;

    private void PollServerFiles()
    {
        while (_feed.TryTakeServerFile(out ServerFileMessage file))
        {
            if (file.Kind == ServerFileKind.Sound)
            {
                if (_sound?.Library?.AddServerSound(file.Name, file.Bytes) == true)
                    _sound.ServerSoundArrived(file.Name);
            }
            else if (_saving != null)
                GD.Print($"[anomaly] the server offered {file.Name} while another file's save dialog is open: not saved");
            else
                OfferSave(file);
        }

        while (_feed.TryTakeInternetSound(out InternetSoundMessage sound))
        {
            if (sound.Kind == InternetSoundKind.Play)
                _sound?.PlayInternet(sound.Track, sound.Volume / 100f);
            else
                _sound?.StopInternet();
        }

        // one prompt at a time, as the server has one; one that arrives while the dialog is open is refused
        while (_feed.TryTakeFilePrompt(out FilePromptMessage prompt))
        {
            if (_filePrompt != null)
                _feed.SendFile(prompt.Id, null, null, prompt.MaxBytes);
            else
                OpenFilePrompt(prompt);
        }
    }

    private void OfferSave(ServerFileMessage file)
    {
        _saving = file;
        _saveDialog?.QueueFree();
        _saveDialog = new FileDialog
        {
            Title = Loc.T(Tx.save, file.Name),
            FileMode = FileDialog.FileModeEnum.SaveFile,
            Access = FileDialog.AccessEnum.Filesystem,
            UseNativeDialog = true,
            CurrentFile = file.Name,
        };
        string extension = Path.GetExtension(file.Name);
        _saveDialog.AddFilter("*" + extension, extension + " files");
        _saveDialog.FileSelected += SaveServerFile;
        _saveDialog.Canceled += () => _saving = null;
        AddChild(_saveDialog);
        _saveDialog.PopupCentered(new Vector2I(900, 600));
    }

    private void SaveServerFile(string path)
    {
        ServerFileMessage file = _saving;
        _saving = null;
        if (file == null)
            return;
        try
        {
            File.WriteAllBytes(path, file.Bytes);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            GD.PushWarning("[anomaly] the file could not be saved: " + e.Message);
        }
    }

    private void OpenFilePrompt(FilePromptMessage prompt)
    {
        _filePrompt = prompt;
        _fileDialog?.QueueFree();
        _fileDialog = new FileDialog
        {
            Title = prompt.Title,
            FileMode = FileDialog.FileModeEnum.OpenFile,
            Access = FileDialog.AccessEnum.Filesystem,
            UseNativeDialog = true,
        };
        if (!string.IsNullOrEmpty(prompt.Filter))
        {
            foreach (string extension in prompt.Filter.Split(','))
                _fileDialog.AddFilter("*" + extension, extension + " files");
        }

        _fileDialog.FileSelected += AnswerFilePrompt;
        _fileDialog.Canceled += RefuseFilePrompt;
        AddChild(_fileDialog);
        _fileDialog.PopupCentered(new Vector2I(900, 600));
    }

    private void AnswerFilePrompt(string path)
    {
        FilePromptMessage prompt = _filePrompt;
        _filePrompt = null;
        if (prompt == null)
            return;
        try
        {
            // the size is read before the file is: a file over the prompt's cap is refused without being loaded
            var info = new FileInfo(path);
            if (!info.Exists || info.Length == 0 || info.Length > prompt.MaxBytes)
            {
                _feed.SendFile(prompt.Id, null, null, prompt.MaxBytes);
                GD.Print($"[anomaly] the file {Path.GetFileName(path)} is empty or over the {prompt.MaxBytes} bytes the server takes: not sent");
                return;
            }

            _feed.SendFile(prompt.Id, Path.GetFileName(path), File.ReadAllBytes(path), prompt.MaxBytes);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning("[anomaly] the file could not be read: " + e.Message);
            _feed.SendFile(prompt.Id, null, null, prompt.MaxBytes);
        }
    }

    private void RefuseFilePrompt()
    {
        FilePromptMessage prompt = _filePrompt;
        _filePrompt = null;
        if (prompt != null)
            _feed.SendFile(prompt.Id, null, null, prompt.MaxBytes);
    }
}
