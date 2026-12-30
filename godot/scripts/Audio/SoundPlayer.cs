using System.Linq;
using System.Globalization;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Audio;
using Anomaly.Protocol;

namespace Anomaly.Client.Audio;

/// <summary>
/// The client's sound playback (M4b audio slice 3; protocol.md section 22, apps.md 2.20): the replica's sound events go through
/// the engine-free <see cref="SoundMixer"/> (channels, stealing, decibels, pitch) and its commands run on a pool of 32
/// <see cref="AudioStreamPlayer3D"/> (positional) and 8 <see cref="AudioStreamPlayer"/> (centred).
/// <list type="bullet">
/// <item><description>tg's volume is the whole attenuation (BYOND adds no falloff of its own to tg's sounds: tg sets
/// <c>falloff = max_distance</c> and every listener is inside it): the 3D players have no attenuation (<c>Disabled</c>, no max
/// distance, no distance filter, no doppler); they only pan, from the current Camera3D (the first-person view, DV36).</description></item>
/// <item><description>A positional sound sits at its tile's centre at ear height; a positional voice told it has no tile plays at
/// the listener (just in front of the camera, so that it pans centred).</description></item>
/// <item><description>Two buses made here under Master: <c>Sfx</c> and <c>SfxMuffled</c> (a low-pass). A voice whose max(muffle,
/// occlusion) reaches the threshold goes through the muffled one (DV37, DV39).</description></item>
/// <item><description>D296: a voice with tg's environment (the listener's area's <c>sound_environment</c>) plays through that
/// environment's copy of its bus with a reverb (<see cref="ReverbPresets"/>), all made up front; a hard limiter on Master.</description></item>
/// </list>
/// </summary>
public partial class SoundPlayer : Node
{
    public const string SfxBus = "Sfx";
    public const string MuffledBus = "SfxMuffled";

    /// <summary>The client's own interface sounds (the Esc menu, the lobby): the Settings' interface volume.</summary>
    public const string UiBus = "Ui";
    public const float DefaultCutoffHz = 900f;

    private readonly AudioStreamPlayer3D[] _positional = new AudioStreamPlayer3D[SoundMixer.DefaultPositionalVoices];
    private readonly AudioStreamPlayer[] _centred = new AudioStreamPlayer[SoundMixer.DefaultCentredVoices];
    private readonly int[] _positionalGen = new int[SoundMixer.DefaultPositionalVoices];
    private readonly int[] _centredGen = new int[SoundMixer.DefaultCentredVoices];
    private readonly double[] _positionalAt = new double[SoundMixer.DefaultPositionalVoices];
    private readonly double[] _centredAt = new double[SoundMixer.DefaultCentredVoices];
    private ReplicaWorld _replica;
    private Func<Camera3D> _camera;
    private readonly List<AudioEffectLowPassFilter> _lowPasses = new();
    private readonly Dictionary<byte, List<AudioEffectReverb>> _reverbs = new();
    private float _masterVolume = 1f;
    private bool _muted;
    private float _cutoffHz = DefaultCutoffHz;
    private bool _reverb = true;
    private float _wetScale = ReverbPresets.DefaultWetScale;

    public SoundLibrary Library { get; private set; }

    public SoundMixer Mixer { get; private set; }

    /// <summary>Plays whose file could not be loaded.</summary>
    public long Missing => Mixer?.MissingPlays ?? 0;

    /// <summary>Voices that started playing a loaded file.</summary>
    public long VoicesStarted { get; private set; }

    /// <summary>0 to 1, the Master bus.</summary>
    public float MasterVolume
    {
        get => _masterVolume;
        set
        {
            _masterVolume = Math.Clamp(value, 0f, 1f);
            ApplyMaster();
        }
    }

    public bool Muted
    {
        get => _muted;
        set
        {
            _muted = value;
            ApplyMaster();
        }
    }

