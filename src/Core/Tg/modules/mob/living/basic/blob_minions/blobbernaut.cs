// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/blob_minions/blobbernaut.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the player-piloted blobbernaut, the variant a factory sustains (it decays away from the blob or without its
// factory) and the independent one a cell line grows. The var blocks are generated.

// tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:5
public partial class mob_living_basic_blob_minion_blobbernaut : mob_living_basic_blob_minion
{
    ///emissive eyes
    // tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:36  var/static/mutable_appearance/eyes_emissive
    private static mutable_appearance eyes_emissive
    {
        get => TgState.Current.mob_living_basic_blob_minion_blobbernaut__eyes_emissive;
        set => TgState.Current.mob_living_basic_blob_minion_blobbernaut__eyes_emissive = value;
    }

    // tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:38
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_swabable), CELL_LINE_TABLE_BLOBBERNAUT, CELL_VIRUS_TABLE_GENERIC_MOB, 1, 5));
        Waiting.NoSleep(AddElement(typeof(datum_element_damage_threshold), 10));
        Waiting.NoSleep(AddComponent(typeof(datum_component_tameable), Dm.named("food_types", TgState.Current.mob_living_basic_blob_minion_blobbernaut__Initialize__food_types), Dm.named("tame_chance", 25), Dm.named("bonus_tame_chance", 15)));
        update_appearance();
        return dot;
    }

    // tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:54
    public override async DmTask<object> death(object gibbed = null, params object[] __extra)
    {
        flick(Dm.text("[]_death", icon_state), this);
        playsound(this, Dm.resource("sound/mobs/non-humanoids/blobmob/blobbernaut_death.ogg"), 100, TRUE);
        update_appearance(UPDATE_OVERLAYS);
        return await base.death(gibbed, __extra);
    }

    // tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:60
    public override async DmTask<object> create_mob_hud()
    {
        object dot = await base.create_mob_hud();
        if (!Dm.truthy(dot))
            return dot;
        await hud_used.add_screen_object(typeof(atom_movable_screen_healths_blob_overmind), HUD_BLOBBERNAUT_OVERMIND, HUD_GROUP_INFO, update_screen: TRUE);
        return dot;
    }

    // tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:66
    public override void on_strain_updated(mob_eye_blob overmind = null, datum_blobstrain new_strain = null)
    {
        base.on_strain_updated(overmind, new_strain);
        if (new_strain != null)
        {
            attack_verb_continuous = new_strain.blobbernaut_message;
            melee_damage_upper = BLOBMOB_BLOBBERNAUT_DMG_UPPER;
            melee_damage_lower = BLOBMOB_BLOBBERNAUT_DMG_LOWER;
            if (vein_overlay != null)
                vein_overlay.color = new_strain.complementary_color;
            if (eyes_overlay != null)
                eyes_overlay.color = new_strain.complementary_color;
            //revert independent blobbernauts to the pale sprite so they can be recoloured
            icon_dead = Dm.text("[]_dead", base_icon_state);
            icon_living = Dm.str(base_icon_state);
            new_strain.RegisterSignal(this, COMSIG_HOSTILE_POST_ATTACKINGTARGET, nameof(datum_blobstrain.blobbernaut_attack));
        }
        else
        {
            attack_verb_continuous = Dm.initial(this, (mob_living_basic_blob_minion_blobbernaut p) => p.attack_verb_continuous);
            melee_damage_upper = BLOBMOB_BLOBBERNAUT_DMG_SOLO_UPPER;
            melee_damage_lower = BLOBMOB_BLOBBERNAUT_DMG_SOLO_LOWER;
            //Our overmind has died and our veins turns a mournful amethyst to complement our pale strainless body.
            if (vein_overlay != null)
                vein_overlay.color = "#7d6eb4";
            if (eyes_overlay != null)
                eyes_overlay.color = COLOR_WHITE;
        }
        update_appearance();
    }

    // tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:92
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        var overlays = (DmList)await base.update_overlays(__extra);
        if (vein_overlay == null)
        {
            vein_overlay = mutable_appearance(icon, Dm.text("[]_veins", base_icon_state), appearance_flags: Dm.bitor(RESET_COLOR, KEEP_APART)) as mutable_appearance;
            ///Give it independent olive green veins until strain modifies it
            vein_overlay.color = COLOR_OLIVE_GREEN;
        }

        if (eyes_overlay == null)
        {
            eyes_overlay = mutable_appearance(icon, Dm.text("[]_eyes", base_icon_state), appearance_flags: Dm.bitor(RESET_COLOR, KEEP_APART)) as mutable_appearance;
            eyes_overlay.color = "#ffc90e"; //blobber eye yellow
        }

        eyes_emissive ??= emissive_appearance(icon, Dm.text("[]_eyes", base_icon_state), this) as mutable_appearance;

        if (stat != DEAD)
        {
            overlays.Add(vein_overlay);
            overlays.Add(eyes_overlay);
            overlays.Add(eyes_emissive);
        }
        return overlays;
    }
}

