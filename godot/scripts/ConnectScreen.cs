using System.Globalization;
using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;
using Anomaly.Net;
using Tx = Anomaly.Client.Texts.client_ConnectScreen;

namespace Anomaly.Client;

/// <summary>
/// The connect screen (scenes/connect.tscn): host, port and name, a Connect button and a status label that says what is
/// happening (connecting, joining) and why a connection ended (rejected with the server's reason, failed, timed out,
/// disconnected). Nothing here blocks the main thread: the transport's connect
/// returns at once (it resolves a host name on a pool thread itself), and <see cref="GameClient.Poll"/> runs in
/// <c>_Process</c> (scope risk 6). With <c>--connect</c> or
/// <c>--fake-server</c> the screen connects at once, without waiting for a click, and a scripted run that fails exits with
/// status 1 after printing the reason. While a connection is made, and while the map editor's world starts, the fields give way to
/// the loading screen (<see cref="ShowLoading"/>): the program's name, and a bar along the bottom under what is being done. A failed or lost
/// connection shows the failure panel (<see cref="ShowFailure"/>), an unsupported renderer the same panel's warning first (<see cref="WarnOfRenderer"/>); started by the launcher (<see cref="ClientArgs.FixedTarget"/>), the screen never
/// shows the fields at all.
/// </summary>
public partial class ConnectScreen : Control
{
    private LineEdit _host;
    private LineEdit _port;
    private LineEdit _name;
    private Button _button;
    private Label _formStatus; // the status line under the fields
    private Label _status => _loading is { Visible: true } ? _loading.StatusLabel : _formStatus; // ... or the loading screen's, while that is shown

    private JoinAttempt _join;
    private GameClient _client => _join?.Client;
    private double _connectStartedAt;
    private bool _autoStartPending;

    public override void _Ready()
    {
        _host = GetNode<LineEdit>("%Host");
        _port = GetNode<LineEdit>("%Port");
        _name = GetNode<LineEdit>("%Name");
        _button = GetNode<Button>("%ConnectButton");
        _formStatus = GetNode<Label>("%Status");
        // the scene file holds the same words, for the editor only: what is shown is named by key
        GetNode<Label>("Center/Box/Form/HostLabel").Text = Tx.host.Text;
        GetNode<Label>("Center/Box/Form/PortLabel").Text = Tx.port.Text;
        GetNode<Label>("Center/Box/Form/NameLabel").Text = Tx.name.Text;
        _host.PlaceholderText = Tx.server_address.Text;
        _name.PlaceholderText = Tx.your_name.Text;
        _button.Text = Tx.connect.Text;
        StyleForm();
        _button.Pressed += OnButton;
        _host.TextSubmitted += _ => OnButton();
        _port.TextSubmitted += _ => OnButton();
        _name.TextSubmitted += _ => OnButton();

        ClientArgs args = App.Instance.Args;
#if ANOMALY_EDITOR
        bool editorStarts = App.Instance.EditorStarting != null;
        if (args.Editor || editorStarts)
            ShowLoading(ClientArgs.EditorName, Hud.LoadingCover.EditorPicture); // (the editor makes no connection: its window never shows the fields)
#else
        const bool editorStarts = false;
#endif
        if (App.Instance.LastTarget is { } last)
        {
            // After a lost connection (or a failed one): the same address and name, ready for another click (M3 I1c).
            _host.Text = last.Host;
            _port.Text = last.Port;
            _name.Text = last.Name;
        }
        else
        {
            if (args.HasConnect)
            {
                _host.Text = args.Host;
                _port.Text = args.Port.ToString(CultureInfo.InvariantCulture);
            }
            _name.Text = args.ServerFromFile && !args.NameGiven ? "" : args.Name; // server.txt only: the player types the name
        }
        Input.MouseMode = Input.MouseModeEnum.Visible;

        if (!string.IsNullOrEmpty(App.Instance.Notice))
        {
            GD.Print($"[anomaly] connect screen: {App.Instance.Notice} (host {_host.Text}, port {_port.Text}, name {_name.Text})");
            if (_loading != null)
            {
                ShowStatus(App.Instance.Notice, true);
                _loading.BarVisible = false; // (the editor's world ended: nothing is loading)
            }
            else if (App.Instance.LastTarget != null)
                ShowFailure(JoinFailure.Of(App.Instance.NoticeCode, App.Instance.Notice, duringGame: true)); // a connection lost in the game
            else
                ShowStatus(App.Instance.Notice, true);
        }
        App.Instance.Notice = null;

        // A scripted start leaves the screen on the first frame (the scene tree is still being set up in _Ready).
        _autoStartPending = (args.SkipConnectScreen && string.IsNullOrEmpty(_status.Text) && _failure == null) || editorStarts;
        WarnOfRenderer(args, editorStarts);
    }

