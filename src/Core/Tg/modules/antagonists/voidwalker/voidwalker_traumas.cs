// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/voidwalker/voidwalker_traumas.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the voided traumas. The voidwalker's victims come back space-textured, pacifist, mute, banned from space and
// vomiting nebula; the cosmic skull's stable version gives space immunity and a slow pass through glass instead. Neither is gained at
// random. The var blocks are generated.

/// Curse brain trauma that makes someone space textured, mute, pacifist and forbids them from entering space
// tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:2
public partial class datum_brain_trauma_voided : datum_brain_trauma
{
    /// Statis list of all possible space colors
    // tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:22  var/static/list/space_colors
    public static DmList space_colors => TgState.Current.datum_brain_trauma_voided__space_colors;

    // tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:28
    public override async DmTask<object> on_gain()
    {
        object dot = await base.on_gain();

        if (prob(coloring_chance))
            space_color = Dm.str(pick(space_colors));

        owner.add_traits(traits_to_apply, REF(this));
        if (Dm.truthy(ban_from_space))
            await owner.AddComponent(typeof(datum_component_banned_from_space));

        if (!Dm.truthy(is_on_a_planet(owner)))
            await owner.AddComponent(typeof(datum_component_planet_allergy));

        await owner.AddComponent(typeof(datum_component_debris_bleeder),
            Dm.list(Dm.kv(typeof(obj_effect_spawner_random_glass_shards), 20), Dm.kv(typeof(obj_effect_spawner_random_glass_debris), 0)),
            BRUTE, SFX_SHATTER, Dm.named("sound_threshold", 20));

        RegisterSignal(owner, COMSIG_CARBON_ATTACH_LIMB, nameof(texture_limb)); //also catch new limbs being attached
        RegisterSignal(owner, COMSIG_CARBON_REMOVE_LIMB, nameof(untexture_limb)); //and remove it from limbs if they go away

        foreach (obj_item_bodypart bodypart in Dm.each<obj_item_bodypart>(owner.get_bodyparts()))
            texture_limb(owner, bodypart);

        MODIFY_PHYSIOLOGY(owner, BRUTE, brute_mod);

        //your underwear is belong to us
        if (ishuman(owner))
        {
            var human = (mob_living_carbon_human)owner; //CARBON WILL NEVER BE REAL!!!!!
            human.underwear = "Nude";
            human.undershirt = "Nude";
            human.socks = "Nude";
        }

        await owner.update_body();
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:62
    public override async DmTask on_lose(object silent = null)
    {
        await base.on_lose(silent);

        owner.remove_traits(traits_to_apply, REF(this));
        UnregisterSignal(owner, Dm.list(COMSIG_CARBON_ATTACH_LIMB, COMSIG_CARBON_REMOVE_LIMB));
        if (Dm.truthy(ban_from_space))
            qdel(owner.GetComponent(typeof(datum_component_banned_from_space)) as datum);
        qdel(owner.GetComponent(typeof(datum_component_planet_allergy)) as datum);
        qdel(owner.GetComponent(typeof(datum_component_debris_bleeder)) as datum);

        MODIFY_PHYSIOLOGY(owner, BRUTE, 1 / brute_mod);

        foreach (obj_item_bodypart bodypart in Dm.each<obj_item_bodypart>(owner.get_bodyparts()))
            untexture_limb(owner, bodypart);
        await owner.update_body();
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:78
    public override async DmTask on_life(object seconds_per_tick = null)
    {
        await base.on_life(seconds_per_tick);

        if (prob(vomit_frequency))
            await owner.vomit(MOB_VOMIT_KNOCKDOWN, vomit_type: typeof(obj_effect_decal_cleanable_vomit_nebula), distance: 0);
    }

    /// Apply the space texture
    // tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:85
    [SignalHandler]
    public virtual void texture_limb(atom source = null, obj_item_bodypart limb = null)
    {
        // Not updating because on_gain/on_lose() call it down the line, and calls coming from comsigs update the owner's body themselves
        Waiting.NoSleep(limb.add_bodypart_texture(bodypart_texture_type, update: FALSE));
        limb.add_color_override(space_color, LIMB_COLOR_VOIDWALKER_CURSE);
        if (istype(limb, typeof(obj_item_bodypart_head)))
        {
            var head = (obj_item_bodypart_head)limb;
            head.head_flags = Dm.bitand(head.head_flags, ~(int)HEAD_EYESPRITES);
        }
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:95
    [SignalHandler]
    public virtual void untexture_limb(atom source = null, obj_item_bodypart limb = null)
    {
        Waiting.NoSleep(limb.remove_bodypart_texture(bodypart_texture_type, update: FALSE));
        limb.remove_color_override(LIMB_COLOR_VOIDWALKER_CURSE);

        if (istype(limb, typeof(obj_item_bodypart_head)))
        {
            var head = (obj_item_bodypart_head)limb;
            head.head_flags = Dm.initial(head.GetType(), (obj_item_bodypart_head p) => p.head_flags);
        }
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:106
    public override void on_death()
    {
        base.on_death();

        if (Dm.truthy(is_on_a_planet(owner)))
            qdel(this);
    }
}

/// Positive version of the previous. Get space immunity and the ability to slowly move through glass (but you still get muted)
// tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:113
public partial class datum_brain_trauma_voided_stable : datum_brain_trauma_voided
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:119
    public override async DmTask<object> on_gain()
    {
        object dot = await base.on_gain();

        await owner.AddComponent(typeof(datum_component_glass_passer), 2 * SECONDS, 2 * SECONDS);
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:124
    public override async DmTask on_lose(object silent = null)
    {
        await base.on_lose(silent);

        qdel(owner.GetComponent(typeof(datum_component_glass_passer)) as datum);
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_traumas.dm:22
    internal DmList datum_brain_trauma_voided__space_colors = Dm.list("#00ccff", "#b12bff", "#ff7f3a", "#ff1c55", "#ff7597", "#28ff94", "#0fcfff", "#ff8b4c", "#ffc425", "#2dff96", "#1770ff", "#ff3f31", "#ffba3b");
}
