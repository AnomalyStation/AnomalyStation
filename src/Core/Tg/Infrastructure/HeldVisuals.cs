namespace Anomaly.Core.Tg;

/// <summary>
/// The visuals a thing holds in its <c>vis_contents</c> that are no part of its picture for the clients: each is an entity of its own there, or is drawn apart.
/// </summary>
public static class HeldVisuals
{
    public static bool IsOwnThing(atom_movable v) => IsHeld(v) || IsInner(v) || IsInside(v);

    /// <summary>
    /// One in nullspace: a flick visual, a visual helper (the cryo cell's occupant), a unique vis overlay, an aquarium's fish (made in nullspace by the content's
    /// <c>aquarium_content</c> component; its swimming is its own <c>animate()</c> chain).
    /// </summary>
    public static bool IsHeld(atom_movable v)
        => v is atom_movable_flick_visual or atom_movable_visual or obj_effect_aquarium || v is obj_effect_overlay_vis { cache_expiration: -1 };

    /// <summary>One drawn in its holder's picture that is not in nullspace: the eyelid effect and the big manipulator's arm.</summary>
    public static bool IsInner(atom_movable v) => v is obj_effect_abstract_eyelid_effect or obj_effect_big_manipulator_arm;

    /// <summary>One that sits inside its host and joins its <c>vis_contents</c>: a gun's firing effect, and the smart SMG's lock on the mob its bullets home on.</summary>
    public static bool IsInside(atom_movable v) => v is obj_effect_temp_visual_dir_setting_firing_effect or obj_effect_temp_visual_smartgun_target;
}
