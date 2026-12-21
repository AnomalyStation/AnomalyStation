// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/heretic_lantern.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/heretic_lantern.dm:2
public partial class obj_item_flashlight_lantern_heretic : obj_item_flashlight_lantern
{
    // tg: code/modules/antagonists/heretic/items/heretic_lantern.dm:23
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (light_system == OVERLAY_LIGHT || light_system == OVERLAY_LIGHT_DIRECTIONAL || light_system == OVERLAY_LIGHT_BEAM) // IS_OVERLAY_LIGHT_SYSTEM (__DEFINES/lighting.dm), inline
        {
            middleman = Dm.@new<datum_light_middleman>(this, "lantern");
            RegisterSignal(middleman, COMSIG_LIGHT_MIDDLEMAN_UPDATED, nameof(light_updated));
            middleman.being_overriding_light();
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_lantern.dm:30
    public override void init_slapcrafting()
    {
    }

    // tg: code/modules/antagonists/heretic/items/heretic_lantern.dm:33
    public override async DmTask<object> set_light_on(object new_value = null)
    {
        object dot = await base.set_light_on(new_value);
        if (dot == null)
            return dot;
        if (Dm.truthy(new_value))
        {
            START_PROCESSING(SSobj, this);
            add_filter("lantern_pulse", 1, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", "#0b8000"), Dm.kv("size", 1)));
            apply_wibbly_filters(this);
            update_weight_class(WEIGHT_CLASS_BULKY);
            atom message_loc = isturf(loc) ? this : (atom)loc;
            message_loc.visible_message(
                span_notice(I18n.T("[] flickers to life, casting eerie shadows around it.", isturf(loc) ? (object)this : I18n.T("[]'s []", loc, this))));
        }
        else
        {
            STOP_PROCESSING(SSobj, this);
            remove_filter("lantern_pulse");
            remove_wibbly_filters(this);
            update_weight_class(WEIGHT_CLASS_NORMAL);
            atom message_loc = isturf(loc) ? this : (atom)loc;
            message_loc.visible_message(
                span_notice(I18n.T("[] flickers out, the shadows retreating.", isturf(loc) ? (object)this : I18n.T("[]'s []", loc, this))));
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_lantern.dm:56
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(light_on))
            return;
        remove_wibbly_filters(this);
        apply_wibbly_filters(this);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_lantern.dm:63
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        if (!Dm.truthy(light_on))
            return dot;
        remove_wibbly_filters(this);
        apply_wibbly_filters(this);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_lantern.dm:70
    public override object Destroy(float? force = null)
    {
        STOP_PROCESSING(SSobj, this);
        if (middleman != null)
            QDEL_NULL(ref middleman);
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_lantern.dm:75
    public virtual void light_updated(datum source = null)
    {
        fire_flicker_middleman(middleman);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_lantern.dm:79
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (!isturf(loc) && loc is not mob)
            return null;

        open_flame(heat, Dm.num(Dm.bitor(Dm.bitor(slot_flags, ITEM_SLOT_HANDS), ITEM_SLOT_SUITSTORE)));
        Waiting.NoSleep(effect_pulse(isturf(loc) ? this : (atom)loc, Dm.num(seconds_per_tick)));
        return null;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_lantern.dm:86
    public virtual async DmTask effect_pulse(atom center = null, float seconds_per_tick = 0)
    {
        DmList affected_refs = Dm.list();
        foreach (mob_living seer in Dm.each<mob_living>(viewers(light_range - 1, center)))
        {
            await try_effect_pulse(seer, center);
            Dm.append(affected_refs, REF(seer));
        }
        // if you are unaffected, tick count goes down by 1
        foreach (object tick_ref in Dm.each<object>(Dm.sub(SANITIZE_LIST(tick_counts), affected_refs)))
        {
            LAZYSET(ref tick_counts, tick_ref, Dm.num(LAZYACCESS(tick_counts, tick_ref)) - 1);
            if (Dm.num(LAZYACCESS(tick_counts, tick_ref)) <= 0)
                LAZYREMOVE(ref tick_counts, tick_ref);
        }
    }

    // tg: code/modules/antagonists/heretic/items/heretic_lantern.dm:97
    public virtual async DmTask try_effect_pulse(mob_living seer = null, atom center = null)
    {
        if (prob(33))
            return; // tiny bit of variance
        if (Dm.num(LAZYACCESS(effect_cds, REF(seer))) >= world.time)
            return;

        float tick_count = Dm.num(LAZYACCESS(tick_counts, REF(seer)));
        float seer_eye_prot = Dm.num(seer.get_eye_protection());
        if (seer_eye_prot >= FLASH_PROTECTION_WELDER_HYPER_SENSITIVE || IS_HERETIC_OR_MONSTER(seer))
        {
            if (tick_count - 1 <= 0)
                LAZYREMOVE(ref tick_counts, REF(seer));
            else
                LAZYSET(ref tick_counts, REF(seer), tick_count - 1);
            return;
        }

        turf seer_turf = get_turf(seer);
        if (seer_turf != null)
        {
            DmList other_lights = Dm.list();
            foreach (datum_lighting_corner corner in new[] { seer_turf.lighting_corner_NE, seer_turf.lighting_corner_SE, seer_turf.lighting_corner_SW, seer_turf.lighting_corner_NW })
            {
                if (corner == null)
                    continue;
                foreach (datum_light_source light in Dm.each<datum_light_source>(SANITIZE_LIST(corner.affecting)))
                {
                    if (!Dm.@in(light, other_lights))
                        Dm.append(other_lights, light);
                }
            }
            float total_power = 0;
            foreach (datum_light_source light in Dm.each<datum_light_source>(other_lights))
            {
                // mob lights are excluded, otherwise ash heretics are punished for lighting people on fire
                if (light.source_atom is obj_effect_dummy_lighting_obj_moblight)
                    continue;
                total_power += Dm.num(light.light_power);
            }
            // if the power of nearby lights is high, the effect is diminished a bit (giving free levels of eye protection)
            seer_eye_prot += max(0, round(total_power / 3));
        }

        LAZYSET(ref effect_cds, REF(seer), world.time + 5 * SECONDS);
        LAZYSET(ref tick_counts, REF(seer), tick_count + 1);
        float seer_stam = Dm.num(seer.get_stamina_loss());
        object center_name = center == this ? (object)this : I18n.T("[]'s []", center, this);
        if (seer_eye_prot >= FLASH_PROTECTION_WELDER_SENSITIVE)
        {
            to_chat(seer, span_notice(I18n.T("[] emits a bright flash of light.", center_name)));
            return;
        }
        else if (seer_eye_prot == FLASH_PROTECTION_WELDER)
        {
            to_chat(seer, span_danger(I18n.T("[] emits a bright flash of light, causing you to flinch.", center_name)));
            await seer.adjust_organ_loss(ORGAN_SLOT_EYES, 3, maximum: 30);
        }
        else if (seer_eye_prot == FLASH_PROTECTION_FLASH)
        {
            to_chat(seer, span_danger(I18n.T("[] emits a bright flash of light, causing you to flinch.", center_name)));
            await seer.adjust_organ_loss(ORGAN_SLOT_EYES, 4, maximum: 40);
            await seer.adjust_eye_blur(2 * SECONDS);
            if (tick_count > 2 && (seer_stam < 60 || (tick_count > 8 && seer_stam < 100)))
                await seer.adjust_stamina_loss(10);
            if (tick_count > 3)
                await seer.adjust_confusion(2 * SECONDS);
        }
        else if (seer_eye_prot == FLASH_PROTECTION_NONE)
        {
            to_chat(seer, span_danger(I18n.T("A bright flash of light from [] blinds you for a moment!", center_name)));
            await seer.adjust_organ_loss(ORGAN_SLOT_EYES, 5);
            await seer.adjust_temp_blindness(1 * SECONDS);
            await seer.adjust_eye_blur(4 * SECONDS);
            if (tick_count > 2 && (seer_stam < 60 || (tick_count > 8 && seer_stam < 100)))
                await seer.adjust_stamina_loss(10);
            if (tick_count > 3)
                await seer.adjust_confusion(4 * SECONDS);
        }
        else if (seer_eye_prot == FLASH_PROTECTION_SENSITIVE)
        {
            to_chat(seer, span_danger(I18n.T("A bright flash of light from [] blinds you!", center_name)));
            await seer.adjust_organ_loss(ORGAN_SLOT_EYES, 8);
            await seer.adjust_temp_blindness(2 * SECONDS);
            await seer.adjust_eye_blur(8 * SECONDS);
            if (tick_count > 1 && (seer_stam < 80 || (tick_count > 6 && seer_stam < 120)))
                await seer.adjust_stamina_loss(10);
            if (tick_count > 2)
                await seer.adjust_confusion(tick_count > 3 ? 8 * SECONDS : 4 * SECONDS);
        }
        else if (seer_eye_prot <= FLASH_PROTECTION_HYPER_SENSITIVE)
        {
            to_chat(seer, span_danger(I18n.T("A bright flash of light from [] blinds you!", center_name)));
            await seer.adjust_organ_loss(ORGAN_SLOT_EYES, 15);
            await seer.adjust_temp_blindness(4 * SECONDS);
            await seer.adjust_eye_blur(12 * SECONDS);
            if (seer_stam < 80 || (tick_count > 4 && seer_stam < 120))
                await seer.adjust_stamina_loss(30);
            if (tick_count > 1)
                await seer.adjust_confusion(tick_count > 2 ? 12 * SECONDS : 6 * SECONDS);
        }

        if (seer is not mob_living_carbon carbon_seer)
            return;
        // persistent exposure, to the point of causing full blindness, may put us in a trance.
        // more sensitive mobs, funnily enough, will be blinded before the trance can set it (this is intentional).
        if (tick_count > 6 && prob(66) && seer_eye_prot <= FLASH_PROTECTION_NONE && Dm.truthy(seer.is_blind_from(EYE_DAMAGE)) && !Dm.truthy(carbon_seer.has_trauma_type(typeof(datum_brain_trauma_hypnosis))))
            await carbon_seer.gain_trauma(Dm.@new<datum_brain_trauma_hypnosis>(pick_list(HERETIC_INFLUENCE_FILE, "hypnosis")), TRAUMA_RESILIENCE_BASIC);
    }
}
