using System.Linq;
using Anomaly.Client.Shared.Models;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Client.Render;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>
/// The model readers and tg's emissives (__HELPERS/lighting.dm): an emissive shares its visible twin's icon state (an APC's apcox-1 twice,
/// apc_appearance.dm:50-61), so the state sets the model rules read (OverlayStates, OverlayParts, the live frames: ModelOverlays.All) leave the
/// EMISSIVE_PLANE overlays out, and a model's glowOverlays reads them apart (ModelOverlays.EmissiveStates).
/// </summary>
public sealed class EmissiveModelOverlayTests
{
    private readonly TestTables _tables = new();

    private TableRef Emissive(string state, int channel = 0, short plane = 13) => _tables.Add("apc.dmi", state, e =>
    {
        e.Plane = plane;
        e.AppearanceFlags = 98;
        e.ColorMatrix = new float[20];
        e.ColorMatrix[15] = 1f;
        e.ColorMatrix[16 + channel] = 1f;
    });

    private TableRef Blocker(string state) => _tables.Add("apc.dmi", state, e =>
    {
        e.Plane = 13;
        e.AppearanceFlags = 98;
        e.ColorMatrix = new float[20];
        e.ColorMatrix[15] = 1f;
    });

    private AppearanceEntry Root(params TableRef[] overlays)
    {
        var root = new AppearanceEntry();
        root.Overlays.AddRange(overlays);
        return root;
    }

    private string[] States(AppearanceEntry root) => ModelOverlays.All(_tables, root).Select(o => _tables.ResolveString(o.Entry.IconState)).ToArray();

    [Fact]
    public void TheOverlayStatesLeaveTheEmissiveTwinOut()
    {
        AppearanceEntry apc = Root(_tables.Add("apc.dmi", "apcox-1"), Emissive("apcox-1"), _tables.Add("apc.dmi", "apco3-2"), Emissive("apco3-2"));
        Assert.Equal(new[] { "apcox-1", "apco3-2" }, States(apc));
        // a blocker is left out too, and so is anything nested in an emissive
        TableRef nested = Emissive("screen");
        _tables.Entry(nested).Overlays.Add(_tables.Add("apc.dmi", "inner"));
        Assert.Equal(new[] { "crack" }, States(Root(_tables.Add("apc.dmi", "crack"), Blocker("crack"), nested)));
    }

    [Fact]
    public void TheEmissiveStatesAreTheLitOnesOnAnyLevel()
    {
        // a lower level of a multi-z stack offsets the planes by PLANE_RANGE (107)
        TableRef holder = _tables.Add("apc.dmi", "holder");
        _tables.Entry(holder).Overlays.Add(Emissive("bar_emissive", channel: 1, plane: 13 - 107));
        AppearanceEntry look = Root(_tables.Add("apc.dmi", "light-on"), Emissive("light-emissive-on"), Blocker("cover"), holder);
        Assert.Equal(new[] { "bar_emissive", "light-emissive-on" }, ModelOverlays.EmissiveStates(_tables, look).OrderBy(s => s, StringComparer.Ordinal).ToArray());
        Assert.Equal(new[] { "light-on", "holder" }, States(look));
    }

    [Theory]
    [InlineData("ai-clown", "lights_active")]
    [InlineData("ai-red_dead", "lights_dead")]
    [InlineData(null, "lights_active")] // an AI with neither client nor mind: tg adds no screen
    public void AnAiCoresScreenShowsWhateverDisplayItHasAndItsLightsTheirOwn(string display, string lights)
    {
        ModelEntry core = ModelCatalog.Parse("""
            { "models": [ { "id": "core", "icons": [ "ai.dmi" ], "states": [ "ai-core" ], "rule": "single", "texture": "model",
              "source": { "width": 2, "height": 2 }, "fit": { "width": "uniform", "height": 2 },
              "parts": { "model": "a.glb", "screen": { "file": "a.glb", "picture": "overlay" },
                         "lights": { "file": "a.glb", "picture": "overlay", "overlays": [ "lights_active", "lights_dead" ] } } } ] }
            """).Entries.Single();
        // the lights first, as death.dm adds them
        AppearanceEntry root = display == null ? Root(_tables.Add("ai.dmi", lights), Emissive(lights))
            : Root(_tables.Add("ai.dmi", lights), Emissive(lights), _tables.Add("ai.dmi", display), Emissive(display));
        Assert.Equal(display != null, ModelOverlays.TryShownBy(core.Parts["screen"], core, _tables, root, out _, out string screen));
        Assert.Equal(display, screen);
        Assert.True(ModelOverlays.TryShownBy(core.Parts["lights"], core, _tables, root, out _, out string shown));
        Assert.Equal(lights, shown);
    }
}
