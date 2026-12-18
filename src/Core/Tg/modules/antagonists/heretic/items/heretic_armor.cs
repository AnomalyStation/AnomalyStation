// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/heretic_armor.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The eldritch robes and their hood (heretic_armor.dm:1-99), the armour the Armorer's Ritual makes. The robes of each path
// (ash, blade, cosmic, flesh, lock, moon, rust, void) and the void cloak come with their paths.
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
