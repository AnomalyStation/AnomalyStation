// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the revenant's Transmit, Mirror Talk (the action a revenant imprisoned in a mirror speaks through,
// revenant_prison.cs) and its seven essence spells, each costing essence through the revenant_ability component
// (revenant_skill.cs). The var blocks are generated (D111).

// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:5
public partial class datum_action_cooldown_spell_list_target_telepathy_revenant : datum_action_cooldown_spell_list_target_telepathy
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:15
    public override DmList get_list_targets(atom center = null, float target_radius = 7)
    {
        if (!(center is mob_living_basic_revenant revenant))
            return base.get_list_targets(center, target_radius);
        if (!Dm.truthy(revenant.dormant))
            return base.get_list_targets(center, target_radius);
        // A dormant revenant (in its residue or its prison) reaches only those right beside it
        return base.get_list_targets(get_turf(revenant), 2);
    }
}

// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:23
public partial class datum_action_mirror_talk : datum_action
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:31
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        feedback ??= FALSE;
        return Dm.truthy(await base.IsAvailable(feedback)) && istype(owner.loc, typeof(obj_structure_mirror)) ? TRUE : FALSE;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:35
    public override async DmTask<object> Trigger(mob clicker = null, object trigger_flags = null, params object[] __extra)
    {
        if (!Dm.truthy(await base.Trigger(clicker, trigger_flags, __extra)))
            return FALSE;
        obj_structure_mirror mirror = clicker.loc as obj_structure_mirror;
        if (mirror == null)
            return FALSE;
        object message = await tgui_input_text(clicker, I18n.T("What do you wish to say?"), I18n.T("Mirror Talk"), max_length: MAX_MESSAGE_LEN);
        if (!Dm.truthy(message) || QDELETED(this) || QDELETED(clicker) || !Dm.truthy(await IsAvailable()))
            return FALSE;
        clicker.log_message(Dm.text("\"[]\"", message), LOG_SAY);
        await mirror.say(message, spans: Dm.list(SPAN_REVENWARNING), sanitize: FALSE);
        return TRUE;
    }
}

// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:48
public partial class datum_action_cooldown_spell_aoe_revenant : datum_action_cooldown_spell_aoe
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:1  #define REVENANT_DEFILE_MIN_DAMAGE
    protected const float REVENANT_DEFILE_MIN_DAMAGE = 30;
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:2  #define REVENANT_DEFILE_MAX_DAMAGE
    protected const float REVENANT_DEFILE_MAX_DAMAGE = 50;

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:65
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        await AddComponent(typeof(datum_component_revenant_ability), unlock_amount, cast_amount, reveal_duration, stun_duration);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:74
    public override DmList get_things_to_cast_on(atom center = null) => RANGE_TURFS(aoe_radius, center);

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:77
    public override async DmTask<object> vv_edit_var(object var_name = null, object var_value = null)
    {
        object dot = await base.vv_edit_var(var_name, var_value);
        // gross getcomp, but this is solely to make life easier for badmins/debug. sue me
        datum_component_revenant_ability rev_comp = GetComponent(typeof(datum_component_revenant_ability)) as datum_component_revenant_ability;
        switch (var_name as string)
        {
            case nameof(unlock_amount):
                rev_comp.set_unlock_amount(Dm.num(var_value));
                break;
            case nameof(cast_amount):
                rev_comp.set_cast_amount(Dm.num(var_value));
                break;
            case nameof(reveal_duration):
            case nameof(stun_duration):
                rev_comp.set_durations(reveal_duration, stun_duration);
                break;
        }
        return dot;
    }
}

