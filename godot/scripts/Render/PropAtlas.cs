using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Client.Render;

/// <summary>
/// The shared picture atlas of the static props (scope 2i): tg's composed pictures packed into one texture (<see cref="AtlasBuilder"/>)
/// with the metrics texture the prop shader reads, and the one material every chunk's props and pieces use. A picture is composed
/// once (by <see cref="AppearanceTextures"/>, cached) and stored once; the textures are uploaded by <see cref="Flush"/> when entries were added.
/// The atlas has a largest size: past it a new picture is not given (as one whose icon is missing; <see cref="NoRoom"/>), and is asked for again
/// the next time.
/// </summary>
public sealed class PropAtlas
{
    private static readonly byte[] FourDirs = { ByondDir.South, ByondDir.East, ByondDir.North, ByondDir.West };

    private readonly AtlasBuilder _builder = new();
    private readonly AppearanceTextures _textures;
    private readonly Dictionary<(uint Index, bool Private, int Frames, bool Trim), (int Base, int Frames)> _pictures = new();
    private readonly Dictionary<(uint Index, bool Private, byte Dir, bool Trim), int> _facing = new();
    private readonly Dictionary<uint, int> _swatches = new();
    private readonly Dictionary<(uint Index, bool Private, int Width, int Height), int> _frames = new();
    private readonly Dictionary<(uint Index, bool Private, int Facing, bool Trim, bool Once), AtlasAnimation> _animations = new();
    private readonly Dictionary<(uint Index, bool Private, byte Dir, int Width, int Height), AtlasAnimation> _modelAnimations = new();
    private readonly Dictionary<(uint Index, bool Private, byte Dir, int Width, int Height), int> _liftedFrames = new();
    private Texture2DArray _atlasTexture;
    // With Vulkan (Forward+ or Mobile) and the render thread on the main one, the atlas is the RenderingDevice's own texture array: an added
    // picture uploads its rectangle alone, copied into its page on the GPU (Godot's Texture2DArray updates whole 16 MB layers only)
    private Rid _rdAtlas;
    private int _rdLayers;
    private Texture2DArrayRD _rdTexture;
    private ImageTexture _metricsTexture;
    private int _uploadedVersion = -1;
    private int _uploadedPages = -1, _uploadedMetricsRows = -1;

    public PropAtlas(AppearanceTextures textures)
    {
        _textures = textures;
        _builder.RoomForPages = HasRoomForPages;
        Use = new AtlasUse(_builder);
        // the see-through glass pixels are blended in a pass of their own (prop_glass.gdshader), which takes every parameter this one does
        _glass = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/prop_glass.gdshader") };
        var shader = GD.Load<Shader>("res://shaders/prop_atlas.gdshader");
        Material = new ShaderMaterial { Shader = shader, NextPass = _glass };
        Solid = new ShaderMaterial { Shader = shader };
        // The pod door's slab drops by the wall's height plus a hair (D119: the one setting, WorldScale.WallHeight).
        Set("wall_height", WorldScale.WallHeight);
        // D121: the scale items are drawn at (the planner scaled their ground offsets by the same setting).
        Set("item_scale", WorldScale.ItemScale);
    }

    /// <summary>The material of the prop and piece MultiMeshes with glass in them: they are drawn a second time for it.</summary>
    public ShaderMaterial Material { get; }

    /// <summary>The same without the glass pass, for the MultiMeshes that hold no glass: the second drawing would show nothing and costs as much as the first.</summary>
    public ShaderMaterial Solid { get; }

    private readonly ShaderMaterial _glass;

    /// <summary>Sets a parameter of the props' shader, on its glass pass too.</summary>
    public void Set(string name, Variant value)
    {
        Material.SetShaderParameter(name, value);
        Solid.SetShaderParameter(name, value);
        _glass.SetShaderParameter(name, value);
    }


    /// <summary>Entries so far.</summary>
    public int EntryCount => _builder.Entries.Count;

    /// <summary>Set when a picture found no room in the atlas; who wants to know clears it before asking for pictures.</summary>
    public bool NoRoom { get; set; }

    /// <summary>What of the atlas is in use, as the renderer marks it.</summary>
    public AtlasUse Use { get; }