    public override void _Process(double delta)
    {
        if (_warning)
            return; // the start waits until the player has read it
        double now = App.NowSeconds;
        if (_autoStartPending)
        {
            _autoStartPending = false;
            ClientArgs args = App.Instance.Args;
#if ANOMALY_EDITOR
            if (App.Instance.EditorStarting is { } next)
            {
                // the editor opened another map: its session is made, its world is waited for here
                App.Instance.EditorStarting = null;
                WaitForEditor(next, now);
                return;
            }
            if (args.Editor)
            {
                StartEditor(args, now);
                return;
            }
#endif
            if (args.FakeServer)
            {
                int bots = args.FakeBots ?? 8;
                // --sim-latency adds to the fake world's own 50 ms round trip, --sim-loss loses Input messages on the way.
                FakeMap map = null;
                if (args.FakeMapPath != null)
                {
                    string path = args.FakeMapPath.Length > 0 ? args.FakeMapPath : DefaultMapPath();
                    try
                    {
                        map = FakeMap.Load(path);
                        GD.Print($"[anomaly] fake map: {path} {map.Width}x{map.Height}x{map.Levels}, {map.Entities.Count} entities, {map.SpawnCells.Count} spawn cells, {map.PostInitChanges.Count} types ({map.PostInitChanges.Values.Sum(c => c.Count)} things) draw their post-init icon state{(map.Warnings.Count > 0 ? ", " + map.Warnings.Count + " lines repaired" : string.Empty)}");
                    }
                    catch (Exception e) when (e is System.IO.IOException or FakeMapFormatException)
                    {
                        GD.PrintErr($"[anomaly] fake map: {path}: {e.Message}");
                        App.Instance.Quit(2);
                        return;
                    }
                }
                var fake = new FakeFeed(args.Name, args.Seed ?? StableSeed(args.Name), FakeFeed.SizeFor(bots), bots,
                    oneWayLatencyMs: 25 + (int)Math.Round(args.SimLatencyMs / 2), inputLoss: args.SimLoss, map: map, doorSounds: true);
                fake.Poll(now); // the world starts with its first poll
                App.Instance.Feed = fake;
                App.Instance.GoToGame();
                return;
            }
            Begin(args.Host, args.Port, args.Name);
        }

#if ANOMALY_EDITOR
        if (_editorStarting != null)
        {
            PollEditorStart(now);
            return;
        }
#endif
        if (_join == null)
            return;
        switch (_join.Poll(now))
        {
            // (a connection says nothing of how far it is: the bar creeps by the clock through each part and never reaches the part's end)
            case FeedPhase.Connecting:
                ShowStatus(Loc.T(Tx.connecting_to_s, _client.Description, (now - _connectStartedAt).ToString("0", CultureInfo.InvariantCulture)), false);
                _loading.Progress = Creep(0f, 0.4f, now - _connectStartedAt);
                break;
            case FeedPhase.Joining:
                _joiningAt ??= now;
                ShowStatus(Tx.connected_joining_the_game.Text, false);
                _loading.Progress = Creep(0.4f, 0.9f, now - _joiningAt.Value);
                break;
            case FeedPhase.Playing:
                if (_join.Retried)
                    GD.Print($"[anomaly] the kept reconnect token was refused; joined as {_join.Name} without it");
                App.Instance.Feed = _client;
                _join = null;
                App.Instance.GoToGame();
                break;
            case FeedPhase.Closed:
                Failed(_join.Advice, JoinFailure.Of(_client.CloseCode, _client.CloseReason, duringGame: false));
                break;
        }
    }