//Overload Light: Breaks a light that's online and sends out lightning bolts to all nearby people.
// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:90
public partial class datum_action_cooldown_spell_aoe_revenant_overload : datum_action_cooldown_spell_aoe_revenant
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:106
    public override async DmTask cast_on_thing_in_aoe(atom victim = null, atom caster = null)
    {
        foreach (obj_machinery_light light in Dm.each<obj_machinery_light>(victim))
        {
            if (!Dm.truthy(light.on))
                continue;

            light.visible_message(span_boldwarning(I18n.T("[] suddenly flares brightly and begins to spark!", light)));
            do_sparks(4, FALSE, light);
            Dm.@new<obj_effect_temp_visual_revenant>(get_turf(light));
            _addtimer(Dm.@new<datum_callback>(this, nameof(overload_shock), light, caster), 2 * SECONDS, file: "code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm", line: 114);
        }
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:116
    public virtual async DmTask overload_shock(obj_machinery_light to_shock = null, mob_living_basic_revenant caster = null)
    {
        flick(Dm.text("[]2", to_shock.base_state), to_shock);
        foreach (mob_living_carbon_human human_mob in Dm.each<mob_living_carbon_human>(view(shock_range, to_shock)))
        {
            if ((object)human_mob == caster)
                continue;
            to_shock.Beam(human_mob, icon_state: "purple_lightning", time: 0.5f * SECONDS);
            if (!Dm.truthy(human_mob.can_block_magic(antimagic_flags)))
                await human_mob.electrocute_act(shock_damage, to_shock, flags: SHOCK_NOGLOVES);

            do_sparks(4, FALSE, human_mob);
            playsound(human_mob, Dm.resource("sound/machines/defib/defib_zap.ogg"), 50, TRUE, -1);
        }
    }
}

