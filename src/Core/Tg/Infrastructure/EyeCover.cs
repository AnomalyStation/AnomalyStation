using Anomaly.Core.DmShim;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV1765): tells the first-person client what covers its eyes (tg's <c>is_eyes_covered</c>: a helmet, a mask, glasses, each while
/// its visor is down or its MODsuit part is sealed), so that it can draw the view from inside. Each covered slot has an invisible marker
/// fullscreen, as <see cref="ViewZoom"/>'s, whose icon state is the slot's prefix and the item's type path; the client looks the type up in
/// godot/assets/visor_looks.json.
/// </summary>
public static class EyeCover
{
    /// <summary>The start of a marker's icon state, before the slot's name.</summary>
    public const string Prefix = "eyecover_";

    /// <summary>The slots' names in the markers, the outermost first.</summary>
    public const string Head = "head", Mask = "mask", Eyes = "eyes";

    /// <summary>Puts the markers in step with what the mob wears. Called where its equipment or a worn thing's cover changes.</summary>
    public static void Refresh(mob_living_carbon who)
    {
        if (who == null || QDELETED(who))
            return;
        Mark(who, Head, ITEM_SLOT_HEAD);
        Mark(who, Mask, ITEM_SLOT_MASK);
        Mark(who, Eyes, ITEM_SLOT_EYES);
    }

    private static void Mark(mob_living_carbon who, string slot, float flag)
    {
        string category = Prefix + slot;
        if (who.is_eyes_covered(flag) is not obj_item cover || QDELETED(cover))
        {
            who.clear_fullscreen(category, 0);
            return;
        }
        if (who.overlay_fullscreen(category, typeof(atom_movable_screen_fullscreen)) is not atom_movable_screen_fullscreen marker)
            return;
        marker.icon_state = category + ":" + PathOf(cover);
        marker.alpha = 0;
    }

    /// <summary>
    /// The item's type path. Every MODsuit's helmet is of one type, so its skin stands behind the path as a subtype would
    /// (<c>/obj/item/clothing/head/mod/engineering</c>).
    /// </summary>
    private static string PathOf(obj_item cover)
    {
        string path = Dm.text("[]", cover.type);
        string end = "-" + cover.base_icon_state;
        if (cover is obj_item_clothing_head_mod && cover.icon_state is string state && state.IndexOf(end, StringComparison.Ordinal) is > 0 and int at)
            path += "/" + state[..at];
        return path;
    }
}