    public override void _ExitTree()
    {
        // The client that is handed to the game scene is no longer ours (App.Feed); one that is not is closed.
        if (_client != null && !ReferenceEquals(App.Instance.Feed, _client))
        {
            _client.Disconnect();
            _client.Dispose();
        }
        _join = null;
    }

    private void OnButton()
    {
        if (_client != null)
        {
            Cancel();
            return;
        }
        string name = _name.Text.Trim();
        if (!ClientArgs.IsValidName(name, out string problem))
        {
            ShowStatus(problem.Substring(0, 1).ToUpperInvariant() + problem.Substring(1) + ".", true);
            return;
        }
        if (!ClientArgs.TryParsePort(_port.Text.Trim(), out int port))
        {
            ShowStatus(Tx.the_port_must_be_a_number_from.Text, true);
            return;
        }
        string host = _host.Text.Trim();
        if (host.Length == 0)
        {
            ShowStatus(Tx.enter_the_servers_host_name_or_address.Text, true);
            return;
        }
        Begin(host, port, name);
    }

    private void Begin(string host, int port, string name)
    {
        App.Instance.LastTarget = (host, port.ToString(CultureInfo.InvariantCulture), name);
        _connectStartedAt = App.NowSeconds;
        _joiningAt = null;
        _button.Text = Tx.cancel.Text;
        SetFieldsEnabled(false);
        ShowLoading(Tx.anomaly_station.Text, Hud.LoadingCover.GamePicture);
        _loading.Progress = 0;
        ShowStatus(Loc.T(Tx.connecting_to, host, port), false);
        // Normal mode: the transport's own threads move bytes; its events come only in Poll(), in _Process (D31). A host
        // name is resolved by the transport on a pool thread, so a lookup cannot freeze the main thread either.
        ClientArgs args = App.Instance.Args;
        IClientTransport Transport()
        {
            IClientTransport transport = GameClient.CreateTransport();
            if (args.SimulatesNetwork)
                transport = new SimulatedNetworkTransport(transport, () => App.NowSeconds, args.SimLatencyMs, args.SimLoss, args.Seed ?? StableSeed(name));
            return transport;
        }
        // M3 R4: the token kept for this server and name takes the character back after a crash or a quit (JoinAttempt).
        // D335: the launcher starts the client with a game token for the server it names in --connect; no other server is shown it.
        string login = args.HasConnect && host == args.Host && port == args.Port ? System.Environment.GetEnvironmentVariable(LoginTokenVariable) : null;
        _join = new JoinAttempt(Transport, new ReconnectTokens(TokenStorePath(args)), host, port, name, login, waitsForLoad: true); // the game scene says when it has loaded (DV597)
    }

    /// <summary>D335: the environment variable the launcher passes the hub's game token in (not on the command line, which other programs can read).</summary>
    public const string LoginTokenVariable = "ANOMALY_GAME_TOKEN";

    // The reconnect token file: --token-store, else user://reconnect-tokens.txt (the user data folder); "none": in memory.
    private static string TokenStorePath(ClientArgs args)
    {
        if (args.TokenStore != null)
            return args.TokenStore.Length == 0 ? null : args.TokenStore;
        return ProjectSettings.GlobalizePath("user://reconnect-tokens.txt");
    }

    private void Cancel()
    {
        if (_client != null)
        {
            _client.Disconnect();
            _client.Dispose();
            _join = null;
        }
        Reset();
        ShowStatus(Tx.cancelled.Text, false);
    }

