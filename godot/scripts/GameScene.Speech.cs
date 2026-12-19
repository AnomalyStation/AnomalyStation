using Godot;
using Anomaly.Client.Hud;
using Anomaly.Client.Hud.Maptext;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Protocol;

namespace Anomaly.Client;

// M9 slice A (protocol version 38): speech. tg's say keys (T say, ; radio, Shift+' me, [ OOC, P pray) put the caret in the chat window's
// input on their channel, which talks to the server's /datum/tgui_say through Say actions; the runechat lines the server sends are drawn
// over the speakers (Hud/RunechatView, DV160).
public partial class GameScene
{
    private RunechatView _runechat;
    private DataHudView _dataHud; // DV1723: the data HUDs over the hosts, the same kind of world-anchored UI

    private void BuildSpeechUi(CanvasLayer ui, IconLibrary library)
    {
        _runechat = new RunechatView();
        ui.AddChild(_runechat);
        _runechat.Bind(MaptextRenderer.Shared, library);
        ui.MoveChild(_runechat, 0); // under the HUD's windows and panels
        _dataHud = new DataHudView();
        ui.AddChild(_dataHud);
        ui.MoveChild(_dataHud, 0); // under the runechat
        _runechat.LiftOver = _dataHud.HeightOver;

        _feed.SayModalReceived += OnSayModal;
        _feed.RunechatReceived += OnRunechat;
        _feed.RadioChannelsReceived += OnRadioChannels;
    }

    private void TeardownSpeech()
    {
        if (_feed == null)
            return;
        _feed.SayModalReceived -= OnSayModal;
        _feed.RunechatReceived -= OnRunechat;
        _feed.RadioChannelsReceived -= OnRadioChannels;
    }

    // Protocol 40 (M9 slice E): the worn headset's channels, the chat window's Radio list
    private void OnRadioChannels(IReadOnlyList<string> prefixes) => _chatWindow?.SetRadioPrefixes(prefixes);

    private void OnSayModal(SayModalMessage message) => _chatInput?.OnServer(message);

    // OnRunechat: GameScene.ChatTranslation (D319: the text over the head shows the translation)

    private void UpdateSpeech(double now, float windowScale, float hudScale)
    {
        if (_dataHud != null)
        {
            _dataHud.HudScale = hudScale;
            _dataHud.Update(_rig.Camera, _entities); // before the runechat, which starts over it
        }
        if (_runechat != null)
        {
            _runechat.HudScale = hudScale;
            _runechat.Update(_rig.Camera, _entities, now);
        }
    }

    /// <summary>tg's communication keybindings: the chat window's input takes the keyboard on the key's channel (DV1106: it owns the draft, its department checks and the last destination).</summary>
    private bool OnSpeechKey(PlayAction? action)
    {
        string channel = ChatInputModel.ChannelOfKey(action);
        if (channel == null || _chatWindow == null)
            return false;
        _chatWindow.FocusSpeech(channel, _options.ControlPreset);
        GetViewport().SetInputAsHandled();
        return true;
    }
}
