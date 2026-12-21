// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/equipment/glands/heal.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:3
public partial class obj_item_organ_heart_gland_heal : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:1 (REJECTION_VOMIT_FLAGS)
    private static readonly float REJECTION_VOMIT_FLAGS = Dm.bitor(Dm.bitor(Dm.bitor(MOB_VOMIT_BLOOD, MOB_VOMIT_STUN), MOB_VOMIT_KNOCKDOWN), MOB_VOMIT_FORCE);

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:13
    public override async DmTask activate()
    {
        if (!Dm.truthy(Dm.bitand(owner.mob_biotypes, MOB_ORGANIC)))
            return;

        foreach (object implant in Dm.each(owner.implants))
        {
            await reject_implant(implant as obj_item_implant);
            return;
        }

        foreach (object organ in Dm.each(owner.organs))
        {
            if (organ is obj_item_organ_cyberimp)
            {
                await reject_cyberimp(organ as obj_item_organ_cyberimp);
                return;
            }
        }

        var appendix = owner.get_organ_slot(ORGAN_SLOT_APPENDIX) as obj_item_organ_appendix;
        if ((appendix == null && !HAS_TRAIT(owner, TRAIT_NOHUNGER)) || (appendix != null && (Dm.truthy(Dm.bitand(appendix.organ_flags, ORGAN_FAILING)) || Dm.truthy(IS_ROBOTIC_ORGAN(appendix)))))
        {
            await replace_appendix(appendix);
            return;
        }

        var liver = owner.get_organ_slot(ORGAN_SLOT_LIVER) as obj_item_organ_liver;
        if ((liver == null && !HAS_TRAIT(owner, TRAIT_LIVERLESS_METABOLISM)) || (liver != null && (Dm.gt(liver.damage, liver.high_threshold) || Dm.truthy(IS_ROBOTIC_ORGAN(liver)))))
        {
            await replace_liver(liver);
            return;
        }

        var lungs = owner.get_organ_slot(ORGAN_SLOT_LUNGS) as obj_item_organ_lungs;
        if ((lungs == null && !HAS_TRAIT(owner, TRAIT_NOBREATH)) || (lungs != null && (Dm.gt(lungs.damage, lungs.high_threshold) || Dm.truthy(IS_ROBOTIC_ORGAN(lungs)))))
        {
            await replace_lungs(lungs);
            return;
        }

        var stomach = owner.get_organ_slot(ORGAN_SLOT_STOMACH) as obj_item_organ_stomach;
        if ((stomach == null && !HAS_TRAIT(owner, TRAIT_NOHUNGER)) || (stomach != null && (Dm.gt(stomach.damage, stomach.high_threshold) || Dm.truthy(IS_ROBOTIC_ORGAN(stomach)))))
        {
            await replace_stomach(stomach);
            return;
        }

        var eyes = owner.get_organ_slot(ORGAN_SLOT_EYES) as obj_item_organ_eyes;
        if (eyes == null || Dm.gt(eyes.damage, eyes.low_threshold) || Dm.truthy(IS_ROBOTIC_ORGAN(eyes)))
        {
            await replace_eyes(eyes);
            return;
        }

        DmList limb_list = Dm.list(BODY_ZONE_L_ARM, BODY_ZONE_R_ARM, BODY_ZONE_L_LEG, BODY_ZONE_R_LEG);
        foreach (object zone in Dm.each(limb_list))
        {
            var limb = owner.get_bodypart(zone as string) as obj_item_bodypart;
            if (limb == null)
            {
                await replace_limb(zone);
                return;
            }
            if (Dm.num(limb.get_damage()) >= Dm.num(limb.max_damage) / 2 || (!Dm.truthy(IS_ORGANIC_LIMB(limb)) && !HAS_TRAIT(owner, TRAIT_NODISMEMBER)))
            {
                await replace_limb(zone, limb);
                return;
            }
        }

        if (Dm.num(owner.get_tox_loss()) > 40)
        {
            await replace_blood();
            return;
        }
        float tox_amount = 0;
        foreach (object T in Dm.each((owner.reagents as datum_reagents).reagent_list))
        {
            if (T is datum_reagent_toxin toxin)
                tox_amount += Dm.num((owner.reagents as datum_reagents).get_reagent_amount(toxin.GetType()));
        }
        if (tox_amount > 10)
        {
            await replace_blood();
            return;
        }
        if (Dm.num(owner.get_blood_volume()) < BLOOD_VOLUME_OKAY)
        {
            owner.set_blood_volume(BLOOD_VOLUME_NORMAL);
            to_chat(owner, span_warning(I18n.T("You feel your blood pulsing within you.")));
            return;
        }

        var chest = owner.get_bodypart(BODY_ZONE_CHEST) as obj_item_bodypart_chest;
        if (Dm.num(chest.get_damage()) >= Dm.num(chest.max_damage) / 4 || !Dm.truthy(IS_ORGANIC_LIMB(chest)))
        {
            await replace_chest(chest);
            return;
        }
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:97
    public virtual async DmTask reject_implant(obj_item_implant implant = null)
    {
        owner.visible_message(span_warning(Dm.text("[] vomits up a tiny mangled implant!", owner)), span_userdanger(I18n.T("You suddenly vomit up a tiny mangled implant!")));
        await owner.vomit(REJECTION_VOMIT_FLAGS, lost_nutrition: 0);
        await implant.removed(owner);
        qdel(implant);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:104
    public virtual async DmTask reject_cyberimp(obj_item_organ_cyberimp implant = null)
    {
        owner.visible_message(span_warning(Dm.text("[] vomits up his []!", owner, implant.name)), span_userdanger(Dm.text("You suddenly vomit up your []!", implant.name)));
        await owner.vomit(REJECTION_VOMIT_FLAGS, lost_nutrition: 0);
        await implant.Remove(owner);
        await implant.forceMove(owner.drop_location() as atom);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:111
    public virtual async DmTask replace_appendix(obj_item_organ_appendix appendix = null)
    {
        if (appendix != null)
        {
            await owner.vomit(REJECTION_VOMIT_FLAGS, lost_nutrition: 0);
            await appendix.Remove(owner);
            await appendix.forceMove(owner.drop_location() as atom);
            owner.visible_message(span_warning(Dm.text("[] vomits up his []!", owner, appendix.name)), span_userdanger(Dm.text("You suddenly vomit up your []!", appendix.name)));
        }
        else
        {
            to_chat(owner, span_warning(I18n.T("You feel a weird rumble in your bowels...")));
        }

        Type appendix_type = typeof(obj_item_organ_appendix);
        var species = (owner as mob_living_carbon_human)?.dna?.species as datum_species;
        if (species?.mutantappendix != null)
            appendix_type = species.mutantappendix;
        var new_appendix = Dm.@new(appendix_type) as obj_item_organ_appendix;
        await new_appendix.Insert(owner);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:128
    public virtual async DmTask replace_liver(obj_item_organ_liver liver = null)
    {
        if (liver != null)
        {
            owner.visible_message(span_warning(Dm.text("[] vomits up his []!", owner, liver.name)), span_userdanger(Dm.text("You suddenly vomit up your []!", liver.name)));
            await owner.vomit(REJECTION_VOMIT_FLAGS, lost_nutrition: 0);
            await liver.Remove(owner);
            await liver.forceMove(owner.drop_location() as atom);
        }
        else
        {
            to_chat(owner, span_warning(I18n.T("You feel a weird rumble in your bowels...")));
        }

        Type liver_type = typeof(obj_item_organ_liver);
        var species = (owner as mob_living_carbon_human)?.dna?.species as datum_species;
        if (species?.mutantliver != null)
            liver_type = species.mutantliver;
        var new_liver = Dm.@new(liver_type) as obj_item_organ_liver;
        await new_liver.Insert(owner);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:145
    public virtual async DmTask replace_lungs(obj_item_organ_lungs lungs = null)
    {
        if (lungs != null)
        {
            owner.visible_message(span_warning(Dm.text("[] vomits up his []!", owner, lungs.name)), span_userdanger(Dm.text("You suddenly vomit up your []!", lungs.name)));
            await owner.vomit(REJECTION_VOMIT_FLAGS, lost_nutrition: 0);
            await lungs.Remove(owner);
            await lungs.forceMove(owner.drop_location() as atom);
        }
        else
        {
            to_chat(owner, span_warning(I18n.T("You feel a weird rumble inside your chest...")));
        }

        Type lung_type = typeof(obj_item_organ_lungs);
        var species = (owner as mob_living_carbon_human)?.dna?.species as datum_species;
        if (species?.mutantlungs != null)
            lung_type = species.mutantlungs;
        var new_lungs = Dm.@new(lung_type) as obj_item_organ_lungs;
        await new_lungs.Insert(owner);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:162
    public virtual async DmTask replace_stomach(obj_item_organ_stomach stomach = null)
    {
        if (stomach != null)
        {
            owner.visible_message(span_warning(Dm.text("[] vomits up his []!", owner, stomach.name)), span_userdanger(Dm.text("You suddenly vomit up your []!", stomach.name)));
            await owner.vomit(REJECTION_VOMIT_FLAGS, lost_nutrition: 0);
            await stomach.Remove(owner);
            await stomach.forceMove(owner.drop_location() as atom);
        }
        else
        {
            to_chat(owner, span_warning(I18n.T("You feel a weird rumble in your bowels...")));
        }

        Type stomach_type = typeof(obj_item_organ_stomach);
        var species = (owner as mob_living_carbon_human)?.dna?.species as datum_species;
        if (species?.mutantstomach != null)
            stomach_type = species.mutantstomach;
        var new_stomach = Dm.@new(stomach_type) as obj_item_organ_stomach;
        await new_stomach.Insert(owner);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:179
    public virtual async DmTask replace_eyes(obj_item_organ_eyes eyes = null)
    {
        if (eyes != null)
        {
            owner.visible_message(span_warning(Dm.text("[]'s [] fall out of their sockets!", owner, eyes.name)), span_userdanger(Dm.text("Your [] fall out of their sockets!", eyes.name)));
            playsound(owner, "sound/effects/splat.ogg", 50, TRUE);
            await eyes.Remove(owner);
            await eyes.forceMove(owner.drop_location() as atom);
        }
        else
        {
            to_chat(owner, span_warning(I18n.T("You feel a weird rumble behind your eye sockets...")));
        }

        _addtimer(Dm.@new<datum_callback>(this, nameof(finish_replace_eyes)), rand(10 * SECONDS, 20 * SECONDS), file: "code/modules/antagonists/abductor/equipment/glands/heal.dm", line: 189);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:191
    public virtual async DmTask finish_replace_eyes()
    {
        Type eye_type = typeof(obj_item_organ_eyes);
        var species = (owner as mob_living_carbon_human)?.dna?.species as datum_species;
        if (species?.mutanteyes != null)
            eye_type = species.mutanteyes;
        var new_eyes = Dm.@new(eye_type) as obj_item_organ_eyes;
        await new_eyes.Insert(owner);
        owner.visible_message(span_warning(Dm.text("A pair of new eyes suddenly inflates into []'s eye sockets!", owner)), span_userdanger(I18n.T("A pair of new eyes suddenly inflates into your eye sockets!")));
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:199
    public virtual async DmTask replace_limb(object body_zone = null, obj_item_bodypart limb = null)
    {
        if (limb != null)
        {
            owner.visible_message(span_warning(Dm.text("[]'s [] suddenly detaches from [] body!", owner, limb.plaintext_zone, owner.p_their())), span_userdanger(Dm.text("Your [] suddenly detaches from your body!", limb.plaintext_zone)));
            playsound(owner, SFX_DESECRATION, 50, TRUE, -1);
            await limb.drop_limb();
        }
        else
        {
            to_chat(owner, span_warning(Dm.text("You feel a weird tingle in your []... even if you don't have one.", parse_zone(body_zone))));
        }

        _addtimer(Dm.@new<datum_callback>(this, nameof(finish_replace_limb), body_zone), rand(15 * SECONDS, 30 * SECONDS), file: "code/modules/antagonists/abductor/equipment/glands/heal.dm", line: 208);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:210
    public virtual async DmTask finish_replace_limb(object body_zone = null)
    {
        owner.visible_message(span_warning(Dm.text("With a loud snap, []'s [] rapidly grows back from [] body!", owner, parse_zone(body_zone), owner.p_their())),
            span_userdanger(Dm.text("With a loud snap, your [] rapidly grows back from your body!", parse_zone(body_zone))),
            span_warning(I18n.T("Your hear a loud snap.")));
        playsound(owner, "sound/effects/magic/demon_consume.ogg", 50, TRUE);
        await owner.regenerate_limb(body_zone);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:218
    public virtual async DmTask replace_blood()
    {
        owner.visible_message(span_warning(Dm.text("[] starts vomiting huge amounts of blood!", owner)), span_userdanger(I18n.T("You suddenly start vomiting huge amounts of blood!")));
        await keep_replacing_blood();
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:222
    public virtual async DmTask keep_replacing_blood()
    {
        bool keep_going = false;
        await owner.vomit(Dm.bitor(MOB_VOMIT_BLOOD, MOB_VOMIT_FORCE), lost_nutrition: 0, distance: 3);
        await owner.Stun(15);
        await owner.adjust_tox_loss(-15, forced: TRUE);

        owner.adjust_blood_volume(20, maximum: BLOOD_VOLUME_NORMAL);
        if (Dm.num(owner.get_blood_volume()) < BLOOD_VOLUME_NORMAL)
            keep_going = true;

        if (Dm.truthy(owner.get_tox_loss()))
            keep_going = true;
        foreach (object R in Dm.each((owner.reagents as datum_reagents).reagent_list))
        {
            if (R is datum_reagent_toxin toxin)
            {
                await (owner.reagents as datum_reagents).remove_reagent(toxin.GetType(), 4);
                if (Dm.truthy((owner.reagents as datum_reagents).has_reagent(toxin.GetType())))
                    keep_going = true;
            }
        }
        if (keep_going)
            _addtimer(Dm.@new<datum_callback>(this, nameof(keep_replacing_blood)), 3 * SECONDS, file: "code/modules/antagonists/abductor/equipment/glands/heal.dm", line: 241);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/heal.dm:243
    public virtual async DmTask replace_chest(obj_item_bodypart_chest chest = null)
    {
        if (!Dm.truthy(IS_ORGANIC_LIMB(chest)))
        {
            owner.visible_message(span_warning(Dm.text("[]'s [] rapidly expels its mechanical components, replacing them with flesh!", owner, chest.name)), span_userdanger(Dm.text("Your [] rapidly expels its mechanical components, replacing them with flesh!", chest.name)));
            playsound(owner, "sound/effects/magic/clockwork/anima_fragment_attack.ogg", 50, TRUE);
            DmList dirs = GLOB.alldirs.Copy();
            for (float i = 1; i <= 3; i++)
            {
                var debris = Dm.@new<obj_effect_decal_cleanable_blood_gibs_robot_debris>(get_turf(owner));
                await debris.streak(dirs);
            }
        }
        else
        {
            owner.visible_message(span_warning(Dm.text("[]'s [] sheds off its damaged flesh, rapidly replacing it!", owner, chest.name)), span_warning(Dm.text("Your [] sheds off its damaged flesh, rapidly replacing it!", chest.name)));
            playsound(owner, "sound/effects/splat.ogg", 50, TRUE);
            DmList dirs = GLOB.alldirs.Copy();
            for (float i = 1; i <= 3; i++)
            {
                var gibs = Dm.@new<obj_effect_decal_cleanable_blood_gibs>(get_turf(owner), await owner.get_static_viruses(), blood_dna_info);
                await gibs.streak(dirs);
            }
        }

        var new_chest = Dm.@new<obj_item_bodypart_chest>(null);
        await new_chest.replace_limb(owner);
        qdel(chest);
    }
}