    /// <summary>k of DV39 (volume x (1 - k x occlusion)); the playing voices follow at once.</summary>
    public float OcclusionFactor
    {
        get => Mixer.OcclusionFactor;
        set
        {
            if (Mixer.OcclusionFactor == value) return;
            Mixer.OcclusionFactor = value;
            Run(Mixer.Refresh());
        }
    }

    /// <summary>max(muffle, occlusion) from which a voice goes through the low-pass.</summary>
    public float MuffleThreshold
    {
        get => Mixer.MuffleThreshold;
        set
        {
            if (Mixer.MuffleThreshold == value) return;
            Mixer.MuffleThreshold = value;
            Run(Mixer.Refresh());
        }
    }

    /// <summary>The low-pass cutoff of the muffled bus.</summary>
    public float CutoffHz
    {
        get => _cutoffHz;
        set
        {
            _cutoffHz = Math.Clamp(value, 100f, 20000f);
            foreach (AudioEffectLowPassFilter lowPass in _lowPasses)
                lowPass.CutoffHz = _cutoffHz;
        }
    }

    /// <summary>D296: the area reverbs on; off plays every voice dry.</summary>
    public bool Reverb
    {
        get => _reverb;
        set
        {
            if (_reverb == value) return;
            _reverb = value;
            Run(Mixer.Refresh());
        }
    }

    /// <summary>D296: the presets' wet levels are multiplied by this (<see cref="ReverbPresets.DefaultWetScale"/>).</summary>
    public float ReverbWetScale
    {
        get => _wetScale;
        set
        {
            _wetScale = Math.Clamp(value, 0f, 2f);
            foreach ((byte environment, List<AudioEffectReverb> effects) in _reverbs)
                foreach (AudioEffectReverb effect in effects)
                    effect.Wet = ReverbPresets.For(environment, _wetScale)?.Wet ?? 0f;
        }
    }

