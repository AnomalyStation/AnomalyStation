// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/cult_armor.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the cult's robes, hoods, armour and the zealot's blindfold. The var blocks are generated.

// tg: code/modules/antagonists/cult/cult_armor.dm:55
public partial class obj_item_clothing_suit_hooded_cultrobes_alt : obj_item_clothing_suit_hooded_cultrobes
{
    // tg: code/modules/antagonists/cult/cult_armor.dm:62
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_equipment_bodypart_texture), BODY_ZONE_CHEST, typeof(datum_bodypart_texture_mesh_cult)));
        return dot;
    }
}

// tg: code/modules/antagonists/cult/cult_armor.dm:65
public partial class obj_item_clothing_head_hooded_cult_hoodie_alt : obj_item_clothing_head_hooded_cult_hoodie
{
    // tg: code/modules/antagonists/cult/cult_armor.dm:71
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_equipment_bodypart_texture), BODY_ZONE_HEAD, typeof(datum_bodypart_texture_mesh_cult)));
        return dot;
    }
}

// tg: code/modules/antagonists/cult/cult_armor.dm:96
public partial class obj_item_clothing_suit_hooded_cultrobes_alt_ghost : obj_item_clothing_suit_hooded_cultrobes_alt
{
    // tg: code/modules/antagonists/cult/cult_armor.dm:100
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        ADD_TRAIT(this, TRAIT_NODROP, CULT_TRAIT);
        return dot;
    }
}

// tg: code/modules/antagonists/cult/cult_armor.dm:109
public partial class obj_item_clothing_suit_hooded_cultrobes_hardened : obj_item_clothing_suit_hooded_cultrobes
{
    // tg: code/modules/antagonists/cult/cult_armor.dm:123
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        RegisterSignal(this, COMSIG_BIBLE_SMACKED, nameof(on_bible_smacked));
        Waiting.NoSleep(AddElement(typeof(datum_element_equipment_bodypart_texture), BODY_ZONE_CHEST, typeof(datum_bodypart_texture_mesh_cult)));
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_armor.dm:128
    public virtual object on_bible_smacked(obj_item_book_bible source = null, mob user = null, params object[] __extra)
    {
        Waiting.Detach(attempt_exorcism(user as mob_living));
        return COMSIG_END_BIBLE_CHAIN;
    }

    /**
     * attempt_exorcism: called from on_bible_smacked, takes time and if successful
     * turns into a new set of chaplain clothes
     *
     * Arguments:
     * * exorcist: user who is attempting to remove the spirit
     */
    // tg: code/modules/antagonists/cult/cult_armor.dm:140
    public virtual async DmTask attempt_exorcism(mob_living exorcist = null)
    {
        if (Dm.truthy(IS_CULTIST(exorcist)))
            return;
        balloon_alert(exorcist, I18n.T("exorcising..."));
        playsound(this, Dm.resource("sound/effects/hallucinations/veryfar_noise.ogg"), 40, TRUE);
        if (!Dm.truthy(await do_after(exorcist, 4 * SECONDS, target: this)))
            return;
        playsound(this, Dm.resource("sound/effects/pray_chaplain.ogg"), 60, TRUE);

        exorcist.visible_message(span_notice(I18n.T("[] purifies []!", exorcist, this)));
        var new_item = Dm.@new((Type)(GLOB.holy_armor_type ?? pick(subtypesof(typeof(obj_item_storage_box_holy))))) as obj_item;
        //take everything out and delete the box.
        foreach (obj_item storage_items in Dm.each<obj_item>(new_item.contents))
            await storage_items.forceMove(get_turf(this));
        qdel(new_item);
        qdel(this);
    }