/// This variant is the one actually spawned by blob factories, takes damage when away from blob tiles
// tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:108
public partial class mob_living_basic_blob_minion_blobbernaut_minion : mob_living_basic_blob_minion_blobbernaut
{
    // tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:112
    public override object Life(object seconds_per_tick = null, params object[] __extra)
    {
        object dot = base.Life(seconds_per_tick, __extra);
        if (!Dm.truthy(dot))
            return FALSE;
        float spt = Dm.num(seconds_per_tick);
        float damage_sources = 0;
        DmList blobs_in_area = range(2, this);

        if (Dm.locate_type(typeof(obj_structure_blob), blobs_in_area) == null)
            damage_sources++;

        if (Dm.truthy(orphaned))
            damage_sources++;
        else
        {
            string particle_colour = Dm.str(atom_colours?[FIXED_COLOUR_PRIORITY] ?? COLOR_BLACK);
            if (Dm.locate_type(typeof(obj_structure_blob_special_core), blobs_in_area) != null)
            {
                Waiting.NoSleep(heal_overall_damage(maxHealth * BLOBMOB_BLOBBERNAUT_HEALING_CORE * spt));
                Dm.@new<obj_effect_temp_visual_heal>(get_turf(this)).color = particle_colour;
            }

            if (Dm.locate_type(typeof(obj_structure_blob_special_node), blobs_in_area) != null)
            {
                Waiting.NoSleep(heal_overall_damage(maxHealth * BLOBMOB_BLOBBERNAUT_HEALING_NODE * spt));
                Dm.@new<obj_effect_temp_visual_heal>(get_turf(this)).color = particle_colour;
            }
        }

        if (damage_sources == 0)
            return FALSE;

        // take 2.5% of max health as damage when not near the blob or if the naut has no factory, 5% if both
        Waiting.NoSleep(apply_damage(maxHealth * BLOBMOB_BLOBBERNAUT_HEALTH_DECAY * damage_sources * spt, damagetype: TOX)); // We reduce brute damage

        //hopefully this sound won't get too annoying.
        if (prob(20))
            playsound(this, Dm.resource("sound/items/weapons/sear.ogg"), 5, vary: TRUE);

        //create aooearances for the naut damage effect
        var naut_damage_overlay = mutable_appearance(icon, Dm.text("[]_veins", base_icon_state), appearance_flags: Dm.bitor(RESET_COLOR, KEEP_APART)) as mutable_appearance;

        //modify appearances to intitially have no effect
        naut_damage_overlay.color = vein_overlay.color;

        //flick naut damage overlays
        var naut_damage_animation = flick_overlay_view(naut_damage_overlay, spt) as atom_movable_flick_visual;

        //make flick objects obey dirs
        naut_damage_animation.vis_flags = Dm.num(Dm.bitor(naut_damage_animation.vis_flags, VIS_INHERIT_DIR));

        //animate the naut damage overlays to fade in the 180 vein hue shift and emsissive.
        animate(naut_damage_animation, Dm.named("time", spt / 2), Dm.named("easing", SINE_EASING), Dm.named("color", RotateHue(Dm.str(vein_overlay.color), 180)));
        animate(Dm.named("time", spt / 2), Dm.named("easing", SINE_EASING), Dm.named("color", vein_overlay.color));

        return TRUE;
    }