    private void Failed(string reason, JoinFailure failure)
    {
        // M3 I1c: a scripted run (the soak, the smoke, a screenshot run, a headless one) has no one to click again and exits with 1; an interactive one, with
        // or without --connect, stays here with the reason on the screen.
        ConnectionLoss loss = ConnectionLoss.Of(App.Instance.Args, DisplayServer.GetName() == "headless", reason, duringGame: false);
        GD.PrintErr(loss.LogLine);
        if (_client != null)
        {
            _client.Dispose();
            _join = null;
        }
        if (loss.Quit)
        {
            App.Instance.Quit(loss.ExitCode);
            return;
        }
        ShowFailure(failure);
    }

    private void Reset()
    {
        _button.Text = Tx.connect.Text;
        SetFieldsEnabled(true);
        // the fields are back
        if (_loading != null)
            _loading.Visible = false;
        GetNode<Control>("Center").Visible = true;
    }

    private void SetFieldsEnabled(bool enabled)
    {
        _host.Editable = enabled;
        _port.Editable = enabled;
        _name.Editable = enabled;
    }

    private void ShowStatus(string text, bool error)
    {
        _status.Text = text;
        _formStatus.Visible = _formStatus.Text.Length > 0; // (an empty line would leave a gap at the bottom of the frame)
        _status.AddThemeColorOverride("font_color", error ? new Color(1f, 0.45f, 0.4f) : new Color(0.8f, 0.85f, 0.95f));
    }

    /// <summary>A seed that depends on the name only (the fake world repeats for the same name).</summary>
    // The converted MetaStation of tools/Anomaly.Tools.Maps (docs/ai/specs/map-format.md 2): maps/ at the repository root, found from the project folder upward.
    private static string DefaultMapPath()
    {
        string relative = "maps/map_files/MetaStation/MetaStation.as3dmap";
        string beside = Render.DataPaths.Find(relative); // an exported build's copy, beside its executable
        if (System.IO.File.Exists(beside))
            return beside;
        string dir = ProjectSettings.GlobalizePath("res://").TrimEnd('/');
        for (int depth = 0; depth < 5 && !string.IsNullOrEmpty(dir); depth++)
        {
            string candidate = System.IO.Path.Combine(dir, relative);
            if (System.IO.File.Exists(candidate))
                return candidate;
            dir = System.IO.Path.GetDirectoryName(dir);
        }
        return relative;
    }

    private static int StableSeed(string name)
    {
        int hash = 17;
        foreach (char c in name)
            hash = unchecked(hash * 31 + c);
        return hash & 0x7FFFFFFF;
    }

#if ANOMALY_EDITOR
    private Anomaly.Client.Shared.Editor.EditorSession _editorStarting; // the map editor's world is starting
    private double _editorStartedAt;

    // The map editor (docs/ai/specs/map-editor.md 3): the map of the file, or a new one, behind an editor feed: no server to run, no player. The feed starts
    // the game's own world for the map on another thread; the screen waits for it as it waits for a connection.
    private void StartEditor(ClientArgs args, double now)
    {
        string path = args.EditorMapPath.Length > 0 ? args.EditorMapPath : "untitled" + Anomaly.Core.Tg.MapText.Extension;
        try
        {
            // (a build's maps are beside its executable; in a checkout the feed finds the repository's own)
            string maps = Render.DataPaths.Find("maps");
            if (System.IO.Directory.Exists(System.IO.Path.Combine(maps, "map_jsons")))
                Anomaly.Client.Shared.Editor.EditorFeed.GameMaps = maps;
            (int width, int height, int levels) = args.EditorSize;
            var session = Anomaly.Client.Shared.Editor.EditorSession.OpenOrNew(path, width, height, levels);
            // (a new station at its place in a maps folder is that folder's at once, as File, New makes it: GameScene.EditorOpen)
            if (!session.OnDisk && Anomaly.Client.Shared.Editor.EditorFeed.PlaceOf(session.FilePath) != null)
                session.Save();
            WaitForEditor(session, now);
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException or Anomaly.Core.Tg.MapTextException or ArgumentException)
        {
            GD.PrintErr($"[anomaly] editor: {path}: {e.Message}");
            App.Instance.Quit(2);
        }
    }

