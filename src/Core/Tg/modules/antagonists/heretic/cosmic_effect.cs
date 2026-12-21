// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/cosmic_effect.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The visuals of the Path of Cosmos. The diamond, the cloud, the explosions and the domain are data only and live from the generated
// block; the gem scatters itself and the two rune flashes show to the silicons as the rune does.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/cosmic_effect.dm:42
public partial class obj_effect_temp_visual_cosmic_gem : obj_effect_temp_visual
{
    // tg: code/modules/antagonists/heretic/cosmic_effect.dm:48
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        pixel_x = rand(-12, 12);
        pixel_y = rand(-9, 0);
        return dot;
    }
}

public static partial class GlobalProcs
{
    /// Shows a cosmic rune's sprite to the silicons, as tg does for every rune
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:79  (the same three lines open the rune and both flashes)
    public static void add_cosmic_silicon_image(atom rune)
    {
        image silicon_image = image(icon: Dm.resource("icons/obj/service/hand_of_god_structures.dmi"), icon_state: null, loc: rune);
        silicon_image.@override = TRUE;
        rune.add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_silicons), "cosmic", silicon_image);
    }
}

// tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:176
public partial class obj_effect_temp_visual_cosmic_rune_fade : obj_effect_temp_visual
{
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:184
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        add_cosmic_silicon_image(this);
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:189
public partial class obj_effect_temp_visual_rune_light : obj_effect_temp_visual
{
    // tg: code/modules/antagonists/heretic/magic/cosmic_runes.dm:197
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        add_cosmic_silicon_image(this);
        return dot;
    }
}