//Defile: Corrupts nearby stuff, unblesses floor tiles.
// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:129
public partial class datum_action_cooldown_spell_aoe_revenant_defile : datum_action_cooldown_spell_aoe_revenant
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:140
    public override async DmTask cast_on_thing_in_aoe(atom victim = null, atom caster = null)
    {
        turf target_turf = (turf)victim;
        /// causes the purple sparks defile animation on the turf
        bool turf_was_defiled = false;

        // dispel
        if (HAS_TRAIT(target_turf, TRAIT_TURF_BLESSED))
        {
            turf_was_defiled = true;
            target_turf.RemoveElement(typeof(datum_element_blessed_turf));
        }

        foreach (obj_effect_decal_cleanable_food_salt salt in Dm.each<obj_effect_decal_cleanable_food_salt>(target_turf))
        {
            turf_was_defiled = true;
            qdel(salt);
        }

        // damage
        if (!isplatingturf(target_turf) && !(target_turf is turf_open_floor_engine_cult) && isfloorturf(target_turf) && prob(15))
        {
            turf_open_floor floor = (turf_open_floor)target_turf;
            if (Dm.truthy(floor.overfloor_placed) && floor.floor_tile != null)
                Dm.@new(floor.floor_tile, floor);
            floor.broken = 0;
            floor.burnt = 0;
            await floor.make_plating(TRUE);
        }
        foreach (obj_structure_window window in Dm.each<obj_structure_window>(target_turf))
        {
            if (Dm.num(window.get_integrity()) > REVENANT_DEFILE_MAX_DAMAGE)
                await window.take_damage(rand(REVENANT_DEFILE_MIN_DAMAGE, REVENANT_DEFILE_MAX_DAMAGE));
            if (Dm.truthy(window.fulltile))
                Dm.@new<obj_effect_temp_visual_revenant_cracks>(window.loc);
        }

        // rust
        if (target_turf.GetType() == typeof(turf_closed_wall) && prob(15) && !HAS_TRAIT(target_turf, TRAIT_RUSTY))
        {
            turf_was_defiled = true;
            await target_turf.AddElement(typeof(datum_element_rust));
        }
        if (target_turf.GetType() == typeof(turf_closed_wall_r_wall) && prob(10) && !HAS_TRAIT(target_turf, TRAIT_RUSTY))
        {
            turf_was_defiled = true;
            await target_turf.AddElement(typeof(datum_element_rust));
        }

        // alchemy
        foreach (obj_machinery_shower cursed_shower in Dm.each<obj_machinery_shower>(target_turf))
        {
            turf_was_defiled = true;
            cursed_shower.has_water_reclaimer = FALSE;
            await ((datum_reagents)cursed_shower.reagents).remove_all(1, relative: TRUE);
            await ((datum_reagents)cursed_shower.reagents).add_reagent(typeof(datum_reagent_blood), Dm.initial(cursed_shower, nameof(cursed_shower.reagent_capacity)));
            if (prob(50))
            {
                cursed_shower.intended_on = TRUE;
                cursed_shower.update_actually_on(true);
            }
        }
        foreach (obj_item_reagent_containers cursed_container in Dm.each<obj_item_reagent_containers>(target_turf))
        {
            if (!Dm.truthy(cursed_container.is_open_container()))
                continue;
            if (!Dm.truthy(((datum_reagents)cursed_container.reagents).has_reagent(typeof(datum_reagent_consumable_ethanol), check_subtypes: TRUE)))
                continue;

            turf_was_defiled = true;
            object booze_amount = ((datum_reagents)cursed_container.reagents).get_reagent_amount(typeof(datum_reagent_consumable_ethanol), type_check: REAGENT_PARENT_TYPE);
            await ((datum_reagents)cursed_container.reagents).remove_reagent(typeof(datum_reagent_consumable_ethanol), booze_amount, include_subtypes: TRUE);
            await ((datum_reagents)cursed_container.reagents).add_reagent(typeof(datum_reagent_blood), booze_amount);
            cursed_container.update_appearance();
        }
        foreach (obj_item_food cursed_food in Dm.each<obj_item_food>(target_turf))
        {
            if (cursed_food.trash_type != null)
                continue; // the package protects it
            datum_component_germ_sensitive germs = cursed_food.GetComponent(typeof(datum_component_germ_sensitive)) as datum_component_germ_sensitive;
            if (germs != null)
                await germs.expose_to_germs();
        }

        // opening
        foreach (obj_structure_closet closet in Dm.each<obj_structure_closet>(target_turf.contents))
        {
            if (Dm.truthy(closet.locked))
                continue;

            turf_was_defiled = true;
            await closet.open();
        }
        foreach (obj_structure_bodycontainer corpseholder in Dm.each<obj_structure_bodycontainer>(target_turf))
        {
            turf_was_defiled = true;
            if (corpseholder.connected_value.loc == corpseholder)
                await corpseholder.open();
        }
        foreach (obj_machinery_dna_scannernew dna in Dm.each<obj_machinery_dna_scannernew>(target_turf))
        {
            turf_was_defiled = true;
            await dna.open_machine();
        }
        foreach (obj_machinery_cryo_cell cursed_cryo_cell in Dm.each<obj_machinery_cryo_cell>(target_turf))
        {
            turf_was_defiled = true;
            await cursed_cryo_cell.open_machine();
        }
        foreach (obj_machinery_stasis cursed_stasis in Dm.each<obj_machinery_stasis>(target_turf))
        {
            turf_was_defiled = true;
            cursed_stasis.unbuckle_all_mobs();
        }

        // obscure
        foreach (obj_item_reagent_containers_applicator_patch cursed_patch in Dm.each<obj_item_reagent_containers_applicator_patch>(target_turf))
        {
            turf_was_defiled = true;
            cursed_patch.name = Dm.initial(typeof(obj_item_reagent_containers_applicator_patch), (obj_item_reagent_containers_applicator_patch p) => p.name);
            cursed_patch.desc = Dm.initial(typeof(obj_item_reagent_containers_applicator_patch), (obj_item_reagent_containers_applicator_patch p) => p.desc);
            cursed_patch.icon_state = Dm.initial(typeof(obj_item_reagent_containers_applicator_patch), (obj_item_reagent_containers_applicator_patch p) => p.icon_state);
            cursed_patch.update_appearance();
        }
        foreach (obj_item_storage_pill_bottle cursed_pill_bottle in Dm.each<obj_item_storage_pill_bottle>(target_turf))
        {
            turf_was_defiled = true;
            cursed_pill_bottle.name = Dm.initial(typeof(obj_item_storage_pill_bottle), (obj_item_storage_pill_bottle p) => p.name);
            cursed_pill_bottle.desc = Dm.initial(typeof(obj_item_storage_pill_bottle), (obj_item_storage_pill_bottle p) => p.desc);
        }
        foreach (obj_item_reagent_containers_applicator_pill cursed_pill in Dm.each<obj_item_reagent_containers_applicator_pill>(target_turf))
        {
            turf_was_defiled = true;
            cursed_pill.name = Dm.initial(typeof(obj_item_reagent_containers_applicator_pill), (obj_item_reagent_containers_applicator_pill p) => p.name);
            cursed_pill.desc = Dm.initial(typeof(obj_item_reagent_containers_applicator_pill), (obj_item_reagent_containers_applicator_pill p) => p.desc);
        }
        foreach (obj_item_reagent_containers_cup_bottle cursed_bottle in Dm.each<obj_item_reagent_containers_cup_bottle>(target_turf))
        {
            turf_was_defiled = true;
            cursed_bottle.name = Dm.initial(typeof(obj_item_reagent_containers_cup_bottle), (obj_item_reagent_containers_cup_bottle p) => p.name);
            cursed_bottle.desc = Dm.initial(typeof(obj_item_reagent_containers_cup_bottle), (obj_item_reagent_containers_cup_bottle p) => p.desc);
        }
        foreach (obj_item_reagent_containers_syringe cursed_syringe in Dm.each<obj_item_reagent_containers_syringe>(target_turf))
        {
            turf_was_defiled = true;
            cursed_syringe.name = Dm.initial(typeof(obj_item_reagent_containers_syringe), (obj_item_reagent_containers_syringe p) => p.name);
            cursed_syringe.desc = Dm.initial(typeof(obj_item_reagent_containers_syringe), (obj_item_reagent_containers_syringe p) => p.desc);
        }
        foreach (obj_item_reagent_containers_hypospray_medipen cursed_medipen in Dm.each<obj_item_reagent_containers_hypospray_medipen>(target_turf))
        {
            turf_was_defiled = true;
            // the default medipen subtype is epinephrine so we need to use generic hardcoded name/desc
            cursed_medipen.name = I18n.T("medipen");
            cursed_medipen.desc = I18n.T("A rapid and safe way to inject reagents into patients for personnel without advanced medical knowledge.");
        }
        foreach (obj_item_reagent_containers_medigel cursed_medigel in Dm.each<obj_item_reagent_containers_medigel>(target_turf))
        {
            turf_was_defiled = true;
            cursed_medigel.name = Dm.initial(typeof(obj_item_reagent_containers_medigel), (obj_item_reagent_containers_medigel p) => p.name);
            cursed_medigel.desc = Dm.initial(typeof(obj_item_reagent_containers_medigel), (obj_item_reagent_containers_medigel p) => p.desc);
            cursed_medigel.icon_state = Dm.initial(typeof(obj_item_reagent_containers_medigel), (obj_item_reagent_containers_medigel p) => p.icon_state);
            cursed_medigel.update_appearance();
        }
        foreach (obj_item_reagent_containers_spray cursed_spray in Dm.each<obj_item_reagent_containers_spray>(target_turf))
        {
            turf_was_defiled = true;
            cursed_spray.name = Dm.initial(typeof(obj_item_reagent_containers_spray), (obj_item_reagent_containers_spray p) => p.name);
            cursed_spray.desc = Dm.initial(typeof(obj_item_reagent_containers_spray), (obj_item_reagent_containers_spray p) => p.desc);
            cursed_spray.icon_state = Dm.initial(typeof(obj_item_reagent_containers_spray), (obj_item_reagent_containers_spray p) => p.icon_state);
            cursed_spray.update_appearance();
        }
        foreach (obj_item_dnainjector cursed_dnainjector in Dm.each<obj_item_dnainjector>(target_turf))
        {
            turf_was_defiled = true;
            cursed_dnainjector.name = Dm.initial(typeof(obj_item_dnainjector), (obj_item_dnainjector p) => p.name);
            cursed_dnainjector.desc = Dm.initial(typeof(obj_item_dnainjector), (obj_item_dnainjector p) => p.desc);
        }
        foreach (obj_item_reagent_containers_blood cursed_blood in Dm.each<obj_item_reagent_containers_blood>(target_turf))
        {
            turf_was_defiled = true;
            cursed_blood.name = Dm.initial(typeof(obj_item_reagent_containers_blood), (obj_item_reagent_containers_blood p) => p.name);
            cursed_blood.desc = Dm.initial(typeof(obj_item_reagent_containers_blood), (obj_item_reagent_containers_blood p) => p.desc);
        }
        foreach (obj_machinery_portable_atmospherics_canister cursed_canister in Dm.each<obj_machinery_portable_atmospherics_canister>(target_turf))
        {
            turf_was_defiled = true;
            cursed_canister.name = Dm.initial(typeof(obj_machinery_portable_atmospherics_canister), (obj_machinery_portable_atmospherics_canister p) => p.name);
            cursed_canister.desc = Dm.initial(typeof(obj_machinery_portable_atmospherics_canister), (obj_machinery_portable_atmospherics_canister p) => p.desc);
            cursed_canister.icon_state = Dm.initial(typeof(obj_machinery_portable_atmospherics_canister), (obj_machinery_portable_atmospherics_canister p) => p.icon_state);
            cursed_canister.base_icon_state = Dm.initial(typeof(obj_machinery_portable_atmospherics_canister), (obj_machinery_portable_atmospherics_canister p) => p.icon_state);
            await cursed_canister.set_greyscale(Dm.initial(typeof(obj_machinery_portable_atmospherics_canister), (obj_machinery_portable_atmospherics_canister p) => p.greyscale_colors), Dm.initial(typeof(obj_machinery_portable_atmospherics_canister), (obj_machinery_portable_atmospherics_canister p) => p.greyscale_config));
            //cursed_canister.update_appearance()
        }

        foreach (obj_item_storage_lockbox_order cursed_order in Dm.each<obj_item_storage_lockbox_order>(target_turf))
        {
            turf_was_defiled = true;
            cursed_order.name = (string)Dm.initial(cursed_order, nameof(cursed_order.name)); // initial() is fine since we just want to remove the cargo info
        }
        foreach (obj_structure_closet_crate cursed_crate in Dm.each<obj_structure_closet_crate>(target_turf))
        {
            turf_was_defiled = true;
            cursed_crate.name = (string)Dm.initial(cursed_crate, nameof(cursed_crate.name));
        }

        // spooky
        foreach (obj_machinery_light light in Dm.each<obj_machinery_light>(target_turf))
            light.flicker(rand(3, 5));
        foreach (obj_structure_mirror mirror in Dm.each<obj_structure_mirror>(target_turf))
        {
            if (mirror is obj_structure_mirror_magic)
                continue;
            turf_was_defiled = true;
            await mirror.atom_break("magic");
        }

        if (turf_was_defiled)
            Dm.@new<obj_effect_temp_visual_revenant>(target_turf);
    }
}