    private void WaitForEditor(Anomaly.Client.Shared.Editor.EditorSession session, double now)
    {
        GD.Print($"[anomaly] editor: {session.FilePath} {session.Document.Width}x{session.Document.Height}x{session.Document.Levels}{(session.OnDisk ? string.Empty : " (a new map)")}");
        _editorStarting = session;
        _editorStartedAt = now;
        SetFieldsEnabled(false);
        _button.Disabled = true;
    }

    private void PollEditorStart(double now)
    {
        Anomaly.Client.Shared.Editor.EditorSession session = _editorStarting;
        session.Feed.Poll(now);
        switch (session.Feed.Phase)
        {
            case FeedPhase.Playing:
                GD.Print(string.Create(CultureInfo.InvariantCulture, $"[anomaly] editor: the map is shown after {now - _editorStartedAt:0.0} s, {session.Feed.Count} things ({session.Feed.StartTimes})"));
                App.Instance.HoldSplash();
                _editorStarting = null;
                App.Instance.Editor = session;
                App.Instance.Feed = session.Feed;
                App.Instance.GoToGame();
                break;
            case FeedPhase.Closed:
                _editorStarting = null;
                GD.PrintErr("[anomaly] editor: " + session.Feed.CloseReason);
                foreach (string line in session.Feed.Log.TakeLast(30))
                    GD.PrintErr("[anomaly] editor:   " + line);
                ShowStatus(session.Feed.CloseReason, true);
                if (_loading != null)
                    _loading.BarVisible = false;
                App.Instance.EndSplashWindow(); // (a window with its border, to read why and to close)
                session.Dispose();
                break;
            default:
                (float fraction, string doing) = session.Feed.StartProgress;
                if (_loading != null)
                    _loading.Progress = fraction * Hud.LoadingCover.ConnectShare;
                ShowStatus(string.Create(CultureInfo.InvariantCulture, $"{session.Title.TrimEnd(' ', '*')}: {doing}... {now - _editorStartedAt:0} s"), false);
                break;
        }
    }
#endif

    private Hud.LoadingCover _loading; // the loading screen, once it was shown: over the fields
    private double? _joiningAt; // when the connection was made and the join began

    // A part of the bar that fills by the clock, for a wait that says nothing of how far it is: half of the part after two seconds, never its end.
    // (the connection's share of the bar: the game's scene fills the rest as it builds and loads the world, GameScene.Loading.cs)
    private static float Creep(float from, float to, double seconds)
        => (float)Hud.LoadingCover.ConnectShare * (from + (to - from) * (float)(seconds / (seconds + 2.0)));

    private Control _center, _box;
    private TextureRect _logo;
    private readonly Theme _formTheme = new();

