// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/heretic_armor.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The eldritch robes and their hood (heretic_armor.dm:1-99), the armour the Armorer's Ritual makes, and the Scorched Mantle of the
// Path of Ash. The robes of the other paths (blade, cosmic, flesh, lock, moon, rust, void) and the void cloak come with their paths.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Eldritch armor. Looks cool, hood lets you cast heretic spells.
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:6
public partial class obj_item_clothing_suit_hooded_cultrobes_eldritch : obj_item_clothing_suit_hooded_cultrobes
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:27
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (texture_type != null)
            Waiting.NoSleep(AddElement(typeof(datum_element_equipment_bodypart_texture), BODY_ZONE_CHEST, texture_type));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:32
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(Dm.bitand(slot_flags, slot)))
            return;
        if (!IS_HERETIC(user))
        {
            robes_side_effect(user as mob_living);
            return;
        }
        // Heretic equipped the robes? Grant them the effects
        on_robes_gained(user as mob_living);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:42
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        on_robes_lost(user as mob_living);
        return dot;
    }

    /// Adds effects to the user when they equip their robes
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:47
    public virtual void on_robes_gained(mob_living user = null)
    {
    }

    /// Removes any effects that our robes have, returns `TRUE` if the item dropped was not robes
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:51
    public virtual void on_robes_lost(mob_living user = null)
    {
    }

    /// Applies a punishment to the user when the robes are equipped
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:55
    public virtual void robes_side_effect(mob_living user = null)
    {
        // SHOULD_NOT_SLEEP: a sleep here would break the timing.
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:58
    public virtual bool is_equipped(mob wearer = null)
        => Dm.truthy(Dm.bitand(wearer.get_slot_by_item(this), slot_flags));

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:61
    public override void on_hood_up(obj_item_clothing_head_hooded hood = null)
    {
        hood_up = TRUE;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:64
    public override void on_hood_down(obj_item_clothing_head_hooded hood = null)
    {
        hood_up = FALSE;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:67
public partial class obj_item_clothing_head_hooded_cult_hoodie_eldritch : obj_item_clothing_head_hooded_cult_hoodie
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:82
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (texture_type != null)
            Waiting.NoSleep(AddElement(typeof(datum_element_equipment_bodypart_texture), BODY_ZONE_HEAD, texture_type));
        return dot;
    }
}

// Ash
// Prevents fire from decaying while worn, also passively generates fire via the toggle
// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:102
public partial class obj_item_clothing_suit_hooded_cultrobes_eldritch_ash : obj_item_clothing_suit_hooded_cultrobes_eldritch
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:123
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_radiation_protected_clothing)));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:127
    public override void on_robes_gained(mob_living user = null)
    {
        if (!isliving(user))
            return;
        user.fire_stack_decay_rate = 0;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:133
    public override void on_robes_lost(mob_living user = null)
    {
        if (!isliving(user))
            return;
        user.fire_stack_decay_rate = Dm.initial(user, (mob_living p) => p.fire_stack_decay_rate);
        if (Dm.truthy(flame_generation))
            toggle_flames(user);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:141
    public override void robes_side_effect(mob_living user = null)
    {
        if (user is not mob_living_carbon victim)
            return;
        int iteration = 0;
        foreach (obj_item_bodypart limb in Dm.each<obj_item_bodypart>(victim.get_bodyparts()))
        {
            if (limb is obj_item_bodypart_head || limb is obj_item_bodypart_chest)
                continue;
            iteration++;
            _addtimer(Dm.@new<datum_callback>(this, nameof(burn_limbs), limb), 1 * SECONDS * iteration, file: "code/modules/antagonists/heretic/items/heretic_armor.dm", line: 149);
        }
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:152
    public virtual void burn_limbs(obj_item_bodypart limb = null)
    {
        if (QDELETED(limb) || limb.owner == null || !is_equipped(limb.owner))
            return;
        Waiting.NoSleep(limb.dismember(BURN));
    }

    /// Starts/Stops the passive generation of fire stacks on our wearer
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:168
    public virtual void toggle_flames(mob_living user = null)
    {
        flame_generation = Dm.truthy(flame_generation) ? FALSE : TRUE;

        if (Dm.truthy(flame_generation))
            START_PROCESSING(SSobj, this);
        else
        {
            Waiting.NoSleep(user.extinguish());
            STOP_PROCESSING(SSobj, this);
        }

        user.balloon_alert(user, Dm.truthy(flame_generation) ? I18n.T("enabled") : I18n.T("disabled"));
        user.fire_stack_decay_rate = Dm.truthy(flame_generation) ? 0 : Dm.initial(user, (mob_living p) => p.fire_stack_decay_rate);
        // Extinguishes the wearer after they disable the flames
    }

    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:181
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (!(flame_creation <= world.time)) // !COOLDOWN_FINISHED(src, flame_creation)
            return null;
        if (loc is not mob_living wearer)
        {
            STOP_PROCESSING(SSobj, this);
            flame_generation = FALSE;
            return null;
        }
        flame_creation = world.time + 5 * SECONDS; // COOLDOWN_START(src, flame_creation, 5 SECONDS)
        Waiting.NoSleep(wearer.adjust_fire_stacks(1));
        wearer.ignite_mob(TRUE);
        return null;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_armor.dm:162
public partial class datum_action_item_action_toggle_flames : datum_action_item_action_toggle
{
    // tg: code/modules/antagonists/heretic/items/heretic_armor.dm:162
    public override async DmTask<object> do_effect(object trigger_flags = null)
    {
        if (target is not obj_item_clothing_suit_hooded_cultrobes_eldritch_ash item_target)
            return FALSE;
        item_target.toggle_flames(owner as mob_living);
        await DmTask.CompletedTask;
        return null;
    }
}