    /// The hue turned half way round the wheel: the complement of a colour keeps its saturation and value, so each channel
    /// swaps places about the middle of the brightest and the dimmest (tg's RotateHue of 180).
    // tg: RotateHue (lib, a hue rotation by degrees); only the half turn is used here
    private static string RotateHue(string hex, float degrees)
    {
        if (hex.Length < 7 || hex[0] != '#')
            return hex;
        int r = Convert.ToInt32(hex.Substring(1, 2), 16), g = Convert.ToInt32(hex.Substring(3, 2), 16), b = Convert.ToInt32(hex.Substring(5, 2), 16);
        int sum = Math.Max(r, Math.Max(g, b)) + Math.Min(r, Math.Min(g, b));
        return Dm.text("#[][][]", (sum - r).ToString("x2"), (sum - g).ToString("x2"), (sum - b).ToString("x2"));
    }

    /// Called by the blob creation power to give us a mind and a basic task orientation
    // tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:154
    public virtual void assign_key(object ckey = null, datum_blobstrain blobstrain = null)
    {
        key = Dm.str(ckey);
        flick("blobbernaut_produce", this);
        health = maxHealth / 2; // Start out injured to encourage not beelining away from the blob
        Dm.output_to(this, Dm.sound(Dm.resource("sound/effects/blob/blobattack.ogg")));
        Dm.output_to(this, Dm.sound(Dm.resource("sound/effects/blob/attackblob.ogg")));
        to_chat(this, span_infoplain(I18n.T("You are powerful, hard to kill, and slowly regenerate near nodes and cores, [] or if the factory that made you is killed.", span_cult_large(I18n.T("but will slowly die if not near the blob")))));
        to_chat(this, span_infoplain(I18n.T("You can communicate with other blobbernauts and overminds <b>telepathically</b> by attempting to speak normally")));
        to_chat(this, span_infoplain(I18n.T("Your overmind's blob reagent is: <b><font color=\"[]\">[]</b></font>!", blobstrain.color, blobstrain.name)));
        to_chat(this, span_infoplain(I18n.T("The <b><font color=\"[]\">[]</b></font> reagent []", blobstrain.color, blobstrain.name, Dm.truthy(blobstrain.shortdesc) ? Dm.str(blobstrain.shortdesc) : Dm.str(blobstrain.description))));
    }

    /// Called by our factory to inform us that it's not going to support us financially any more
    // tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:171
    public override void on_factory_destroyed()
    {
        base.on_factory_destroyed();
        orphaned = TRUE;
        throw_alert("nofactory", typeof(atom_movable_screen_alert_nofactory));
    }
}

public sealed partial class TgState
{
    internal mutable_appearance mob_living_basic_blob_minion_blobbernaut__eyes_emissive;
    // tg: code/modules/mob/living/basic/blob_minions/blobbernaut.dm:42  the Initialize's var/static/list/food_types
    internal DmList mob_living_basic_blob_minion_blobbernaut__Initialize__food_types = Dm.list(
        typeof(obj_item_food_egg),
        typeof(obj_item_food_rawegg),
        typeof(obj_item_food_friedegg),
        typeof(obj_item_food_boiledegg),
        typeof(obj_item_flashlight_flare),
        typeof(obj_item_reagent_containers_cup_soda_cans_shamblers)
    );
}