    // The fields over the loading screen's picture and logo, in tg's pixel fonts (Grand9K text, a Pixellari button), sized by the window's height.
    private void StyleForm()
    {
        _center = GetNode<Control>("Center");
        _box = GetNode<Control>("Center/Box");
        GetNode<Control>("Center/Box/Title").Visible = false; // the logo names the game
        GetNode<Control>("Center/Box/Spacer").Visible = false; // (it set the fields off the title)
        int at = GetNode<Control>("Background").GetIndex() + 1;
        TextureRect picture = Hud.LoadingCover.Picture(Hud.LoadingCover.GamePicture);
        AddChild(picture);
        MoveChild(picture, at);
        AddChild(_logo = Hud.LoadingCover.Logo());
        MoveChild(_logo, at + 1);
        _center.AnchorTop = 0.45f; // the form in the lower part, under the logo
        _formTheme.DefaultFont = Hud.LoadingCover.PixelFont;
        _formTheme.SetFont("font", "Button", Hud.LoadingCover.HeadingFont);
        // dark, nearly opaque fields and button, so they read over the picture
        StyleBoxFlat Box(float shade, float alpha, Color? border = null)
        {
            var box = new StyleBoxFlat { BgColor = new Color(shade, shade * 1.08f, shade * 1.25f, alpha), ContentMarginLeft = 8, ContentMarginRight = 8 };
            if (border is Color b)
            {
                box.BorderColor = b;
                box.SetBorderWidthAll(2);
            }
            return box;
        }
        // (a shade lighter than the frame they sit in, with a faint edge, so each field and button reads as one)
        var edge = new Color(1f, 1f, 1f, 0.14f);
        _formTheme.SetStylebox("normal", "LineEdit", Box(0.11f, 0.95f, edge));
        _formTheme.SetStylebox("read_only", "LineEdit", Box(0.11f, 0.7f, edge));
        _formTheme.SetStylebox("focus", "LineEdit", Box(0.06f, 0f, new Color(0.45f, 0.68f, 1f)));
        _formTheme.SetStylebox("normal", "Button", Box(0.14f, 0.95f, edge));
        _formTheme.SetStylebox("hover", "Button", Box(0.19f, 0.95f, edge));
        _formTheme.SetStylebox("pressed", "Button", Box(0.08f, 0.95f, edge));
        _formTheme.SetStylebox("disabled", "Button", Box(0.11f, 0.6f, edge));
        _formTheme.SetStylebox("focus", "Button", Box(0f, 0f, new Color(0.45f, 0.68f, 1f)));
        _center.Theme = _formTheme;
        foreach (Control label in new[] { "HostLabel", "PortLabel", "NameLabel" }.Select(n => GetNode<Control>("Center/Box/Form/" + n)))
            label.AddThemeColorOverride("font_color", new Color(0.92f, 0.95f, 1f));
        // the fields in the failure panel's frame
        _formFrame = new PanelContainer();
        _formFrame.AddThemeStyleboxOverride("panel", Frame(new Color(0.45f, 0.68f, 1f, 0.55f)));
        _center.RemoveChild(_box);
        _formFrame.AddChild(_box);
        _center.AddChild(_formFrame);
        _formStatus.Visible = false;
        Resized += LayoutForm;
        LayoutForm();
    }

    private void LayoutForm()
    {
        Vector2 screen = GetViewportRect().Size;
        if (screen.Y <= 0)
            return;
        float unit = screen.Y / 100f;
        Hud.LoadingCover.PlaceLogo(_logo, screen);
        _formTheme.DefaultFontSize = Hud.MenuStyle.FontPixels((int)(unit * 2.4f), Hud.LoadingCover.PixelFont);
        _formTheme.SetFontSize("font_size", "Button", Hud.MenuStyle.FontPixels((int)(unit * 3.2f), Hud.LoadingCover.HeadingFont));
        _box.CustomMinimumSize = new Vector2(Math.Max(440f, unit * 52f), 0);
        _box.AddThemeConstantOverride("separation", Math.Max(12, (int)(unit * 1.4f)));
        _button.CustomMinimumSize = new Vector2(0, Math.Max(40f, unit * 6f));
        foreach (LineEdit field in new[] { _host, _port, _name })
            field.CustomMinimumSize = new Vector2(0, Math.Max(31f, unit * 4.4f));
        ((StyleBox)_formFrame.GetThemeStylebox("panel")).SetContentMarginAll(Math.Max(16, (int)(unit * 3f)));
        if (_failure != null)
            LayoutFailure(unit);
    }

    private PanelContainer _formFrame; // the frame around the fields
    private PanelContainer _failure; // the failure panel, while shown
    private Label _failureTitle, _failureText, _failureDetail;
    private Button _retry, _exit;

    // A dark, nearly opaque box with a thin border: the form's frame, the failure panel's and the between-rounds panel's.
    internal static StyleBoxFlat Frame(Color border)
    {
        var box = new StyleBoxFlat { BgColor = new Color(0.05f, 0.055f, 0.07f, 0.94f), BorderColor = border };
        box.SetBorderWidthAll(2);
        return box;
    }