//Malfunction: Makes bad stuff happen to robots and machines.
// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:299
public partial class datum_action_cooldown_spell_aoe_revenant_malfunction : datum_action_cooldown_spell_aoe_revenant
{
    /// Typecache of stuff we generally don't want emaggable
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:310  var/static/list/no_emag_typecache (rules 10.6)
    public static DmList no_emag_typecache => TgState.Current.datum_action_cooldown_spell_aoe_revenant_malfunction__no_emag_typecache ??= (DmList)typecacheof(Dm.list(
        typeof(obj_machinery_power_apc),
        typeof(obj_machinery_power_smes),
        typeof(obj_machinery_computer_emergency_shuttle)));

    // A note to future coders: do not replace this with an EMP because it will wreck malf AIs and everyone will hate you.
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:317
    public override async DmTask cast_on_thing_in_aoe(atom victim = null, atom caster = null)
    {
        mob_living_basic_revenant revenant = caster as mob_living_basic_revenant;
        foreach (mob_living_basic_bot bot in Dm.each<mob_living_basic_bot>(victim))
        {
            if (!Dm.truthy(Dm.bitand(bot.bot_access_flags, BOT_COVER_EMAGGED)))
            {
                Dm.@new<obj_effect_temp_visual_revenant>(bot.loc);
                bot.bot_access_flags = Dm.bitand(bot.bot_access_flags, ~(int)BOT_COVER_LOCKED);
                bot.bot_access_flags = Dm.bitor(bot.bot_access_flags, BOT_COVER_MAINTS_OPEN);
                await bot.emag_act(revenant);
            }
        }
        foreach (mob_living_carbon_human human in Dm.each<mob_living_carbon_human>(victim))
        {
            if (human == caster)
                continue;
            if (Dm.truthy(human.can_block_magic(antimagic_flags)))
                continue;
            to_chat(human, span_revenwarning(I18n.T("You feel [].", pick(I18n.T("your sense of direction flicker out"), I18n.T("a stabbing pain in your head"), I18n.T("your mind fill with static")))));
            Dm.@new<obj_effect_temp_visual_revenant>(human.loc);
            await human.emp_act(EMP_HEAVY);
        }
        foreach (obj thing in Dm.each<obj>(victim))
        {
            if (Dm.truthy(is_type_in_typecache(thing, no_emag_typecache)))
                continue;
            if (!prob(20))
                continue;
            if (prob(50))
                Dm.@new<obj_effect_temp_visual_revenant>(thing.loc);
            await thing.emag_act(revenant);
        }
        // Only works on cyborgs, not AI!
        foreach (mob_living_silicon_robot cyborg in Dm.each<mob_living_silicon_robot>(victim))
        {
            playsound(cyborg, Dm.resource("sound/machines/warning-buzzer.ogg"), 50, TRUE);
            Dm.@new<obj_effect_temp_visual_revenant>(cyborg.loc);
            await cyborg.spark_system.start();
            await cyborg.emp_act(EMP_HEAVY);
        }
    }
}

