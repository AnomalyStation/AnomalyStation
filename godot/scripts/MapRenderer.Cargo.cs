using System.Linq;
using Godot;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Client;

// DEVIATION(DV1747): what a golf cart carries. The server keeps the load inside the cart's bed and sends only its picture, an overlay of the cart, so it is
// no entity here; the catalog finds a model by icon and state alone, and the load is drawn as the model it is on the floor, on the cart's bed.
public partial class MapRenderer
{
    private sealed class Cargo
    {
        public TableRef Look;
        public Node3D Root;
        public bool Settled; // its model is built, or it has none
        public bool Modelled;
    }

    private readonly Dictionary<long, Cargo> _cargo = new();

    /// <summary>
    /// Draws the load <paramref name="look"/> of the cart <paramref name="cart"/> as its model standing at <paramref name="at"/>, its front along +Z there;
    /// <paramref name="viewOnly"/>: on the map views alone. False: no model draws it, so the caller shows its picture.
    /// </summary>
    public bool ShowCargo(long cart, IAppearanceSource looks, TableRef look, Transform3D at, bool shown, bool viewOnly)
    {
        if (!_cargo.TryGetValue(cart, out Cargo cargo) || cargo.Look != look)
        {
            DropCargo(cart);
            _cargo[cart] = cargo = new Cargo { Look = look };
        }
        if (!cargo.Settled)
            BuildCargo(cargo, looks);
        if (cargo.Root != null)
        {
            cargo.Root.Transform = at;
            cargo.Root.Visible = shown;
            MapViewSight.Apply(cargo.Root, viewOnly);
        }
        return cargo.Modelled;
    }

    /// <summary>The cart carries nothing now, or is gone.</summary>
    public void DropCargo(long cart)
    {
        if (_cargo.Remove(cart, out Cargo cargo))
            cargo.Root?.QueueFree();
    }

    private void BuildCargo(Cargo cargo, IAppearanceSource looks)
    {
        if (_models == null || _atlas == null)
        {
            cargo.Settled = true;
            return;
        }
        if (!looks.TryGetAppearance(cargo.Look, out AppearanceEntry entry))
            return;
        string icon = looks.ResolveResource(entry.Icon), state = looks.ResolveString(entry.IconState);
        HashSet<string> overlays = ModelOverlays.All(looks, entry).Select(o => looks.ResolveString(o.Entry.IconState)).ToHashSet();
        ModelEntry model = _models.Catalog.Find(icon, state, overlays);
        // a model that takes its shape from what stands beside it, or shows the thing's own picture, stays that picture here
        cargo.Modelled = model is { Hidden: false } && (model.Rule == ModelRule.Crate || model.Texture == ModelTexture.Model && model.Rule is ModelRule.Single or ModelRule.Dir4);
        if (!cargo.Modelled)
        {
            cargo.Settled = true;
            return;
        }
        int pending = _models.PendingTextures, misses = _textures.Library.PendingMisses;
        List<PropInstance> parts = model.Rule == ModelRule.Crate ? CrateCargo(looks, cargo.Look, icon, state, overlays, model) : ModelCargo(entry, state, overlays, model);
        if (parts == null && (_models.PendingTextures != pending || _textures.Library.PendingMisses != misses))
            return; // its textures still decode or its sheet still loads: built when they are in
        cargo.Settled = true;
        cargo.Modelled = parts is { Count: > 0 };
        if (!cargo.Modelled)
            return;
        cargo.Root = new Node3D { Name = "Cargo" };
        AddChild(cargo.Root);
        float reach = TileSpace.TileSize;
        var batch = new ChunkBatch(new ChunkPlan(0, 0, 1), cargo.Root, _quadMesh, _pieceMesh, _atlas.Material, _atlas.Solid,
            new Aabb(new Vector3(-reach, 0f, -reach), new Vector3(2 * reach, 2 * reach, 2 * reach)), ModelMeshAt, ModelMaterialAt);
        foreach (PropInstance part in parts)
            batch.AddModel(part);
        batch.Rebuild();
    }

    // a crate's parts, shut (tg closes one it loads), with the pictures they have on the floor
    private List<PropInstance> CrateCargo(IAppearanceSource looks, TableRef look, string icon, string state, HashSet<string> overlays, ModelEntry model)
    {
        bool open = CrateLook.Open(model, state, overlays);
        var made = new List<PropInstance>();
        foreach (ModelPlacement placement in ModelRules.Choose(model, state, ByondDirConst.South, ByondDirConst.South))
        {
            ModelPart spec = model.Parts[placement.Part];
            if (!_models.TryPart(model, placement.Part, out int mesh, out _, out Vector3 pivot))
                return null;
            string shown = CrateLook.PictureState(model, spec, state, open, !open);
            if (!(shown == null && _atlas.TryLiftedModelFrame(looks, look, ByondDirConst.South, model.CellWidth, model.CellHeight, out int picture))
                && !(shown != null && _atlas.TryLibraryPicture(icon, shown, trim: false, out picture))
                && !_atlas.TryLibraryPicture(icon, CrateLook.ClosedState(model, state), trim: false, out picture))
                return null;
            made.Add(CargoPart(model, mesh, picture, placement.Yaw, pivot, 0f, shaded: false));
        }
        return made;
    }

    // any other load with a model of its own textures: a tank, a flatpacked machine, a potted plant
    private List<PropInstance> ModelCargo(AppearanceEntry entry, string state, HashSet<string> overlays, ModelEntry model)
    {
        var made = new List<PropInstance>();
        _models.PrepareFamily(model, entry.Rgba, null);
        foreach (ModelPlacement placement in ModelRules.Choose(model, state, ByondDirConst.South, ByondDirConst.South))
        {
            if (!model.Parts.TryGetValue(placement.Part, out ModelPart spec) || !spec.DrawnWith(overlays) || !spec.ShownIn(state) || !spec.ShownFacing(ByondDirConst.South) || spec.ShowsOverlay)
                continue;
            if (!_models.TryPieces(model, placement.Part, entry.Rgba, out ModelPiece[] pieces))
                return null;
            foreach (ModelPiece piece in pieces)
            {
                if (model.OverlayParts && piece.Frame?.State != null && !ModelFrame.Follows(piece.Frame.State, state) && !overlays.Contains(piece.Frame.State))
                    continue;
                float glow = spec.Glow ?? (ModelLightLayers.Is(piece.Material) || piece.Emissive ? piece.Glow : 0f);
                made.Add(CargoPart(model, piece.Mesh, piece.Picture, placement.Yaw, piece.Pivot, glow, piece.Shaded && glow <= 0f));
            }
        }
        return made;
    }

    private static PropInstance CargoPart(ModelEntry model, int mesh, int picture, float yaw, Vector3 pivot, float glow, bool shaded)
    {
        var turn = new Basis(Vector3.Up, yaw);
        return new PropInstance
        {
            Transform = new Transform3D(turn, turn * (new Vector3(model.Offset.X, model.Offset.Y, model.Offset.Z) + pivot)),
            Color = new Color(PieceParts.ModeModel / 8f, glow > 0f ? PieceParts.Light / 32f : 0f, glow, 0f),
            Custom = new Color(picture % 2048, picture / 2048, 0, shaded ? 2 : 1),
            Mesh = mesh,
        };
    }
}