    /// <summary>
    /// A failed or lost connection: over the loading picture, a panel half the screen wide says what went wrong and what to do, the server's own words
    /// under it in grey, with Try reconnect (Enter) and, for the launcher's start, Exit, else Back to the fields (Esc). Try reconnect is left out when the
    /// same try would fail the same way.
    /// </summary>
    private void ShowFailure(JoinFailure failure)
    {
        ShowPanel(failure.Title, failure.Text, failure.Detail);
        _retry.Text = Tx.try_reconnect.Text;
        _retry.Visible = failure.CanRetry;
        _exit.Text = App.Instance.Args.FixedTarget ? Tx.exit.Text : Tx.back.Text;
        _retry.Pressed += Retry;
        _exit.Pressed += Leave;
        (failure.CanRetry ? _retry : _exit).CallDeferred(Control.MethodName.GrabFocus); // Enter presses it
    }

    private static bool _rendererWarned; // once a run, not after every lost connection
    private bool _warning; // the panel is the renderer's warning

    /// <summary>
    /// Without Vulkan, Direct3D 12 or Metal the engine silently falls back to OpenGL (its Compatibility renderer), on which some of the game's shaders do
    /// not compile and the lighting is wrong: the panel says so and what to try, before any connection is made. A scripted run and
    /// the map editor (its start is a small window) only log it.
    /// </summary>
    private void WarnOfRenderer(ClientArgs args, bool editorStarts)
    {
        if (_rendererWarned || DisplayServer.GetName() == "headless" || RenderingServer.GetCurrentRenderingMethod() != "gl_compatibility")
            return;
        _rendererWarned = true;
        string[] driver = OS.GetVideoAdapterDriverInfo();
        string card = $"{RenderingServer.GetVideoAdapterName()}, driver {(driver.Length > 1 ? driver[1] : "unknown")}, OpenGL {RenderingServer.GetVideoAdapterApiVersion()}";
        GD.PushWarning("[anomaly] unsupported renderer: OpenGL (Compatibility); the picture will be wrong. " + card);
#if ANOMALY_EDITOR
        editorStarts |= args.Editor;
#endif
        if (args.Automated || editorStarts)
            return;
        _warning = true;
        Anomaly.Core.DmShim.TextKey steps = OS.GetName() switch
        {
            "Windows" => Tx.install_the_newest_graphics_driver,
            "Linux" => Tx.install_your_cards_vulkan_driver,
            _ => Tx.install_all_system_updates,
        };
        ShowPanel(Tx.graphics_not_supported.Text, Loc.T(Tx.the_game_needs_vulkan, Loc.T(steps)), card);
        // a long text: wide, and in the middle of the screen, over the logo
        (_failure.AnchorLeft, _failure.AnchorRight) = (0.12f, 0.88f);
        _failure.AnchorTop = _failure.AnchorBottom = 0.5f;
        _failure.GrowVertical = GrowDirection.Both;
        _failureText.HorizontalAlignment = HorizontalAlignment.Left;
        _retry.Text = Tx.play_anyway.Text;
        _exit.Text = Tx.exit.Text;
        _retry.Pressed += ContinueAnyway;
        _exit.Pressed += () => App.Instance.Quit(0);
        _exit.CallDeferred(Control.MethodName.GrabFocus);
    }

    // The warning was read: the fields, or the start that waited for it.
    private void ContinueAnyway()
    {
        _warning = false;
        _failure.QueueFree();
        _failure = null;
        _loading.BarVisible = true; // for the connection's loading screen
        Reset();
    }