//Blight: Infects nearby humans and in general messes living stuff up.
// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:348
public partial class datum_action_cooldown_spell_aoe_revenant_blight : datum_action_cooldown_spell_aoe_revenant
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:358
    public override async DmTask cast_on_thing_in_aoe(atom victim = null, atom caster = null)
    {
        foreach (mob_living mob in Dm.each<mob_living>(victim))
        {
            if (mob == caster)
                continue;
            if (Dm.truthy(mob.can_block_magic(antimagic_flags)))
            {
                to_chat(caster, span_warning(I18n.T("The spell had no effect on []!", mob)));
                continue;
            }
            Dm.@new<obj_effect_temp_visual_revenant>(mob.loc);
            if (iscarbon(mob))
            {
                if (ishuman(mob))
                {
                    mob_living_carbon_human H = (mob_living_carbon_human)mob;
                    H.set_haircolor("#1d2953", @override: TRUE); //will be reset when blight is cured
                    bool blightfound = false;
                    foreach (datum_disease_revblight blight in Dm.each<datum_disease_revblight>(H.diseases))
                    {
                        blightfound = true;
                        if (Dm.num(blight.stage) < 5)
                            blight.stage = Dm.num(blight.stage) + 1;
                    }
                    if (!blightfound)
                    {
                        await H.ForceContractDisease(Dm.@new<datum_disease_revblight>(), FALSE, TRUE);
                        to_chat(H, span_revenminor(I18n.T("You feel [].", pick(I18n.T("suddenly sick"), I18n.T("a surge of nausea"), I18n.T("like your skin is <i>wrong</i>")))));
                    }
                }
                else
                {
                    if (mob.reagents != null)
                        await ((datum_reagents)mob.reagents).add_reagent(typeof(datum_reagent_toxin_plasma), 5);
                }
            }
            else
            {
                await mob.adjust_tox_loss(5);
            }
        }
        foreach (obj_structure_spacevine vine in Dm.each<obj_structure_spacevine>(victim)) //Fucking with botanists, the ability.
        {
            await vine.add_atom_colour("#823abb", TEMPORARY_COLOUR_PRIORITY);
            Dm.@new<obj_effect_temp_visual_revenant>(vine.loc);
            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), vine), 10, file: "code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm", line: 386);
        }
        foreach (obj_structure_glowshroom shroom in Dm.each<obj_structure_glowshroom>(victim))
        {
            await shroom.add_atom_colour("#823abb", TEMPORARY_COLOUR_PRIORITY);
            Dm.@new<obj_effect_temp_visual_revenant>(shroom.loc);
            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), shroom), 10, file: "code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm", line: 390);
        }
        foreach (obj_machinery_hydroponics tray in Dm.each<obj_machinery_hydroponics>(victim))
        {
            Dm.@new<obj_effect_temp_visual_revenant>(tray.loc);
            tray.set_pestlevel(rand(8, 10));
            tray.set_weedlevel(rand(8, 10));
            tray.set_toxic(rand(45, 55));
        }
    }
}

// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:397
public partial class datum_action_cooldown_spell_aoe_revenant_haunt_object : datum_action_cooldown_spell_aoe_revenant
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:410
    public override DmList get_things_to_cast_on(atom center = null)
    {
        DmList things = Dm.list();
        foreach (obj_item nearby_item in Dm.each<obj_item>(range(aoe_radius, center)))
        {
            // Don't throw around anchored things or dense things
            // (Or things not on a turf but I am not sure if range can catch that)
            if (Dm.truthy(nearby_item.anchored) || Dm.truthy(nearby_item.density) || !isturf(nearby_item.loc))
                continue;
            // Don't throw abstract things
            if (Dm.truthy(Dm.bitand(nearby_item.item_flags, ABSTRACT)))
                continue;
            // Don't throw things we can't see
            if (nearby_item.invisibility >= INVISIBILITY_REVENANT)
                continue;
            // Don't throw things that are already throwing themself
            if (nearby_item.ai_controller is datum_ai_controller_haunted)
                continue;

            Dm.append(ref things, nearby_item);
        }

        return things;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:431
    public override async DmTask cast_on_thing_in_aoe(atom victim = null, atom caster = null)
    {
        float distance_from_caster = get_dist(get_turf(victim), get_turf(caster));
        float chance_of_haunting = 150 * (1 / distance_from_caster);
        if (!prob(chance_of_haunting))
            return;

        Dm.@new<obj_effect_temp_visual_revenant>(get_turf(victim));

        await victim.AddComponent(typeof(datum_component_haunted_item),
            "#823abb",
            rand(1 * MINUTES, 3 * MINUTES),
            aoe_radius - 1,
            span_revenwarning(I18n.T("[] begins to float and twirl into the air as it glows a ghastly purple!", victim)),
            span_revenwarning(I18n.T("[] falls back to the ground, stationary once more.", victim)));
    }
}

