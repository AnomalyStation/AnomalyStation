// Translated from tgstation (snapshot 1d99bd7f): code/__HELPERS/lighting.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// An emissive is a copy of an icon state on EMISSIVE_PLANE whose colour matrix writes its strength into one channel (red:
// bloom, green: no bloom, blue: specular); a blocker keeps only the alpha. The 3D client reads these overlays as a mask of
// the pixels that stay lit in the dark (godot/scripts/Shared/Icons/AppearanceCompositor.cs) instead of BYOND's plane
// masters. The movable's own whole-sprite blocker is not made (DEVIATION(DV1600), game/atoms_movable.cs).

public static partial class GlobalProcs
{
    /// Produces a mutable appearance glued to the [EMISSIVE_PLANE] dyed to be the [EMISSIVE_COLOR].
    // tg: code/__HELPERS/lighting.dm:2
    public static object emissive_appearance(object icon = null, string icon_state = null, atom offset_spokesman = null, float? layer = null, float? alpha = null, float? appearance_flags = null, object offset_const = null, float? effect_type = null)
    {
        icon_state ??= "";
        alpha ??= 255;
        appearance_flags ??= NONE;
        effect_type ??= EMISSIVE_BLOOM;
        if ((layer == null || layer == FLOAT_LAYER) && Dm.truthy(IS_TOPDOWN_PLANE(offset_spokesman.plane)))
            layer = TOPDOWN_TO_EMISSIVE_LAYER(offset_spokesman.layer);
        else if (layer == null)
            layer = FLOAT_LAYER;

        mutable_appearance appearance = (mutable_appearance)mutable_appearance(icon, icon_state, layer, offset_spokesman, EMISSIVE_PLANE, 255, Dm.bitor(appearance_flags.Value, EMISSIVE_APPEARANCE_FLAGS), offset_const);
        if (alpha == 255)
        {
            switch (effect_type)
            {
                case EMISSIVE_NO_BLOOM:
                    appearance.color = GLOB.emissive_color_no_bloom;
                    break;
                case EMISSIVE_BLOOM:
                    appearance.color = GLOB.emissive_color;
                    break;
                case EMISSIVE_SPECULAR:
                    appearance.color = GLOB.specular_color;
                    break;
            }
        }
        else
        {
            float alpha_ratio = alpha.Value / 255;
            switch (effect_type)
            {
                case EMISSIVE_NO_BLOOM:
                    appearance.color = _EMISSIVE_COLOR_NO_BLOOM(alpha_ratio);
                    break;
                case EMISSIVE_BLOOM:
                    appearance.color = _EMISSIVE_COLOR(alpha_ratio);
                    break;
                case EMISSIVE_SPECULAR:
                    appearance.color = _SPECULAR_COLOR(alpha_ratio);
                    break;
            }
        }

        // tg: :27-29  if(PERFORM_ALL_TESTS(focus_only/invalid_emissives)) the missing icon state's stack_trace: a CI focus
        // test, FALSE in production (rules 1.7)
        return appearance;
    }

    // This is a semi hot proc, so we micro it. saves maybe 150ms
    // tg: code/__HELPERS/lighting.dm:36
    public static object fast_emissive_blocker(atom make_blocker = null)
    {
        mutable_appearance blocker = Dm.@new<mutable_appearance>();
        blocker.icon = make_blocker.icon;
        blocker.icon_state = make_blocker.icon_state;
        // blocker.layer = FLOAT_LAYER // Implied, FLOAT_LAYER is default for appearances
        // If we keep this on a FLOAT_LAYER on a topdown object it'll render ontop of everything
        // So we need to force it to render at a saner layer
        if (Dm.truthy(IS_TOPDOWN_PLANE(make_blocker.plane)))
            blocker.layer = TOPDOWN_TO_EMISSIVE_LAYER(make_blocker.layer);
        Dm.combine(ref blocker.appearance_flags, Dm.bitor(make_blocker.appearance_flags, EMISSIVE_APPEARANCE_FLAGS));
        blocker.dir = make_blocker.dir;
        if (make_blocker.alpha == 255)
            blocker.color = GLOB.em_block_color;
        else
        {
            float alpha_ratio = make_blocker.alpha / 255;
            blocker.color = _EM_BLOCK_COLOR(alpha_ratio);
        }

        // Note, we are ok with null turfs, that's not an error condition we'll just default to 0, the error would be
        // Not passing ANYTHING in, key difference
        SET_PLANE_EXPLICIT(blocker, EMISSIVE_PLANE, make_blocker);
        return blocker;
    }

    /// Produces a mutable appearance glued to the [EMISSIVE_PLANE] dyed to be the [EM_BLOCK_COLOR].
    // tg: code/__HELPERS/lighting.dm:59
    public static object emissive_blocker(object icon = null, string icon_state = null, atom offset_spokesman = null, float? layer = null, float? alpha = null, float? appearance_flags = null, object offset_const = null)
    {
        icon_state ??= "";
        alpha ??= 255;
        appearance_flags ??= NONE;
        if (layer == null)
        {
            if (Dm.truthy(IS_TOPDOWN_PLANE(offset_spokesman.plane)))
                layer = TOPDOWN_TO_EMISSIVE_LAYER(offset_spokesman.layer);
            else
                layer = FLOAT_LAYER;
        }
        mutable_appearance appearance = (mutable_appearance)mutable_appearance(icon, icon_state, layer, offset_spokesman, EMISSIVE_PLANE, alpha, Dm.bitor(appearance_flags.Value, EMISSIVE_APPEARANCE_FLAGS), offset_const);
        if (alpha == 255)
            appearance.color = GLOB.em_block_color;
        else
        {
            float alpha_ratio = alpha.Value / 255;
            appearance.color = _EM_BLOCK_COLOR(alpha_ratio);
        }
        return appearance;
    }

    /// Takes a non area atom and a threshold
    /// Makes it block emissive with any pixels with more alpha then that threshold, with the rest allowing the light to pass
    /// Returns a list of objects, automatically added to your vis_contents, that apply this effect
    /// QDEL them when appropriate
    // tg: code/__HELPERS/lighting.dm:77
    public static DmList partially_block_emissives(atom make_blocker = null, float alpha_to_leave = 0)
    {
        // A chain of BYOND render relays (render_target, render_source and the render_step objects in vis_contents) whose
        // client side the port does not have; its one caller is the glass floor (turfs/open/floor/glass.dm:51).
        Dm.NotTranslated("code/__HELPERS/lighting.dm:77", "partially_block_emissives: the render relay chain of a partial emissive blocker (the glass floor's)");
        return null;
    }
}