    // The panel over the loading picture with its two buttons, for the caller to name and connect.
    private void ShowPanel(string title, string text, string detail)
    {
        ShowLoading(Tx.anomaly_station.Text, Hud.LoadingCover.GamePicture);
        _loading.BarVisible = false;
        _loading.Status = string.Empty;
        _failure?.QueueFree();
        StyleBoxFlat box = Frame(new Color(1f, 0.45f, 0.4f, 0.55f));
        _failure = new PanelContainer { Theme = _formTheme, AnchorLeft = 0.25f, AnchorRight = 0.75f, AnchorTop = 0.42f, AnchorBottom = 0.42f, GrowVertical = GrowDirection.End };
        _failure.AddThemeStyleboxOverride("panel", box);
        var column = new VBoxContainer();
        _failureTitle = new Label { Text = title, HorizontalAlignment = HorizontalAlignment.Center };
        _failureTitle.AddThemeFontOverride("font", Hud.LoadingCover.HeadingFont);
        _failureTitle.AddThemeColorOverride("font_color", new Color(1f, 0.55f, 0.5f));
        _failureText = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center };
        _failureText.AddThemeColorOverride("font_color", new Color(0.92f, 0.95f, 1f));
        _failureDetail = new Label { Text = detail, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center, Visible = detail.Length > 0 };
        _failureDetail.AutoTranslateMode = AutoTranslateModeEnum.Disabled; // in the language already, and it may hold what an admin typed
        _failureDetail.AddThemeColorOverride("font_color", new Color(0.6f, 0.63f, 0.7f));
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _retry = new Button();
        _exit = new Button();
        buttons.AddChild(_retry);
        buttons.AddChild(_exit);
        foreach (Control part in new Control[] { _failureTitle, _failureText, _failureDetail, buttons })
            column.AddChild(part);
        _failure.AddChild(column);
        AddChild(_failure);
        LayoutFailure(GetViewportRect().Size.Y / 100f);
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void LayoutFailure(float unit)
    {
        int margin = Math.Max(16, (int)(unit * 3f));
        var box = (StyleBoxFlat)_failure.GetThemeStylebox("panel");
        box.SetContentMarginAll(margin);
        ((VBoxContainer)_failure.GetChild(0)).AddThemeConstantOverride("separation", Math.Max(10, (int)(unit * 1.6f)));
        _failureTitle.AddThemeFontSizeOverride("font_size", Hud.MenuStyle.FontPixels((int)(unit * 4.6f), Hud.LoadingCover.HeadingFont));
        _failureText.AddThemeFontSizeOverride("font_size", Hud.MenuStyle.FontPixels((int)(unit * (_warning ? 1.9f : 2.6f)), Hud.LoadingCover.PixelFont));
        _failureDetail.AddThemeFontSizeOverride("font_size", Hud.MenuStyle.FontPixels((int)(unit * 1.9f), Hud.LoadingCover.PixelFont));
        foreach (Button button in new[] { _retry, _exit })
            button.CustomMinimumSize = new Vector2(Math.Max(140f, unit * 22f), Math.Max(40f, unit * 6f));
        ((HBoxContainer)_exit.GetParent()).AddThemeConstantOverride("separation", margin);
    }

    private void Retry()
    {
        if (App.Instance.LastTarget is not { } last || !ClientArgs.TryParsePort(last.Port, out int port))
            return;
        _failure.QueueFree();
        _failure = null;
        Begin(last.Host, port, last.Name);
    }

    // Exit for the launcher's start (it has no fields to go back to); else Back to the fields, still filled in.
    private void Leave()
    {
        if (App.Instance.Args.FixedTarget)
        {
            App.Instance.Quit(0);
            return;
        }
        _failure.QueueFree();
        _failure = null;
        Reset();
        ShowStatus(string.Empty, false);
        _button.CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_failure != null && !_warning && e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            Leave();
        }
    }

    /// <summary>
    /// The loading screen (the owner, 2026-11-18; <see cref="Hud.LoadingCover"/>) in place of the fields. The game shows it from Connect until the
    /// game's scene has loaded the world under the same look, and gives way to the failure panel when the connection fails. The map editor, which makes no
    /// connection, shows nothing else while the game's world starts for its map, in a small window in the middle of the screen: at the program's
    /// start (App.TakeFirstWindow), and for another map opened later (App.TakeSplashWindow). Each has its picture: the editor's own, the game's
    /// lobby picture.
    /// </summary>
    private void ShowLoading(string title, string picture)
    {
        GetNode<Control>("Center").Visible = false;
        if (_loading != null)
        {
            _loading.Visible = true;
            return;
        }
        _loading = new Hud.LoadingCover(title, picture);
        AddChild(_loading);
    }
}