//Vortex: Causes storage objects to dump their contents and nearby objects to get sucked into the center
// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:448
public partial class datum_action_cooldown_spell_aoe_revenant_vortex : datum_action_cooldown_spell_aoe_revenant
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:459
    public override async DmTask cast_on_thing_in_aoe(atom victim = null, atom caster = null)
    {
        foreach (obj_item_storage cursed_storage in Dm.each<obj_item_storage>(victim))
        {
            if (Dm.truthy(cursed_storage.atom_storage?.locked))
                continue;

            await cursed_storage.emptyStorage();
            Dm.@new<obj_effect_temp_visual_revenant>(victim);
        }
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:467
    public override async DmTask<object> cast(atom cast_on = null)
    {
        await movement_effect(cast_on);
        return await base.cast(cast_on);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:471
    public virtual async DmTask movement_effect(atom cast_on = null)
    {
        await goonchem_vortex(get_turf(cast_on), FALSE, 3);
        playsound(cast_on, Dm.resource("sound/machines/woosh.ogg"), 50, TRUE);
    }
}

//Vortex: Throws nearby objects away with a large force
// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:476
public partial class datum_action_cooldown_spell_aoe_revenant_vortex_scatter : datum_action_cooldown_spell_aoe_revenant_vortex
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:486
    public override async DmTask movement_effect(atom cast_on = null)
    {
        await goonchem_vortex(get_turf(cast_on), TRUE, 5); // pushing is much stronger than pulling
        playsound(cast_on, Dm.resource("sound/machines/hiss.ogg"), 50, TRUE);
    }
}

public sealed partial class TgState
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm:310  /datum/action/cooldown/spell/aoe/revenant/malfunction's var/static/list/no_emag_typecache
    internal DmList datum_action_cooldown_spell_aoe_revenant_malfunction__no_emag_typecache;
}