    /// <summary>The Settings' volumes (DV226): every game sound, each kind of sound and the interface's own sounds, 0 to 1.</summary>
    public void SetVolumes(float master, float effects, float ambience, float buzz, float music, float ui)
    {
        Mixer.MasterGain = Math.Clamp(master, 0f, 1f);
        Mixer.SetGain(SoundCategory.Effects, effects);
        Mixer.SetGain(SoundCategory.Ambience, ambience);
        Mixer.SetGain(SoundCategory.Buzz, buzz);
        Mixer.SetGain(SoundCategory.Music, music);
        _musicVolume = Math.Clamp(music, 0f, 1f);
        ApplyInternetVolume();
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(UiBus), SoundMixer.LinearToDb(Mixer.MasterGain * Math.Clamp(ui, 0f, 1f)));
        Run(Mixer.Refresh());
    }

    /// <summary>Builds the library, the mixer, the buses and the players; call once, before it enters the tree's process loop.</summary>
    public void Bind(ReplicaWorld replica, Func<Camera3D> camera)
    {
        _replica = replica;
        _camera = camera;
        Library = new SoundLibrary();
        Mixer = new SoundMixer(_positional.Length, _centred.Length, Library.Facts);
        // The mixer's thread is kept out while the buses are made: the engine's add_bus and set_bus_send take no lock of their own, and a mixer
        // that walked the list as a bus was added to it stopped the client at its start with "Index p_index = 3 is out of bounds (size() = 0)",
        // the more readily the busier the machine (the owner, 2026-11-18).
        AudioServer.Lock();
        try
        {
            BuildBuses();
        }
        finally
        {
            AudioServer.Unlock();
        }
        // DEVIATION(DV36): the voices pan from the first-person camera, not by the map's axes as BYOND does; tg's volume is the
        // whole attenuation (no falloff, filter or doppler of Godot's).
        for (int i = 0; i < _positional.Length; i++)
        {
            var p = new AudioStreamPlayer3D
            {
                Name = "Voice3D" + i,
                AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.Disabled,
                MaxDistance = 0f, // 0: no limit
                AttenuationFilterDb = 0f, // no distance low-pass
                DopplerTracking = AudioStreamPlayer3D.DopplerTrackingEnum.Disabled,
                EmissionAngleEnabled = false,
                PanningStrength = 1f,
                Bus = SfxBus,
            };
            AddChild(p);
            _positional[i] = p;
        }
        for (int i = 0; i < _centred.Length; i++)
        {
            var p = new AudioStreamPlayer { Name = "Voice" + i, Bus = SfxBus };
            AddChild(p);
            _centred[i] = p;
        }
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"[anomaly] audio: {_positional.Length} positional and {_centred.Length} centred voices, driver {AudioServer.GetDriverName()}, index {Library.IndexCount} files at {Library.Root}"));
    }

    // DV1070: the track of tg's Play Internet Sound, one at a time, centred, at the music volume
    private AudioStreamPlayer _internet;
    private float _internetVolume = 1f;
    private float _musicVolume = 1f;

    /// <summary>
    /// Plays the Ogg Vorbis track the server sent for tg's Play Internet Sound at <paramref name="volume"/> (0 to 1, the player's own admin music
    /// volume), instead of any track that plays. A file the engine cannot decode plays nothing.
    /// </summary>
    public void PlayInternet(byte[] ogg, float volume)
    {
        AudioStreamOggVorbis stream = ogg == null ? null : AudioStreamOggVorbis.LoadFromBuffer(ogg);
        if (stream == null)
        {
            GD.PushWarning("[anomaly] the internet sound the server sent could not be decoded");
            return;
        }

        if (_internet == null)
        {
            _internet = new AudioStreamPlayer { Name = "Internet" };
            AddChild(_internet);
        }

        _internet.Stop();
        _internet.Stream = stream;
        _internetVolume = Math.Clamp(volume, 0f, 1f);
        ApplyInternetVolume();
        _internet.Play();
    }

    /// <summary>Stops the internet sound (tg's stop_music).</summary>
    public void StopInternet()
    {
        _internet?.Stop();
        if (_internet != null)
            _internet.Stream = null;
    }

    private void ApplyInternetVolume()
    {
        if (_internet != null && Mixer != null)
            _internet.VolumeDb = SoundMixer.LinearToDb(Mixer.MasterGain * _musicVolume * _internetVolume);
    }

    /// <summary>Starts playing the replica's sounds; call after <see cref="SetVolumes"/>: subscribing plays the join tick's kept sounds at once (the lobby music).</summary>
    public void Listen() => _replica.SoundsReceived += OnSounds;

    public override void _ExitTree()
    {
        if (_replica != null)
            _replica.SoundsReceived -= OnSounds;
    }

    /// <summary>The smoke line (the headless Dummy driver mixes nothing: the check is the bookkeeping).</summary>
    public string SmokeLine() => string.Create(CultureInfo.InvariantCulture,
        $"[anomaly] audio: events {Mixer?.Events ?? 0} voices {VoicesStarted} missing {Missing} (active {Mixer?.ActiveVoices ?? 0}, stolen {Mixer?.Stolen ?? 0}, expired {Mixer?.Expired ?? 0}, files {Library?.LoadedFiles ?? 0}, driver {AudioServer.GetDriverName()})");

    private void BuildBuses()
    {
        if (AudioServer.GetBusIndex(SfxBus) < 0)
        {
            AudioServer.AddBus();
            int i = AudioServer.BusCount - 1;
            AudioServer.SetBusName(i, SfxBus);
            AudioServer.SetBusSend(i, "Master");
        }
        if (AudioServer.GetBusIndex(UiBus) < 0)
        {
            AudioServer.AddBus();
            int ui = AudioServer.BusCount - 1;
            AudioServer.SetBusName(ui, UiBus);
            AudioServer.SetBusSend(ui, "Master");
        }
        int muffled = AudioServer.GetBusIndex(MuffledBus);
        if (muffled < 0)
        {
            AudioServer.AddBus();
            muffled = AudioServer.BusCount - 1;
            AudioServer.SetBusName(muffled, MuffledBus);
            AudioServer.SetBusSend(muffled, "Master");
            AudioServer.AddBusEffect(muffled, new AudioEffectLowPassFilter { CutoffHz = _cutoffHz });
        }
        if (AudioServer.GetBusEffectCount(muffled) > 0 && AudioServer.GetBusEffect(muffled, 0) is AudioEffectLowPassFilter lowPass)
        {
            lowPass.CutoffHz = _cutoffHz;
            _lowPasses.Add(lowPass);
        }
        // the environments' buses up front: a bus added while voices play stalls the mixer
        for (byte environment = 1; environment <= ReverbPresets.Count; environment++)
        {
            EnvironmentBus(SfxBus, environment, false);
            EnvironmentBus(MuffledBus, environment, true);
        }
        // a hard limiter on Master: many loud sounds with their reverb tails (a supermatter's zaps) clipped into crackle
        bool limited = false;
        for (int e = 0; e < AudioServer.GetBusEffectCount(0); e++)
            limited |= AudioServer.GetBusEffect(0, e) is AudioEffectHardLimiter;
        if (!limited)
            AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -0.3f, PreGainDb = 0f });
        ApplyMaster();
    }

    // The voice's bus: Sfx or SfxMuffled, or their copy with the voice's environment's reverb (D296).
    private string BusOf(VoiceCommand c)
    {
        string bus = c.Muffled ? MuffledBus : SfxBus;
        if (!_reverb || ReverbPresets.For(c.Environment, _wetScale) == null)
            return bus;
        return bus + "Env" + c.Environment;
    }

    private void EnvironmentBus(string bus, byte environment, bool muffled)
    {
        string name = bus + "Env" + environment;
        if (AudioServer.GetBusIndex(name) >= 0 || ReverbPresets.For(environment, _wetScale) is not ReverbSettings r)
            return;
        AudioServer.AddBus();
        int i = AudioServer.BusCount - 1;
        AudioServer.SetBusName(i, name);
        AudioServer.SetBusSend(i, "Master");
        if (muffled)
        {
            var lowPass = new AudioEffectLowPassFilter { CutoffHz = _cutoffHz };
            AudioServer.AddBusEffect(i, lowPass);
            _lowPasses.Add(lowPass);
        }
        var reverb = new AudioEffectReverb
        {
            RoomSize = r.RoomSize,
            Damping = r.Damping,
            Spread = 1f,
            Hipass = 0f,
            Dry = 1f,
            Wet = r.Wet,
            PredelayMsec = r.PredelayMsec,
            PredelayFeedback = 0f,
        };
        AudioServer.AddBusEffect(i, reverb);
        if (!_reverbs.TryGetValue(environment, out List<AudioEffectReverb> effects))
            _reverbs[environment] = effects = new List<AudioEffectReverb>();
        effects.Add(reverb);
    }

    private void ApplyMaster()
    {
        AudioServer.SetBusVolumeDb(0, SoundMixer.LinearToDb(_masterVolume));
        AudioServer.SetBusMute(0, _muted);
    }

    private void OnSounds(IReadOnlyList<SoundEvent> events)
    {
        using var probe = Anomaly.Client.Dev.FrameProbe.Scope("net/OnSounds");
        if (PlayedAlready != null)
            events = events.Where(e => !PlayedAlready(e)).ToList();
        Run(Mixer.Apply(AchievementSounds.Apply(events, AchievementSound), App.NowSeconds, Listener()));
    }

    /// <summary>DV2044: whether a sound of the server's was played already, by <see cref="PlayShot"/>; asked once of each.</summary>
    public Func<SoundEvent, bool> PlayedAlready { get; set; }

    /// <summary>DV2044: the sound of an own round as it is fired, as the server said that the shooter hears it.</summary>
    public void PlayShot(GunReadyMessage gun) => PlayNow(new SoundEvent
    {
        Kind = SoundKind.Play, File = gun.Sound, Volume = gun.Volume, Muffle = gun.Muffle, Environment = gun.Environment, Frequency = gun.Vary ? RandomFrequency() : 0,
    });

    /// <summary>The Settings' achievement sound (tg's sound_achievement), played for the server's achievement sounds.</summary>
    public string AchievementSound { get; set; }

    /// <summary>
    /// A sound of the client's own, heard by the player alone (DV586: the own swing's whoosh): a centred play on any free channel at tg's
    /// <paramref name="volume"/> (0 to 100) with tg's vary (get_rand_frequency, 32000 to 55000) unless <paramref name="vary"/> is false, through
    /// the mixer as the server's sounds go.
    /// </summary>
    public void PlayOwn(string file, float volume, bool vary = true)
        => PlayNow(new SoundEvent { Kind = SoundKind.Play, File = file, Volume = (byte)Math.Clamp(volume * 2f, 0f, 200f), Frequency = vary ? RandomFrequency() : 0 });

    private static float RandomFrequency() => Random.Shared.Next(32000, 55001);

    private void PlayNow(SoundEvent play)
    {
        if (Mixer != null)
            Run(Mixer.Apply(new[] { play }, App.NowSeconds, Listener()));
    }

    // tg's playsound: SOUND_RANGE, SOUND_FALLOFF_EXPONENT and its min_volume
    private const float SoundRange = 15f, FalloffExponent = 2.5f, MinVolume = 3f;

    /// <summary>
    /// A sound of the client's own from a tile (a flickering lamp's tick, kept in step with the lamp's drawn glow): tg's playsound falloff
    /// for the listener (<paramref name="volume"/> 0 to 100 at the source, none past SOUND_RANGE or on another level), on
    /// <paramref name="channel"/> (above tg's 1024, so it never takes a sound of the server's), through the mixer as the server's sounds go.
    /// </summary>
    // shortcut: no occlusion or pressure muffle (the server works those out); fine for a quiet tick near its lamp, add them if one carries far
    public void PlayAt(string file, float volume, int x, int y, int z, ushort channel, float pitch = 0f)
    {
        if (Mixer == null || Listener() is not ListenerTile listener || listener.Z != z)
            return;
        float dx = x - listener.X, dy = y - listener.Y, distance = MathF.Sqrt(dx * dx + dy * dy);
        if (distance > SoundRange)
            return;
        float heard = volume - MathF.Pow(distance / SoundRange, 1f / FalloffExponent) * (volume - MinVolume);
        var play = new SoundEvent
        {
            Kind = SoundKind.Play, Channel = channel, File = file, Volume = (byte)Math.Clamp(heard * 2f, 0f, 200f),
            Positional = true, X = (byte)Math.Clamp(x, 0, 255), Y = (byte)Math.Clamp(y, 0, 255), Z = z, Frequency = pitch,
        };
        Run(Mixer.Apply(new[] { play }, App.NowSeconds, listener));
    }

    /// <summary>The client's own sound on <paramref name="channel"/> (<see cref="PlayAt"/>) dies away over <paramref name="seconds"/> instead of stopping dead.</summary>
    public void FadeOwn(ushort channel, float seconds)
    {
        if (Mixer == null || !Mixer.TryGetChannel(channel, out VoiceRef v))
            return;
        if (v.Pool == VoicePool.Positional && _positional[v.Index] is { Playing: true, Stream: not null } from && from.VolumeDb > SoundMixer.SilentDb)
        {
            var fading = new AudioStreamPlayer3D
            {
                Name = "FadingOwn", Stream = from.Stream, Bus = from.Bus, VolumeDb = from.VolumeDb, PitchScale = from.PitchScale,
                AttenuationModel = from.AttenuationModel, MaxDistance = from.MaxDistance, AttenuationFilterDb = from.AttenuationFilterDb,
                DopplerTracking = from.DopplerTracking, EmissionAngleEnabled = false, PanningStrength = from.PanningStrength,
            };
            AddChild(fading);
            fading.GlobalPosition = from.GlobalPosition;
            fading.Play(from.GetPlaybackPosition());
            Tween tween = CreateTween();
            tween.TweenMethod(Callable.From<float>(g => fading.VolumeDb = SoundMixer.LinearToDb(g)), Mathf.DbToLinear(from.VolumeDb), 0f, seconds);
            tween.TweenCallback(Callable.From(fading.QueueFree));
        }
        Run(Mixer.Apply(new[] { new SoundEvent { Kind = SoundKind.Stop, Channel = channel } }, App.NowSeconds, Listener()));
    }

    public override void _Process(double delta)
    {
        using var frameProbe = Anomaly.Client.Dev.FrameProbe.Scope("SoundPlayer._Process");
        if (Mixer == null) return;
        double now = App.NowSeconds;
        // A one-shot the player finished on its own frees its voice (a frame after its start at least: Play() is not instant).
        foreach (VoiceRef v in Mixer.Active().ToList())
        {
            if (_parked.TryGetValue(v, out var held))
            {
                if (now - held.At > ParkSeconds)
                {
                    _parked.Remove(v);
                    Mixer.Missing(v, held.Start.Generation);
                }
                continue;
            }
            bool playing = v.Pool == VoicePool.Positional ? _positional[v.Index].Playing : _centred[v.Index].Playing;
            double at = v.Pool == VoicePool.Positional ? _positionalAt[v.Index] : _centredAt[v.Index];
            if (!playing && now - at > 0.2)
                Mixer.Finished(v, Gen(v));
        }
        Run(Mixer.Expire(now));
        // Positional voices with no tile follow the listener.
        Camera3D camera = _camera?.Invoke();
        if (camera == null) return;
        foreach (VoiceRef v in Mixer.Active())
            if (v.Pool == VoicePool.Positional && !Mixer.Voice(v).Positional)
                _positional[v.Index].GlobalPosition = AtListener(camera);
    }

    private ListenerTile? Listener()
    {
        Camera3D camera = _camera?.Invoke();
        if (camera == null) return null;
        Vector3 p = camera.GlobalPosition;
        return new ListenerTile(p.X / TileSpace.TileSize + 0.5f, -p.Z / TileSpace.TileSize + 0.5f,
            (int)Math.Floor(p.Y / TileSpace.LevelHeight) + 1);
    }

    private static Vector3 AtListener(Camera3D camera) =>
        camera.GlobalPosition - camera.GlobalTransform.Basis.Z * 0.05f;

    private static Vector3 TilePosition(int x, int y, int z) =>
        new(TileSpace.WorldX(x), TileSpace.WorldY(z) + TileSpace.EyeHeight, TileSpace.WorldZ(y));

    private int Gen(VoiceRef v) => v.Pool == VoicePool.Positional ? _positionalGen[v.Index] : _centredGen[v.Index];

    // Protocol 119: the starts of a server sound (a jukebox's uploaded track) whose file has not arrived, by voice. The file comes on the Media channel,
    // which is not ordered against the sounds, so the voice stays the mixer's until the file starts it, a later command on the voice drops it, or
    // ParkSeconds pass (the file never came: the play counts as missing). The last change of the voice is applied after the start.
    private readonly Dictionary<VoiceRef, (VoiceCommand Start, VoiceCommand? Change, double At)> _parked = new();
    private const double ParkSeconds = 30;

    /// <summary>A server sound arrived and the library holds it (protocol 119): the starts that waited for it play now.</summary>
    public void ServerSoundArrived(string path)
    {
        if (Mixer == null)
            return;
        foreach (VoiceRef v in _parked.Where(p => p.Value.Start.File == path).Select(p => p.Key).ToList())
        {
            _parked.Remove(v, out var held);
            AudioStream stream = Library.Get(held.Start.File, held.Start.Repeat);
            if (stream == null)
            {
                Mixer.Missing(v, held.Start.Generation);
                continue;
            }
            Start(held.Start, stream, held.Start.FromSeconds);
            if (held.Change is VoiceCommand change)
                Change(change);
        }
    }

    private void Run(IReadOnlyList<VoiceCommand> commands)
    {
        // The list is the mixer's own: a missing file below must not call into the mixer while it is read.
        List<VoiceCommand> missing = null;
        foreach (VoiceCommand c in commands)
        {
            switch (c.Op)
            {
                case VoiceOp.Start:
                    _parked.Remove(c.Voice);
                    AudioStream stream = Library.Get(c.File, c.Repeat);
                    if (stream == null && Library.Awaits(c.File))
                    {
                        StopPlayer(c.Voice);
                        _parked[c.Voice] = (c, null, App.NowSeconds);
                        break;
                    }
                    if (stream == null)
                    {
                        StopPlayer(c.Voice);
                        (missing ??= new List<VoiceCommand>()).Add(c);
                        break;
                    }
                    Start(c, stream, c.FromSeconds);
                    break;
                case VoiceOp.Change:
                    if (_parked.TryGetValue(c.Voice, out var parked))
                        _parked[c.Voice] = (parked.Start, c, parked.At);
                    else
                        Change(c);
                    break;
                case VoiceOp.Stop:
                    _parked.Remove(c.Voice);
                    if (FadesOut(c.Channel))
                        FadeOut(c.Voice);
                    StopPlayer(c.Voice);
                    break;
                case VoiceOp.Move:
                    if (_parked.Remove(c.From, out var waiting))
                    {
                        // the sound moves on before its file came: it waits on its new voice (the move carries the sound's whole state)
                        StopPlayer(c.From);
                        _parked[c.Voice] = (c, null, waiting.At);
                        break;
                    }
                    AudioStream moving = StreamOf(c.From);
                    float at = PositionOf(c.From);
                    StopPlayer(c.From);
                    if (moving == null)
                    {
                        (missing ??= new List<VoiceCommand>()).Add(c);
                        break;
                    }
                    Start(c, moving, at);
                    VoicesStarted--; // the same sound going on
                    break;
            }
        }
        if (missing != null)
            foreach (VoiceCommand c in missing)
                Mixer.Missing(c.Voice, c.Generation);
    }

    private void Start(VoiceCommand c, AudioStream stream, float from)
    {
        VoicesStarted++;
        double now = App.NowSeconds;
        if (c.Voice.Pool == VoicePool.Positional)
        {
            AudioStreamPlayer3D p = _positional[c.Voice.Index];
            p.Stop();
            p.Stream = stream;
            _positionalGen[c.Voice.Index] = c.Generation;
            _positionalAt[c.Voice.Index] = now;
            Apply3D(p, c);
            p.Play(from);
        }
        else
        {
            AudioStreamPlayer p = _centred[c.Voice.Index];
            if (FadesOut(c.Channel))
                FadeOut(c.Voice); // the channel's last sound, which this one replaces
            p.Stop();
            p.Stream = stream;
            _centredGen[c.Voice.Index] = c.Generation;
            _centredAt[c.Voice.Index] = now;
            p.VolumeDb = c.VolumeDb;
            p.PitchScale = c.Pitch;
            p.Bus = BusOf(c);
            p.Play(from);
            // DEVIATION(DV244): a lobby track fades in (a volume change inside the fade is overridden by it, shortcut).
            if (c.Channel == SoundMixer.ChannelLobby && from == 0f)
            {
                p.VolumeDb = SoundMixer.SilentDb;
                float target = Mathf.DbToLinear(c.VolumeDb);
                int gen = c.Generation;
                CreateTween().TweenMethod(Callable.From<float>(g =>
                {
                    if (_centredGen[c.Voice.Index] == gen) p.VolumeDb = SoundMixer.LinearToDb(g);
                }), 0f, target, LobbyFadeInSeconds);
            }
        }
    }

    private void Change(VoiceCommand c)
    {
        if (c.Voice.Pool == VoicePool.Positional)
            Apply3D(_positional[c.Voice.Index], c);
        else
        {
            AudioStreamPlayer p = _centred[c.Voice.Index];
            p.VolumeDb = c.VolumeDb;
            p.PitchScale = c.Pitch;
            p.Bus = BusOf(c);
        }
    }

    private void Apply3D(AudioStreamPlayer3D p, VoiceCommand c)
    {
        p.VolumeDb = c.VolumeDb;
        p.PitchScale = c.Pitch;
        p.Bus = BusOf(c);
        Camera3D camera = _camera?.Invoke();
        if (c.Positional)
            p.GlobalPosition = TilePosition(c.X, c.Y, c.Z);
        else if (camera != null)
            p.GlobalPosition = AtListener(camera);
    }

    /// <summary>D296 (DV228): how long an ambience track or an area buzz that tg cuts takes to fade out.</summary>
    public const float FadeOutSeconds = 4f; // the owner (2026-10-30): 1.5 s sounded abrupt

    private static bool FadesOut(ushort channel) => channel is SoundMixer.ChannelAmbience or SoundMixer.ChannelBuzz or SoundMixer.ChannelLobby;

    /// <summary>DV244: how long a lobby track takes to fade in.</summary>
    public const float LobbyFadeInSeconds = 3f;

    // DEVIATION(DV228): a cut ambience track or buzz goes on in a player of its own from where it was and fades out, instead of
    // stopping dead (tg replaces or stops the channel's sound at once).
    private void FadeOut(VoiceRef v)
    {
        if (v.Pool != VoicePool.Centred)
            return;
        AudioStreamPlayer from = _centred[v.Index];
        if (!from.Playing || from.Stream == null || from.VolumeDb <= SoundMixer.SilentDb)
            return;
        var fading = new AudioStreamPlayer { Name = "Fading", Stream = from.Stream, Bus = from.Bus, VolumeDb = from.VolumeDb, PitchScale = from.PitchScale };
        AddChild(fading);
        fading.Play(from.GetPlaybackPosition());
        float start = Mathf.DbToLinear(from.VolumeDb);
        Tween tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(g => fading.VolumeDb = SoundMixer.LinearToDb(g)), start, 0f, FadeOutSeconds);
        tween.TweenCallback(Callable.From(fading.QueueFree));
    }

    /// <summary>
    /// Moves the one-shot effects that still play without a place (sounds sent to the player himself, as tg's round-end song is) into
    /// players of their own under <paramref name="parent"/>, from where each was, each freed when it ends. BYOND keeps playing a client's
    /// sounds through world/Reboot's reconnect, and tg plays the round-end song just before it (ticker.dm:849); here the round's scene
    /// goes at once, so the game scene hands them over before it leaves.
    /// </summary>
    // DEVIATION(DV1378)
    public void CarryOver(Node parent)
    {
        if (Mixer == null || parent == null)
            return;
        foreach (VoiceRef v in Mixer.Active())
        {
            VoiceState state = Mixer.Voice(v);
            AudioStreamPlayer from = v.Pool == VoicePool.Centred ? _centred[v.Index] : null;
            if (from == null || state.Repeat || SoundMixer.CategoryOf(state.Channel) != SoundCategory.Effects || !from.Playing || from.Stream == null)
                continue;
            var carried = new AudioStreamPlayer { Name = "Carried", Stream = from.Stream, Bus = from.Bus, VolumeDb = from.VolumeDb, PitchScale = from.PitchScale };
            parent.AddChild(carried);
            carried.Finished += carried.QueueFree;
            carried.Play(from.GetPlaybackPosition());
        }
    }

    private void StopPlayer(VoiceRef v)
    {
        if (v.Pool == VoicePool.Positional)
        {
            _positional[v.Index].Stop();
            _positional[v.Index].Stream = null;
        }
        else
        {
            _centred[v.Index].Stop();
            _centred[v.Index].Stream = null;
        }
    }

    private AudioStream StreamOf(VoiceRef v) => v.Pool == VoicePool.Positional ? _positional[v.Index].Stream : _centred[v.Index].Stream;

    private float PositionOf(VoiceRef v) => v.Pool == VoicePool.Positional ? _positional[v.Index].GetPlaybackPosition() : _centred[v.Index].GetPlaybackPosition();
}
