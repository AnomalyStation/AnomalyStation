using System.IO;
using System.Linq;
using System.Numerics;
using Anomaly.Client.Render;
using Anomaly.Client.Shared.Models;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Client.Render;

namespace Anomaly.Server.Tests.Client.Models;

/// <summary>The item in a display case (docs/ai/specs/models.md, "Attach points"): found among the case's overlays, left out of its picture, sized to its glass.</summary>
public sealed class ShowpieceTests
{
    private const string Structures = "icons/obj/structures.dmi", Belts = "icons/obj/clothing/belts.dmi";

    private readonly TestTables _tables = new();

    private static string Root
    {
        get
        {
            for (DirectoryInfo dir = new(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                string candidate = Path.Combine(dir.FullName, "godot", "assets", "models");
                if (File.Exists(Path.Combine(candidate, ModelCatalog.FileName)))
                    return candidate;
            }
            throw new InvalidOperationException("godot/assets/models/models.json not found above the test's folder");
        }
    }

    private TableRef Scaled(string icon, string state, params float[] transform) => _tables.Add(icon, state, e => e.Transform = transform);

    private TableRef Case(params TableRef[] overlays) => _tables.Add(Structures, "glassbox", e => e.Overlays.AddRange(overlays));

    [Theory]
    [InlineData("icons/obj/structures.dmi", "glassbox")]
    [InlineData("icons/obj/machines/display.dmi", "laserbox")]
    [InlineData("icons/obj/machines/display.dmi", "laserbox_open")]
    [InlineData("icons/obj/machines/display.dmi", "laserbox_broken")]
    public void EveryCasesItemStandsOnItsBaseAndFitsUnderItsGlassWhicheverWayItTurns(string icon, string state)
    {
        ModelEntry entry = ModelCatalog.Parse(File.ReadAllText(Path.Combine(Root, ModelCatalog.FileName))).Find(icon, state);
        ShowpieceSpot spot = entry.Showpiece;
        Assert.NotNull(spot);
        GlbFile file = GlbFile.Read(File.ReadAllBytes(Path.Combine(Root, entry.Parts["model"].File)));
        (Vector3 Min, Vector3 Max) Bounds(string node)
        {
            GlbMeshNode mesh = file.MeshNodes.Single(n => n.Name == node);
            Vector3[] at = mesh.Primitives.SelectMany(p => p.Positions).Select(p => Vector3.Transform(p, mesh.World)).ToArray();
            return (at.Aggregate(Vector3.Min), at.Aggregate(Vector3.Max));
        }
        (Vector3 hoodMin, Vector3 hoodMax) = Bounds("Glass_Hood");
        Assert.InRange(spot.At.Y, Bounds("Display_Base").Max.Y, Bounds("Display_Base").Max.Y + 0.1f);
        Assert.True(spot.At.Y + spot.Height < hoodMax.Y, "it reaches through the glass above it");
        // it turns with the eye about its middle, so half its width is its reach on every side
        float reach = spot.Width / 2f;
        Assert.True(spot.At.X - reach > hoodMin.X && spot.At.X + reach < hoodMax.X && spot.At.Z - reach > hoodMin.Z && spot.At.Z + reach < hoodMax.Z, "it reaches through the glass beside it");
        Assert.InRange(spot.Scale, 0.1f, 1f);
    }

    [Fact]
    public void AnItemKeepsItsShareUnlessTheGlassIsTooSmallForIt()
    {
        var spot = new ShowpieceSpot(default, 0.8f, 1f, 0.7f);
        Assert.Equal(0.8f, spot.ScaleOf(0.5f, 0.5f), 4);
        Assert.Equal(0.7f, spot.ScaleOf(0.5f, 1f), 4); // high
        Assert.Equal(0.5f, spot.ScaleOf(2f, 0.5f), 4); // wide
        Assert.Equal(0.35f, spot.ScaleOf(2f, 2f), 4);
    }

    [Fact]
    public void TheItemIsTheCasesShrunkOverlay()
    {
        TableRef item = Scaled(Belts, "championbelt", 0.6f, 0f, 0f, 0f, 0.6f, 0f);
        TableRef glass = _tables.Add(Structures, "glassbox_closed"), charge = _tables.Add("icons/obj/weapons/grenade.dmi", "plastic-explosive2");
        AppearanceEntry Entry(TableRef r) => _tables.Entry(r);
        Assert.Equal(item, Showpieces.Of(_tables, Entry(Case(charge, item, glass))));
        Assert.True(Showpieces.Of(_tables, Entry(Case(charge, glass))).IsNone);
        Assert.True(Showpieces.Of(_tables, Entry(Case())).IsNone);
        // turned, stretched, moved only or grown is not tg's showpiece
        Assert.False(Showpieces.Is(Entry(Scaled(Belts, "a", 0f, 1f, 0f, -1f, 0f, 0f))));
        Assert.False(Showpieces.Is(Entry(Scaled(Belts, "a", 0.6f, 0f, 0f, 0f, 1f, 0f))));
        Assert.False(Showpieces.Is(Entry(Scaled(Belts, "a", 1f, 0f, 4f, 0f, 1f, 0f))));
        Assert.False(Showpieces.Is(Entry(Scaled(Belts, "a", 1.5f, 0f, 0f, 0f, 1.5f, 0f))));
    }

    [Fact]
    public void ItIsLeftOutOfTheCasesPictureOnlyAndDrawnWholeWithItsOwnOverlays()
    {
        TableRef buckle = _tables.Add(Belts, "buckle");
        TableRef item = _tables.Add(Belts, "championbelt", e =>
        {
            e.Transform = new[] { 0.6f, 0f, 0f, 0f, 0.6f, 0f };
            e.Overlays.Add(buckle);
        });
        TableRef glass = _tables.Add(Structures, "glassbox_closed");
        TableRef full = Case(item, glass), empty = Case(glass), other = _tables.Add("icons/obj/table.dmi", "table", e => e.Overlays.Add(item));
        var stripper = new OverlayStripper(_tables, _ => false,
            e => _tables.ResolveString(e.IconState) == "glassbox" ? Showpieces.Of(_tables, e) : TableRef.None);

        Assert.True(stripper.TryGetAppearance(stripper.Strip(full), out AppearanceEntry bare));
        Assert.Equal(new[] { glass }, bare.Overlays);
        Assert.Equal(empty, stripper.Strip(empty));
        Assert.Equal(other, stripper.Strip(other));

        TableRef whole = stripper.FullSize(item);
        Assert.Equal(whole, stripper.FullSize(item)); // named once: the atlas keeps its picture by the name
        Assert.True(stripper.TryGetAppearance(whole, out AppearanceEntry shown));
        Assert.Null(shown.Transform);
        Assert.Equal("championbelt", stripper.ResolveString(shown.IconState));
        Assert.Equal(new[] { buckle }, shown.Overlays);
        Assert.NotNull(_tables.Entry(item).Transform); // the replica's own entry is as it was
    }
}
