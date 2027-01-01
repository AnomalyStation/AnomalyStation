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
    private OverheadSight _overhead;
    private ReplicaSightCells _sightCells;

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

    // What hides overhead speech and tg's point arrow (EntityLayer.Overhead): lines of sight from where this view looks, through what it draws. The third
    // person looks from the own mob, whose sight it shows (FovMask), every other view from its camera (where the last frame left it).
    private void UpdateOverheadSight(RenderPose pose, bool ceilingShown, bool aiView)
    {
        if (EditorOn || _rig.Camera == null)
        {
            _entities.Overhead = null;
            return;
        }
        if (_overhead == null)
        {
            ReplicaWorld replica = _feed.Replica;
            _sightCells = new ReplicaSightCells(replica)
            {
                FloorHidden = _map.FloorHidden,
                WallFaded = (x, y, z) => _pickWorld?.AiFadedWalls?.Contains(new Vector3I(x, y, z)) == true,
            };
            _overhead = new OverheadSight(_sightCells) { Covered = replica.IsObscured };
        }
        (_sightCells.CeilingsHidden, _sightCells.LevelsTo) = (!ceilingShown, _hideAbove);
        Vector3 at = _rig.Camera.GlobalPosition;
        SightPoint camera = SightPoint.OfWorld(at.X, at.Y, at.Z);
        float reach = Render.Quality.Environment is { FogEnabled: true } fog ? Math.Min(_rig.Camera.Far, fog.FogDepthEnd) : _rig.Camera.Far;
        SightPoint eye = camera;
        SightPoint? floorEye = null;
        if (_fovOn)
        {
            eye = new SightPoint(pose.X, pose.Y, pose.Z + TileSpace.EyeHeight / TileSpace.LevelHeight);
            // (the stairs alone lift it out of its level: on a table or on a carrier's shoulders a room's ceiling is over it)
            if (_map.TryRampOn(pose.X, pose.Y, pose.Z, out float ramp))
                (floorEye, eye) = (eye, eye with { Level = eye.Level + ramp / TileSpace.LevelHeight });
        }
        _overhead.AiLevel = ObserverVision.AiSpeechLevel(aiView, _feed.Replica.OwnVision, pose.Z);
        _overhead.LookFrom(eye, camera, reach / TileSpace.TileSize, floorEye);
        _entities.Overhead = _overhead;
    }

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