    // tg: code/modules/antagonists/cult/cult_armor.dm:177
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (Dm.truthy(Dm.bitand(slot_flags, slot)))
            START_PROCESSING(SSprocessing, this);
    }

    // tg: code/modules/antagonists/cult/cult_armor.dm:182
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        STOP_PROCESSING(SSprocessing, this);
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_armor.dm:187
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        var wearer = loc as mob_living_carbon;
        if (wearer == null || Dm.truthy(IS_CULTIST(wearer)))
            return null;
        if (!SPT_PROB(15, seconds_per_tick))
            return null;
        var bone_to_wound = pick(wearer.get_bodyparts()) as obj_item_bodypart;
        Type wound_type = pick(Dm.list(typeof(datum_wound_blunt_bone_moderate), typeof(datum_wound_pierce_bleed_moderate))) as Type;
        var wound_of_choice = Dm.@new(wound_type) as datum_wound;
        Waiting.NoSleep(wound_of_choice.apply_wound(bone_to_wound, wound_source: "cultist robes"));
        to_chat(wearer, span_alert(I18n.T("[] starts glowing and you suddenly notice injuries all over yourself!", this)));
        return null;
    }
}

// tg: code/modules/antagonists/cult/cult_armor.dm:204
public partial class obj_item_clothing_head_hooded_cult_hoodie_hardened : obj_item_clothing_head_hooded_cult_hoodie
{
    // tg: code/modules/antagonists/cult/cult_armor.dm:216
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_equipment_bodypart_texture), BODY_ZONE_HEAD, typeof(datum_bodypart_texture_mesh_cult)));
        return dot;
    }
}

// tg: code/modules/antagonists/cult/cult_armor.dm:231
public partial class obj_item_clothing_suit_hooded_cultrobes_cult_shield : obj_item_clothing_suit_hooded_cultrobes
{
    // tg: code/modules/antagonists/cult/cult_armor.dm:249
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddComponent(
            typeof(datum_component_shielded),
            Dm.named("recharge_start_delay", 0 * SECONDS),
            Dm.named("shield_icon_file", Dm.resource("icons/effects/cult.dmi")),
            Dm.named("shield_icon", "shield-cult"),
            Dm.named("run_hit_callback", Dm.@new<datum_callback>(this, nameof(shield_damaged)))));
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_armor.dm:259
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(IS_CULTIST(user)))
        {
            to_chat(user, span_cult_large(I18n.T("\"I wouldn't advise that.\"")));
            to_chat(user, span_warning(I18n.T("An overwhelming sense of nausea overpowers you!")));
            var living = user as mob_living;
            await living.dropItemToGround(this, TRUE);
            await living.set_dizzy_if_lower(1 * MINUTES);
            await living.Paralyze(100);
        }
    }

    ///Callback when the shield breaks, since cult robes are stupid and have different effects.
    // tg: code/modules/antagonists/cult/cult_armor.dm:269
    public virtual object shield_damaged(mob_living wearer = null, object attack_text = null, float? new_current_charges = null)
    {
        wearer.visible_message(span_danger(I18n.T("[]'s robes neutralize [] in a burst of blood-red sparks!", wearer, attack_text)));
        Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(wearer));
        if (new_current_charges == 0)
            wearer.visible_message(span_danger(I18n.T("The runed shield around [] suddenly disappears!", wearer)));
        return null;
    }
}

// tg: code/modules/antagonists/cult/cult_armor.dm:289
public partial class obj_item_clothing_glasses_hud_health_night_cultblind : obj_item_clothing_glasses_hud_health_night
{
    // tg: code/modules/antagonists/cult/cult_armor.dm:303
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (Dm.truthy(Dm.bitand(slot_flags, slot)))
            START_PROCESSING(SSprocessing, this);
    }

    // tg: code/modules/antagonists/cult/cult_armor.dm:308
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        STOP_PROCESSING(SSprocessing, this);
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_armor.dm:313
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        var wearer = loc as mob_living_carbon;
        if (wearer == null || Dm.truthy(IS_CULTIST(wearer)))
            return null;
        var eyes = wearer.get_organ_slot(ORGAN_SLOT_EYES) as obj_item_organ_eyes;
        if (eyes == null)
            return null;
        if (!Dm.truthy(Waiting.NoSleep(eyes.apply_organ_damage(1))))
            return null;
        if (SPT_PROB(3, seconds_per_tick))
            to_chat(wearer, span_danger(I18n.T("You feel [] digging into your eyes, burning [] up!", this, eyes.p_them())));
        return null;
    }
}