    // Seconds between two lines of the atlas's figures in the log: ANOMALY_ATLAS_LOG=60 for one a minute; 0, as without it: only at half, three quarters and full.
    private static readonly double LogSeconds =
        double.TryParse(System.Environment.GetEnvironmentVariable("ANOMALY_ATLAS_LOG"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double seconds)
            ? seconds : 0;

    private readonly double _madeAt = Seconds;
    private double _loggedAt = Seconds;
    private int _toldQuarters = 1;
    private bool _tellFull;
    private (string Whole, string Kinds) _figures;
    private double _figuresAt;

    private static double Seconds => Time.GetTicksMsec() / 1000.0;

    /// <summary>
    /// The atlas's figures in two lines (<see cref="AtlasUse.Lines"/>), the first with the memory it takes on the card, all the video memory the client uses, and
    /// all composed pictures kept outside the atlas (those of people and moved things, and the originals of the atlas's own).
    /// </summary>
    public (string Whole, string Kinds) Figures()
    {
        if (_figures.Whole != null && Seconds - _figuresAt < 1) // (the dev menu asks every frame)
            return _figures;
        _figuresAt = Seconds;
        (string whole, string kinds) = Use.Lines(Seconds, PageLimit);
        const int PageMb = AtlasBuilder.AtlasWidth * AtlasBuilder.PageHeight * 4 >> 20;
        int layers = _rdAtlas.IsValid ? _rdLayers : Math.Max(_uploadedPages, 0);
        return _figures = ($"{whole}   on the card {layers * PageMb} MB of {Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / (1 << 20):0} MB   composed pictures {_textures.Compositor.CachedCount}", kinds);
    }

    /// <summary>Writes the figures to the log when the atlas reaches half, three quarters and all of its pages, and every <c>ANOMALY_ATLAS_LOG</c> seconds.</summary>
    public void StepLog()
    {
        int quarters = Math.Min(3, _builder.Pages.Count * 4 / PageLimit);
        bool more = quarters > _toldQuarters, due = LogSeconds > 0 && Seconds - _loggedAt >= LogSeconds;
        if (!more && !due && !_tellFull)
            return;
        _toldQuarters = Math.Max(_toldQuarters, quarters);
        _loggedAt = Seconds;
        string at = _tellFull ? "full" : more ? quarters == 2 ? "half its pages" : "three quarters of its pages" : "figures";
        _tellFull = false;
        (string whole, string kinds) = Figures();
        GD.Print($"[anomaly] prop atlas, {at}, {(Seconds - _madeAt) / 60:0} min after the map was built: {whole}   {kinds}");
    }

    private bool _toldFull;

    // Every picture comes in here: pictures that belong together, with consecutive ids from first, all of them or none.
    private bool TryAdd(IReadOnlyList<(Raster Image, int OriginX, int OriginY, Raster Mask)> pictures, bool trim, out int first, AtlasKind kind = AtlasKind.Flat)
    {
        first = _builder.AddAll(pictures, trim, kind);
        return Fits(first);
    }

    // Whether the atlas took what it answers with id; the first time it did not is told in the log.
    private bool Fits(int id)
    {
        if (id >= 0)
            return true;
        NoRoom = true;
        if (!_toldFull)
        {
            _toldFull = true;
            _tellFull = true; // (its figures too, after the frame's building)
            GD.PushWarning($"PropAtlas: the prop atlas is full ({_builder.Pages.Count} pages, {EntryCount} pictures); things keep the look they have when their new one finds no room."
                + (_builder.Pages.Count < PageLimit ? " The graphics card had no room for a larger one." : string.Empty));
        }
        return false;
    }

    private bool TryAdd(Raster image, int originX, int originY, bool trim, Raster mask, out int id) => TryAdd([(image, originX, originY, mask)], trim, out id);

    /// <summary>The atlas size in pixels.</summary>
    public Vector2I Size => new(AtlasBuilder.AtlasWidth, _builder.Height);

    /// <summary>
    /// The atlas ids of an appearance's pictures: <paramref name="frames"/> consecutive ids from <paramref name="baseId"/> (one for a
    /// still icon, four or eight by viewing direction in the shader's sector order). <paramref name="wantFrames"/> 1 composes the south
    /// picture only. <paramref name="trim"/> stores just the drawn pixels (a billboard); pieces keep the 32 x 32 square.
    /// </summary>
    public bool TryPicture(IAppearanceSource tables, TableRef appearance, bool wantFrames, bool trim, out int baseId, out int frames)
    {
        baseId = -1;
        frames = 1;
        if (appearance.IsNone)
            return false;
        int directions = wantFrames ? _textures.Directions(tables, appearance) : 1;
        int count = directions >= 8 ? 8 : directions >= 4 ? 4 : 1;
        var key = (appearance.Index, appearance.Private, count, trim);
        if (_pictures.TryGetValue(key, out var cached))
        {
            baseId = cached.Base;
            frames = cached.Frames;
            return baseId >= 0;
        }
        var rasters = new List<(Raster Image, int OriginX, int OriginY, Raster Mask)>(count);
        for (int k = 0; k < count; k++)
        {
            byte dir = count == 1 ? ByondDir.South : count == 4 ? FourDirs[k] : ByondDir.FrontClockwise[k];
            if (!_textures.TryGet(tables, appearance, dir, 0, out ComposedRaster raster, out _))
                return false; // an icon is missing or still loading: try again later, nothing cached
            (Raster image, Raster mask, int originX, int originY) = Square(raster, trim);
            rasters.Add((image, originX, originY, mask));
        }
        if (!TryAdd(rasters, trim, out baseId))
            return false;
        _pictures[key] = (baseId, count);
        frames = count;
        return true;
    }

    /// <summary>
    /// The atlas id of an appearance composed for ONE fixed direction (a floor hatch lies on the floor turned by its dir, not by where the viewer is): the picture of
    /// <paramref name="dir"/> (0: south). <paramref name="trim"/> stores just the drawn pixels.
    /// </summary>
    public bool TryPictureFacing(IAppearanceSource tables, TableRef appearance, byte dir, bool trim, out int id)
    {
        id = -1;
        if (appearance.IsNone)
            return false;
        if (dir == 0)
            dir = ByondDir.South;
        var key = (appearance.Index, appearance.Private, dir, trim);
        if (_facing.TryGetValue(key, out int cached))
        {
            id = cached;
            return id >= 0;
        }
        if (!_textures.TryGet(tables, appearance, dir, 0, out ComposedRaster raster, out _))
            return false; // an icon is missing or still loading: try again later, nothing cached
        (Raster image, Raster mask, int originX, int originY) = Square(raster, trim);
        if (!TryAdd(image, originX, originY, trim, mask, out id))
            return false;
        _facing[key] = id;
        return true;
    }

    /// <summary>
    /// D142: an appearance's icon state animation (or its <c>flick</c>, <paramref name="once"/>) in the atlas: the timeline and, per
    /// picture of it, the first atlas id of its direction frames (<paramref name="facing"/> -1: by viewing direction, as
    /// <see cref="TryPicture"/> with frames; else that one direction, as <see cref="TryPictureFacing"/>). True with a null
    /// <paramref name="animation"/> when nothing in it animates; false while an icon is missing or loading, or without room for it (try again later).
    /// </summary>
    public bool TryAnimation(IAppearanceSource tables, TableRef appearance, int facing, bool trim, bool once, out AtlasAnimation animation)
    {
        animation = null;
        if (appearance.IsNone)
            return false;
        var key = (appearance.Index, appearance.Private, facing, trim, once);
        if (_animations.TryGetValue(key, out animation))
            return true;
        byte[] dirs;
        if (facing >= 0)
            dirs = new[] { facing == 0 ? ByondDir.South : (byte)facing };
        else
        {
            int directions = _textures.Directions(tables, appearance);
            int count = directions >= 8 ? 8 : directions >= 4 ? 4 : 1;
            dirs = new byte[count];
            for (int k = 0; k < count; k++)
                dirs[k] = count == 1 ? ByondDir.South : count == 4 ? FourDirs[k] : ByondDir.FrontClockwise[k];
        }
        AppearanceCompositor compositor = _textures.Compositor;
        if (!compositor.TryCompose(tables, appearance, dirs[0], 0, out _))
            return false;
        AnimationTimeline timeline = AnimationTimeline.Of(compositor.AnimatedStates(tables, appearance, dirs[0]), once);
        if (timeline == null)
        {
            _animations[key] = null;
            return true;
        }
        var rasters = new List<(Raster Image, int OriginX, int OriginY, Raster Mask)>(timeline.Count * dirs.Length);
        for (int i = 0; i < timeline.Count; i++)
            foreach (byte dir in dirs)
            {
                if (!compositor.TryCompose(tables, appearance, dir, timeline.SampleAt(i), out ComposedRaster raster))
                    return false;
                (Raster image, Raster mask, int originX, int originY) = Square(raster, trim);
                rasters.Add((image, originX, originY, mask));
            }
        if (!TryAdd(rasters, trim, out int first, AtlasKind.Frame))
            return false;
        _animations[key] = animation = new AtlasAnimation(timeline, Ids(first, timeline.Count, dirs.Length), dirs.Length);
        return true;
    }

    // The first id of each picture of an animation stored from first on, directions ids for each.
    private static int[] Ids(int first, int pictures, int directions)
    {
        var ids = new int[pictures];
        for (int i = 0; i < pictures; i++)
            ids[i] = first + i * directions;
        return ids;
    }

    /// <summary>
    /// A model surface's animation in its authored frame dimensions, including 64 x 32 bar signs.
    /// False while an icon is missing or loading, or without room for it; a null animation means a still appearance.
    /// </summary>
    public bool TryModelAnimation(IAppearanceSource tables, TableRef appearance, byte dir, int width, int height, out AtlasAnimation animation)
    {
        animation = null;
        (int liftX, int liftY) = RootLift(tables, appearance);
        if (width == AppearanceCompositor.DefaultIconSize && height == AppearanceCompositor.DefaultIconSize && liftX == 0 && liftY == 0)
            return TryAnimation(tables, appearance, dir, trim: false, once: false, out animation);
        var key = (appearance.Index, appearance.Private, dir, width, height);
        if (_modelAnimations.TryGetValue(key, out animation))
            return true;
        AppearanceCompositor compositor = _textures.Compositor;
        if (!compositor.TryCompose(tables, appearance, dir, 0, out _))
            return false;
        AnimationTimeline timeline = AnimationTimeline.Of(compositor.AnimatedStates(tables, appearance, dir), once: false);
        if (timeline == null)
        {
            _modelAnimations[key] = null;
            return true;
        }
        var frames = new List<(Raster Image, int OriginX, int OriginY, Raster Mask)>(timeline.Count);
        for (int i = 0; i < timeline.Count; i++)
        {
            if (!compositor.TryCompose(tables, appearance, dir, timeline.SampleAt(i), out ComposedRaster raster))
                return false;
            frames.Add(Cut(raster, raster.OriginX + liftX, raster.Image.Height - raster.OriginY - liftY - height, width, height));
        }
        if (!TryAdd(frames, trim: false, out int first, AtlasKind.Frame))
            return false;
        _modelAnimations[key] = animation = new AtlasAnimation(timeline, Ids(first, timeline.Count, 1), 1);
        return true;
    }

    /// <summary>A still picture for a sliding door's opening/closing pose.</summary>
    public bool TryStill(IAppearanceSource tables, TableRef appearance, bool last, out int id)
    {
        id = -1;
        if (appearance.IsNone)
            return false;
        var key = (appearance.Index, appearance.Private, last ? -3 : -2, false);
        if (_pictures.TryGetValue(key, out var cached))
        {
            id = cached.Base;
            return true;
        }
        AppearanceCompositor compositor = _textures.Compositor;
        if (!compositor.TryCompose(tables, appearance, ByondDir.South, 0, out _))
            return false;
        double seconds = 0;
        if (last)
        {
            AnimationTimeline timeline = AnimationTimeline.Of(compositor.AnimatedStates(tables, appearance, ByondDir.South), once: true);
            seconds = timeline.SampleAt(timeline.Count - 1);
        }
        if (!compositor.TryCompose(tables, appearance, ByondDir.South, seconds, out ComposedRaster raster))
            return false;
        int side = AppearanceCompositor.DefaultIconSize;
        if (!TryAdd([Cut(raster, raster.OriginX, raster.Image.Height - raster.OriginY - side, side, side)], trim: false, out id, AtlasKind.Frame))
            return false;
        _pictures[key] = (id, 1);
        return true;
    }

    /// <summary>
    /// M4v slice 2: the animation of a library icon state's south frames (the picture of <see cref="TryLibraryPicture"/>; a border
    /// firelock shows its full-tile counterpart's state, whose frames are tg's), the 32 x 32 square. Null when the state is still or missing, or without
    /// room for its frames.
    /// </summary>
    public AtlasAnimation LibraryAnimation(string icon, string state, bool trim)
    {
        if (icon == null || state == null || !_textures.Library.TryGetIcon(icon, out IIcon sheet) || !sheet.TryGetShown(state, out IIconState iconState)
            || !iconState.IsAnimated)
            return null;
        var key = ((uint)(icon.GetHashCode() * 31 + state.GetHashCode()) ^ 0x5bd1e995u, true, -4, trim, false);
        if (_animations.TryGetValue(key, out AtlasAnimation known))
            return known;
        AnimationTimeline timeline = AnimationTimeline.Of(new[] { iconState }, once: false);
        AtlasAnimation animation = null;
        if (timeline != null)
        {
            var frames = new List<(Raster Image, int OriginX, int OriginY, Raster Mask)>(timeline.Count);
            for (int i = 0; i < timeline.Count; i++)
                frames.Add((iconState.Get(0, iconState.FrameAt(timeline.SampleAt(i))), 0, 0, null));
            if (!TryAdd(frames, trim, out int first, AtlasKind.Frame))
                return null;
            animation = new AtlasAnimation(timeline, Ids(first, timeline.Count, 1), 1);
        }
        _animations[key] = animation;
        return animation;
    }

    /// <summary>A picture's size in tg pixels (0 x 0 for no picture).</summary>
    public (int Width, int Height) PixelSizeOf(int id) => id >= 0 && id < _builder.Entries.Count ? (_builder.Entries[id].Width, _builder.Entries[id].Height) : (0, 0);

    /// <summary>The height in metres of the quad of atlas entry <paramref name="id"/> (a decal's drawn pixels at 2 m per 32 pixels); 0 for an unknown or empty entry.</summary>
    /// <summary>
    /// Whether a trimmed picture reaches the west (left) and east (right) edge of its 32-pixel frame, to half a pixel: a part of a picture tg splits over
    /// neighbouring tiles (a station map's halves) runs on over that edge.
    /// </summary>
    public (bool West, bool East) FrameEdgesOf(int id)
    {
        if (id < 0 || id >= _builder.Entries.Count || _builder.Entries[id].Width == 0)
            return (false, false);
        AtlasEntry e = _builder.Entries[id];
        float half = TileSpace.TileSize / 2f, slack = TileSpace.TileSize / 64f;
        return (e.CenterX - e.QuadWidth / 2f <= -half + slack, e.CenterX + e.QuadWidth / 2f >= half - slack);
    }

    /// <summary>A trimmed picture's width (metres) and how far its middle is right of its frame's.</summary>
    public (float Width, float Middle) QuadWidthOf(int id) => id >= 0 && id < _builder.Entries.Count ? (_builder.Entries[id].QuadWidth, _builder.Entries[id].CenterX) : default;

    public float QuadHeightOf(int id) => id >= 0 && id < _builder.Entries.Count ? _builder.Entries[id].QuadHeight : 0f;

    /// <summary>How high the middle of a trimmed picture's drawn pixels is over its frame's bottom (metres, its offsets in it).</summary>
    public float CentreHeightOf(int id) => id >= 0 && id < _builder.Entries.Count ? _builder.Entries[id].BottomY + _builder.Entries[id].QuadHeight / 2f : 0f;

    /// <summary>
    /// M5 slice 1 (D142): a library icon state's south frame (<paramref name="icon"/>, <paramref name="state"/>) with another state
    /// (<paramref name="overIcon"/>, <paramref name="overState"/>) drawn over it, as tg's overlay draws over its atom: a window's
    /// straight run with tg's crack overlay (WindowCracks). Trimmed like <see cref="TryLibraryPicture"/>. False when either is missing.
    /// </summary>
    public bool TryLibraryPictureWithOverlay(string icon, string state, string overIcon, string overState, bool trim, out int id)
    {
        id = -1;
        if (icon == null || state == null || overIcon == null || overState == null
            || !_textures.Library.TryGetIcon(icon, out IIcon sheet) || !sheet.TryGetShown(state, out IIconState iconState)
            || !_textures.Library.TryGetIcon(overIcon, out IIcon overSheet) || !overSheet.TryGetShown(overState, out IIconState over))
            return false;
        uint key = (uint)(((icon.GetHashCode() * 31 + state.GetHashCode()) * 31 + overIcon.GetHashCode()) * 31 + overState.GetHashCode()) ^ 0x7F4A7C15u;
        var picKey = (key, true, -2, trim);
        if (_pictures.TryGetValue(picKey, out var cached))
        {
            id = cached.Base;
            return true;
        }
        Raster composed = iconState.Get(0, 0).Clone();
        composed.Blend(over.Get(0, 0), IconBlend.Overlay);
        if (!TryAdd(composed, 0, 0, trim, null, out id))
            return false;
        _pictures[picKey] = (id, 1);
        return true;
    }

    /// <summary>The atlas id of a picture made from a library icon state directly (no replica entry): the south frame, the 32 x 32 square.</summary>
    public bool TryLibraryPicture(string icon, string state, bool trim, out int id)
    {
        id = -1;
        if (icon == null || state == null || !_textures.Library.TryGetIcon(icon, out IIcon sheet) || !sheet.TryGetShown(state, out IIconState iconState))
            return false;
        uint key = (uint)(icon.GetHashCode() * 31 + state.GetHashCode());
        var picKey = (key, false, -1, trim);
        if (_pictures.TryGetValue(picKey, out var cached))
        {
            id = cached.Base;
            return true;
        }
        if (!TryAdd(iconState.Get(0, 0), 0, 0, trim, null, out id))
            return false;
        _pictures[picKey] = (id, 1);
        return true;
    }

    /// <summary>
    /// D147: a library icon state's south frame laid over a flat colour (<c>0xRRGGBBAA</c>), so its transparent pixels show the colour; the
    /// whole 32 x 32 square, untrimmed (a picture repeated in squares, the window base's grating).
    /// </summary>
    public bool TryLibraryPictureOver(string icon, string state, uint background, out int id)
    {
        id = -1;
        if (icon == null || state == null || !_textures.Library.TryGetIcon(icon, out IIcon sheet) || !sheet.TryGetShown(state, out IIconState iconState))
            return false;
        uint key = (uint)((icon.GetHashCode() * 31 + state.GetHashCode()) * 31 + background.GetHashCode());
        var picKey = (key, true, -1, false);
        if (_pictures.TryGetValue(picKey, out var cached))
        {
            id = cached.Base;
            return true;
        }
        Raster frame = iconState.Get(0, 0);
        var over = new Raster(frame.Width, frame.Height);
        byte br = (byte)(background >> 24), bg = (byte)(background >> 16), bb = (byte)(background >> 8);
        for (int i = 0; i < frame.Pixels.Length; i += 4)
        {
            int a = frame.Pixels[i + 3];
            over.Pixels[i] = (byte)((frame.Pixels[i] * a + br * (255 - a)) / 255);
            over.Pixels[i + 1] = (byte)((frame.Pixels[i + 1] * a + bg * (255 - a)) / 255);
            over.Pixels[i + 2] = (byte)((frame.Pixels[i + 2] * a + bb * (255 - a)) / 255);
            over.Pixels[i + 3] = 255;
        }
        if (!TryAdd(over, 0, 0, trim: false, null, out id))
            return false;
        _pictures[picKey] = (id, 1);
        return true;
    }

    /// <summary>
    /// The atlas id of an appearance composed facing south and cut to its icon's frame of <paramref name="width"/> by <paramref name="height"/> pixels from the icon
    /// square's lower-left corner (a closet's 32 x 48 frame, which <see cref="TryPicture"/> would cut to the 32 x 32 square).
    /// </summary>
    public bool TryPictureFrame(IAppearanceSource tables, TableRef appearance, int width, int height, out int id)
    {
        id = -1;
        if (appearance.IsNone)
            return false;
        if (_frames.TryGetValue((appearance.Index, appearance.Private, width, height), out id))
            return true;
        id = -1;
        if (!_textures.TryGet(tables, appearance, ByondDir.South, 0, out ComposedRaster raster, out _))
            return false;
        Raster image = raster.Image;
        int top = image.Height - raster.OriginY - height;
        if (raster.OriginX < 0 || top < 0 || raster.OriginX + width > image.Width)
            return false;
        if (!TryAdd([Cut(raster, raster.OriginX, top, width, height)], trim: false, out id))
            return false;
        _frames[(appearance.Index, appearance.Private, width, height)] = id;
        return true;
    }

    /// <summary>
    /// tg's pixel_w and pixel_z of an appearance's root (a hydroponics tray's pixel_z 8): the composed picture is lifted by them, while a 3D model's frame of the
    /// sheet (a live frame, <see cref="ModelFrame"/>) is the unlifted sprite, the model standing at its own height.
    /// </summary>
    public static (int X, int Y) RootLift(IAppearanceSource tables, TableRef appearance)
        => !appearance.IsNone && tables.TryGetAppearance(appearance, out AppearanceEntry root) ? (root.PixelW, root.PixelZ) : (0, 0);

    /// <summary>
    /// A model's live frame of an appearance whose root is lifted (<see cref="RootLift"/>): composed facing <paramref name="dir"/> and cut to the icon's
    /// <paramref name="width"/> by <paramref name="height"/> frame where the sprite is before the lift, so that it lies on the model's uv as the sheet's frame does.
    /// </summary>
    public bool TryLiftedModelFrame(IAppearanceSource tables, TableRef appearance, byte dir, int width, int height, out int id)
    {
        id = -1;
        if (appearance.IsNone)
            return false;
        var key = (appearance.Index, appearance.Private, dir, width, height);
        if (_liftedFrames.TryGetValue(key, out id))
            return true;
        id = -1;
        if (!_textures.TryGet(tables, appearance, dir, 0, out ComposedRaster raster, out _))
            return false;
        (int liftX, int liftY) = RootLift(tables, appearance);
        if (!TryAdd([Cut(raster, raster.OriginX + liftX, raster.Image.Height - raster.OriginY - liftY - height, width, height)], trim: false, out id))
            return false;
        _liftedFrames[key] = id;
        return true;
    }

    // A composed picture as stored: whole when trimmed (the builder trims it), else its icon square; its emission mask cut the same way.
    private static (Raster Image, Raster Mask, int OriginX, int OriginY) Square(ComposedRaster raster, bool trim)
    {
        if (trim)
            return (raster.Image, raster.Emission, raster.OriginX, raster.OriginY);
        int side = AppearanceCompositor.DefaultIconSize, top = raster.Image.Height - raster.OriginY - side;
        return (raster.Image.Crop(raster.OriginX, top, side, side), raster.Emission?.Crop(raster.OriginX, top, side, side), 0, 0);
    }

    // A composed picture's (x, y, width, height) cut (rows from the top), with its emission mask cut the same way, to be stored untrimmed.
    private static (Raster Image, int OriginX, int OriginY, Raster Mask) Cut(ComposedRaster raster, int x, int y, int width, int height)
        => (raster.Image.Crop(x, y, width, height), 0, 0, raster.Emission?.Crop(x, y, width, height));

    /// <summary>Stores a picture that is no tg icon (a 3D model's own texture, <see cref="ModelLibrary"/>): its whole raster, its id; -1 when there is no room. <paramref name="colored"/>: a copy in another colour.</summary>
    public int AddImage(Raster image, bool colored) => TryAdd([(image, 0, 0, null)], trim: false, out int id, colored ? AtlasKind.ModelColored : AtlasKind.Model) ? id : -1;

    /// <summary>The atlas id of a flat colour (<c>0xRRGGBBAA</c>); without room for it, that of the nearest colour stored.</summary>
    public int Swatch(uint rgba)
    {
        if (_swatches.TryGetValue(rgba, out int id))
            return id;
        id = _builder.AddSwatch(rgba);
        if (Fits(id))
            _swatches[rgba] = id;
        else if (_swatches.Count > 0)
            id = _swatches.MinBy(s => Apart(s.Key, rgba)).Value;
        return id;
    }

    private static int Apart(uint a, uint b)
    {
        int apart = 0;
        for (int shift = 0; shift < 32; shift += 8)
        {
            int d = (int)((a >> shift) & 0xFF) - (int)((b >> shift) & 0xFF);
            apart += d * d;
        }
        return apart;
    }

    /// <summary>
    /// Uploads the atlas and the metrics when entries were added since the last call. With the RenderingDevice (<see cref="Device"/>) only the
    /// rectangles drawn since are uploaded (<see cref="FlushRects"/>); otherwise the pages that changed, as layers of a texture array. Either array
    /// keeps up to <see cref="SparePages"/> blank layers beyond the pages, so a new page does not make it again at once
    /// (<see cref="HasRoomForPages"/>).
    /// </summary>
    public void Flush()
    {
        if (_uploadedVersion == _builder.Version)
            return;
        _uploadedVersion = _builder.Version;
        if (Device() is RenderingDevice device)
            FlushRects(device);
        else
            FlushPages();
        FlushMetrics();
    }

    /// <summary>Frees the atlas's RenderingDevice texture (the map renderer's end).</summary>
    public void Release()
    {
        if (!_rdAtlas.IsValid)
            return;
        Set("atlas", default);
        _rdTexture.Dispose(); // its own view of the array goes before the array
        _rdTexture = null;
        RenderingServer.GetRenderingDevice()?.FreeRid(_rdAtlas);
        _rdAtlas = default;
    }

    // The main RenderingDevice when its calls may come from this thread: none with the Compatibility renderer, nor with a render thread of its own
    // (the project setting or the --render-thread argument).
    private static RenderingDevice Device() => RenderingServer.IsOnRenderThread() ? RenderingServer.GetRenderingDevice() : null;

    private static RDTextureFormat AtlasFormat(int width, int height, int layers, RenderingDevice.TextureUsageBits usage) => new()
    {
        // sRGB as Godot's own view of a colour texture is (the shader samples it with source_color)
        Format = RenderingDevice.DataFormat.R8G8B8A8Srgb,
        Width = (uint)width,
        Height = (uint)height,
        ArrayLayers = (uint)layers,
        TextureType = layers > 1 ? RenderingDevice.TextureType.Type2DArray : RenderingDevice.TextureType.Type2D,
        UsageBits = usage,
    };

    private const RenderingDevice.TextureUsageBits AtlasUsage = RenderingDevice.TextureUsageBits.SamplingBit | RenderingDevice.TextureUsageBits.CanUpdateBit
        | RenderingDevice.TextureUsageBits.CanCopyToBit | RenderingDevice.TextureUsageBits.CanCopyFromBit;

    // Not valid when the card has no room for it.
    private static Rid MakeArray(RenderingDevice device, int layers)
        => device.TextureCreate(AtlasFormat(AtlasBuilder.AtlasWidth, AtlasBuilder.PageHeight, layers, AtlasUsage), new RDTextureView());

    // The most pages this client's atlas has: ANOMALY_ATLAS_PAGES=n to see how a card does that has no room for more.
    private static readonly int PageLimit =
        int.TryParse(System.Environment.GetEnvironmentVariable("ANOMALY_ATLAS_PAGES"), out int pages) ? Math.Clamp(pages, 1, AtlasBuilder.MaxPages) : AtlasBuilder.MaxPages;

    private const ulong GrowAgainMs = 60_000;
    private ulong _growAgainAt;

    private static int LayersFor(int pages) => Math.Min(pages + SparePages, AtlasBuilder.MaxPages);

    // Whether the atlas may have so many pages (AtlasBuilder.RoomForPages): asked before a picture gets a place on a new page, so that nothing names a page
    // the array on the card does not have. The array is made bigger here; when the card has no room for that the one there is stays, and the bigger one is
    // tried again a minute later at the earliest.
    private bool HasRoomForPages(int pages)
    {
        if (pages > PageLimit)
            return false;
        int have = _rdAtlas.IsValid ? _rdLayers : _atlasTexture != null ? _uploadedPages : 0;
        if (have == 0 || pages <= have)
            return true; // (nothing on the card yet: the first Flush makes it)
        if (Time.GetTicksMsec() < _growAgainAt)
            return false;
        using var grown = Anomaly.Client.Dev.FrameProbe.Scope("atlas/grow");
        RenderingDevice device = _rdAtlas.IsValid ? Device() : null;
        for (int layers = LayersFor(pages); layers >= pages; layers--)
            if (device != null ? Grow(device, layers) : MakeAll(layers))
                return true;
        _growAgainAt = Time.GetTicksMsec() + GrowAgainMs;
        return false;
    }

    // A bigger array, the pages the old one had copied over on the GPU. False, and nothing changed, when the card has no room for it: a material whose array
    // is taken away draws every prop as a white square.
    private bool Grow(RenderingDevice device, int layers)
    {
        Rid bigger = MakeArray(device, layers);
        if (!bigger.IsValid)
            return false;
        var size = new Vector3(AtlasBuilder.AtlasWidth, AtlasBuilder.PageHeight, 1);
        for (int layer = 0; layer < _rdLayers; layer++)
            device.TextureCopy(_rdAtlas, bigger, Vector3.Zero, Vector3.Zero, size, 0, 0, (uint)layer, (uint)layer);
        // the resource takes the new array first: it frees its own view of the old one, which must still be there
        _rdTexture.TextureRdRid = bigger;
        device.FreeRid(_rdAtlas);
        _rdAtlas = bigger;
        _rdLayers = layers;
        return true;
    }

    private void FlushRects(RenderingDevice device)
    {
        List<(int Page, int X, int Y, int Width, int Height)> rects = _builder.TakeDirtyRects();
        IReadOnlyList<Raster> pages = _builder.Pages;
        if (!_rdAtlas.IsValid)
        {
            // the first upload (the world's build): every page whole
            using var made = Anomaly.Client.Dev.FrameProbe.Scope("atlas/all pages");
            int layers = LayersFor(pages.Count);
            do
                _rdAtlas = MakeArray(device, layers);
            while (!_rdAtlas.IsValid && --layers >= Math.Max(pages.Count, 2)); // one layer alone is no array
            _rdLayers = layers;
            if (!_rdAtlas.IsValid)
                return; // no room on the card for the pages there are: tried again when a picture comes
            for (int layer = 0; layer < pages.Count; layer++)
                device.TextureUpdate(_rdAtlas, (uint)layer, pages[layer].Pixels);
            _rdTexture = new Texture2DArrayRD { TextureRdRid = _rdAtlas };
            Set("atlas", _rdTexture);
            Set("atlas_size", new Vector2(AtlasBuilder.AtlasWidth, AtlasBuilder.PageHeight));
            return;
        }
        using var changed = Anomaly.Client.Dev.FrameProbe.Scope("atlas/rects");
        foreach ((int page, int x, int y, int width, int height) in rects)
        {
            byte[] pixels = pages[page].Pixels, rect = new byte[width * height * 4];
            for (int row = 0; row < height; row++)
                Buffer.BlockCopy(pixels, ((y + row) * AtlasBuilder.AtlasWidth + x) * 4, rect, row * width * 4, width * 4);
            // a texture of the rectangle alone, copied into its place; the device frees it once the frame that copies it is done
            Rid staging = device.TextureCreate(AtlasFormat(width, height, 1, RenderingDevice.TextureUsageBits.CanCopyFromBit | RenderingDevice.TextureUsageBits.CanUpdateBit),
                new RDTextureView(), new Godot.Collections.Array<byte[]> { rect });
            device.TextureCopy(staging, _rdAtlas, Vector3.Zero, new Vector3(x, y, 0), new Vector3(width, height, 1), 0, 0, 0, (uint)page);
            device.FreeRid(staging);
        }
    }

    private void FlushPages()
    {
        List<int> dirty = _builder.TakeDirtyPages();
        IReadOnlyList<Raster> pages = _builder.Pages;
        if (_atlasTexture == null)
        {
            for (int layers = LayersFor(pages.Count); layers >= pages.Count; layers--)
                if (MakeAll(layers))
                    break;
        }
        else
        {
            using var changed = Anomaly.Client.Dev.FrameProbe.Scope("atlas/changed pages");
            foreach (int layer in dirty)
                _atlasTexture.UpdateLayer(PageImage(pages[layer]), layer);
        }
    }

    // The array with every page whole. False, with the old one kept, when the card has no room for it (the Compatibility renderer does not tell).
    private bool MakeAll(int layers)
    {
        using var made = Anomaly.Client.Dev.FrameProbe.Scope("atlas/all pages");
        var images = new Godot.Collections.Array<Image>();
        foreach (Raster page in _builder.Pages)
            images.Add(PageImage(page));
        Image blank = Image.CreateEmpty(AtlasBuilder.AtlasWidth, AtlasBuilder.PageHeight, false, Image.Format.Rgba8);
        while (images.Count < layers)
            images.Add(blank);
        var array = new Texture2DArray();
        if (array.CreateFromImages(images) != Error.Ok
            || RenderingServer.GetRenderingDevice() != null && !RenderingServer.TextureGetRdTexture(array.GetRid()).IsValid)
        {
            array.Dispose();
            return false;
        }
        Set("atlas", array);
        Set("atlas_size", new Vector2(AtlasBuilder.AtlasWidth, AtlasBuilder.PageHeight));
        _atlasTexture?.Dispose(); // off the card now, not when the garbage collector comes by
        _atlasTexture = array;
        _uploadedPages = layers;
        return true;
    }

    private byte[] _metricsBytes;

    private void FlushMetrics()
    {
        using var table = Anomaly.Client.Dev.FrameProbe.Scope("atlas/metrics");

        float[] metrics = _builder.Metrics();
        int texels = Math.Max(AtlasBuilder.MetricTexels, _builder.Entries.Count * AtlasBuilder.MetricTexels);
        // room for a station's pictures from the start, doubled beyond: a new texture makes Godot rebuild the material and prepare again
        // every mesh drawn with it (all the props and their glass, 20-60 ms once the station is in)
        int rows = Math.Max(_uploadedMetricsRows, MetricsRows);
        while (rows * 2048 < texels)
            rows *= 2;
        // one buffer kept between flushes (the pictures only grow: what is past them stays zero), not two new ones of the whole table each time
        int size = rows * 2048 * 4 * sizeof(float);
        if (_metricsBytes == null || _metricsBytes.Length != size)
            _metricsBytes = new byte[size];
        byte[] bytes = _metricsBytes;
        Buffer.BlockCopy(metrics, 0, bytes, 0, metrics.Length * sizeof(float));
        Image metricsImage = Image.CreateFromData(2048, rows, false, Image.Format.Rgbaf, bytes);
        if (_metricsTexture == null || _uploadedMetricsRows != rows)
        {
            _metricsTexture = ImageTexture.CreateFromImage(metricsImage);
            _uploadedMetricsRows = rows;
            Set("metrics", _metricsTexture);
        }
        else
            _metricsTexture.Update(metricsImage);
    }

    private const int SparePages = 2;
    private const int MetricsRows = 24; // 16384 pictures (three texels each), 768 KB

    private static Image PageImage(Raster page) => Image.CreateFromData(page.Width, page.Height, false, Image.Format.Rgba8, page.Pixels);
}

/// <summary>An animation in the prop atlas (<see cref="PropAtlas.TryAnimation"/>): its timeline and, per picture, the first of its <see cref="Directions"/> consecutive direction ids.</summary>
public sealed record AtlasAnimation(AnimationTimeline Timeline, int[] Ids, int Directions);
