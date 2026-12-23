using Godot;
using Anomaly.Client.Audio;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Audio;
using Tx = Anomaly.Client.Texts.client_BetweenRoundsScreen;

namespace Anomaly.Client;

/// <summary>
/// D306: the host's lobby between two rounds. The round ended (tg's world/Reboot) and the server builds the next world while the
/// connection stays: the lobby's title picture, the server's status line in the middle and the ended round's title track (the
/// owner, 2026-11-02: no chat and no log). When the next world's join sequence is in (<see cref="FeedPhase.Playing"/>) the game scene
/// takes the same connection on, into the new round's lobby.
/// </summary>
public partial class BetweenRoundsScreen : Control
{
    private const string TitlePicture = "res://assets/ui/lobby_title.webp";

    private GameClient _feed;
    private PanelContainer _panel;
    private VBoxContainer _column;
    private Label _title, _status, _detail;
    private TextureRect _logo;
    private AudioStreamPlayer _music;
    private string _musicPath;
    private bool _handedOn;

    public override void _Ready()
    {
        _feed = App.Instance.Feed as GameClient;
        if (_feed == null)
        {
            App.Instance.GoToConnect(Tx.there_is_no_connection.Text);
            return;
        }
        Name = "BetweenRounds";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var back = new ColorRect { Color = Colors.Black };
        back.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(back);
        var title = new TextureRect
        {
            Texture = ResourceLoader.Exists(TitlePicture) ? GD.Load<Texture2D>(TitlePicture) : null,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            TextureFilter = TextureFilterEnum.Linear, // a painted picture, as the lobby draws it
        };
        title.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(title);

        AddChild(_logo = Hud.LoadingCover.Logo());
        // the server's status line in the connect screen's blue frame (the failure panel's place and look, without buttons)
        _panel = new PanelContainer { AnchorLeft = 0.25f, AnchorRight = 0.75f, AnchorTop = 0.42f, AnchorBottom = 0.42f, GrowVertical = GrowDirection.End };
        _panel.AddThemeStyleboxOverride("panel", ConnectScreen.Frame(new Color(0.45f, 0.68f, 1f, 0.55f)));
        _column = new VBoxContainer();
        _title = new Label { Text = Tx.please_wait.Text, HorizontalAlignment = HorizontalAlignment.Center };
        _title.AddThemeFontOverride("font", Hud.LoadingCover.HeadingFont);
        _title.AddThemeColorOverride("font_color", new Color(0.55f, 0.75f, 1f));
        _status = new Label { Text = _feed.BetweenRoundsStatus, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _detail = new Label { Text = Tx.the_next_round_starts_in_a_moment.Text, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _status.AddThemeColorOverride("font_color", new Color(0.92f, 0.95f, 1f));
        _detail.AddThemeColorOverride("font_color", new Color(0.6f, 0.63f, 0.7f));
        foreach (Label text in new[] { _status, _detail })
            text.AddThemeFontOverride("font", Hud.LoadingCover.PixelFont);
        foreach (Control part in new Control[] { _title, _status, _detail })
            _column.AddChild(part);
        _panel.AddChild(_column);
        AddChild(_panel);
        Resized += Layout;
        Layout();

        _music = new AudioStreamPlayer();
        AddChild(_music);
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    // sized by the window's height, as ConnectScreen.LayoutFailure sizes the failure panel
    private void Layout()
    {
        Vector2 screen = GetViewportRect().Size;
        Hud.LoadingCover.PlaceLogo(_logo, screen);
        float unit = screen.Y / 100f;
        ((StyleBox)_panel.GetThemeStylebox("panel")).SetContentMarginAll(Math.Max(16, (int)(unit * 3f)));
        _column.AddThemeConstantOverride("separation", Math.Max(10, (int)(unit * 1.6f)));
        _title.AddThemeFontSizeOverride("font_size", Hud.MenuStyle.FontPixels((int)(unit * 4.6f), Hud.LoadingCover.HeadingFont));
        _status.AddThemeFontSizeOverride("font_size", Hud.MenuStyle.FontPixels((int)(unit * 2.6f), Hud.LoadingCover.PixelFont));
        _detail.AddThemeFontSizeOverride("font_size", Hud.MenuStyle.FontPixels((int)(unit * 1.9f), Hud.LoadingCover.PixelFont));
    }

    public override void _Process(double delta)
    {
        if (_feed == null || _handedOn)
            return;
        _feed.Poll(App.NowSeconds);
        PlayMusic();
        switch (_feed.Phase)
        {
            case FeedPhase.Playing:
                GD.Print("[anomaly] the next round is ready: joining its lobby");
                _handedOn = true;
                App.Instance.GoToGame();
                break;
            case FeedPhase.Closed:
                GD.PrintErr("[anomaly] the connection ended between rounds: " + _feed.CloseReason);
                App.Instance.GoToConnect(_feed.CloseReason, _feed.CloseCode);
                break;
        }
    }

    public override void _ExitTree()
    {
        if (_feed != null && !_handedOn)
        {
            // leaving the screen otherwise (the program, a closed connection) leaves the server, as the game scene does
            _feed.Disconnect();
            _feed.Dispose();
        }
    }

    // the ended round's title track (the server names it), at the Settings' music volume
    private void PlayMusic()
    {
        string path = _feed.LobbyMusic;
        if (path == null || path == _musicPath)
            return;
        _musicPath = path;
        AudioStream stream = new SoundLibrary().Get(path, repeat: true);
        if (stream == null)
            return;
        PlayOptions options = GameScene.LoadOptions(App.Instance.Args);
        _music.VolumeDb = SoundMixer.LinearToDb(options.MasterVolumePercent / 100f * (options.MusicVolumePercent / 100f));
        _music.Stream = stream;
        _music.Play();
    }
}
