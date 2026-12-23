using Godot;
using Anomaly.Client.Hud;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Speech;
using Anomaly.Client.Speech;
using Tx = Anomaly.Client.Texts.client_GameScene_FirstSetup;

namespace Anomaly.Client;

// D467: the first-run setup, opened over the lobby the first time it shows until its last page is finished (FirstSetup).
public partial class GameScene
{
    private CanvasLayer _menuLayer;
    private bool _firstSetupChecked;
    private FirstSetupWindow _firstSetup;

    private void OpenFirstSetup()
    {
        if (_firstSetupChecked || !InLobby)
            return;
        _firstSetupChecked = true;
        ClientArgs args = App.Instance.Args;
        if (!FirstSetup.Opens(_options, args.Automated || App.Instance.Playing, args.FirstSetup))
            return;
        _optionsPanel.TranslateSample = Translated;
        _optionsPanel.SetupMicHeld += SetupMic;
        _firstSetup = _optionsPanel.BuildFirstSetup(() =>
        {
            FirstSetup.Finish(_options);
            SaveOptions();
        });
        _firstSetup.Covered = () => _optionsPanel.Visible || _escMenu.IsOpen || GuidebookOpen;
        _menuLayer.AddChild(_firstSetup);
        _menuLayer.MoveChild(_firstSetup, 0); // under Settings, the guidebook and the Esc menu, over the lobby
    }

    // the setup's speech to text try: the push to talk recording, its words shown in the setup instead of the chat
    private void SetupMic(bool down)
    {
        if (down && !_micRecording)
        {
            SpeechModel model = SpeechModel.SttFor(_options.RecognitionLanguages());
            if (!_options.SpeechToText || !SpeechStore.IsInstalled(model))
            {
                _optionsPanel.ShowHeard(_options.SpeechToText ? Tx.speech_to_text_is_still_downloading.Text : Tx.turn_speech_to_text_on_first.Text);
                return;
            }
            _micToSetup = true;
            StartMic();
            _optionsPanel.ShowHeard(Tx.listening.Text);
        }
        else if (!down && _micRecording && _micToSetup)
            StopMic();
    }
}
