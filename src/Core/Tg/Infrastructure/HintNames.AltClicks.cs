using System;
using System.Collections.Generic;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.Infrastructure_HintNames_AltClicks;

namespace Anomaly.Core.Tg;

// DEVIATION(DV764): the Alt clicks tg handles and never names (docs/ai/research/unnamed-clicks.md), each named from its tg click_alt in the
// words of its feedback text. A name is what the click does now; null where it does something only some other way. `dead` marks a handler that
// in every unnamed state only refuses or does nothing, so the click then is no action at all (HintNames.DoesNothing). Every row's handler is
// tg's click_alt of the row's type (the file and line in docs/ai/research/unnamed-clicks.md).
public static partial class HintNames
{
    private static (Type, string, ScreentipHint, Func<mob, atom, string>, bool) Alt<T>(Func<mob, T, string> name, bool dead = false) where T : atom
        => (typeof(T), "click_alt", AltClick, (user, target) => target is T t ? name(user, t) : null, dead);

    private static IEnumerable<(Type, string, ScreentipHint, Func<mob, atom, string>, bool)> AltClicks() =>
    [
        // code/game/machinery
        Alt<obj_item_grenade_barrier>((_, _) => I18n.T(Tx.change_mode)),
        Alt<obj_machinery_computer_dna_console>((_, c) => c.diskette != null ? I18n.T(Tx.remove_disk) : null, true),
        Alt<obj_machinery_computer_piratepad_control_civilian>((_, c) => c.inserted_scan_id != null ? I18n.T(Tx.remove_id) : null, true),
        Alt<obj_machinery_computer_prisoner>((_, c) => c.contained_id != null ? I18n.T(Tx.remove_id) : null, true),
        Alt<obj_machinery_defibrillator_mount>((_, m) => m.defib != null && !Dm.truthy(m.clamps_locked) ? I18n.T(Tx.remove_defibrillator) : null, true),
        Alt<obj_machinery_dna_infuser>((_, m) => !Dm.truthy(m.infusing) && m.infusing_from != null ? I18n.T(Tx.remove_sample) : null, true),
        Alt<obj_machinery_harvester>((_, m) => Dm.truthy(m.panel_open) ? I18n.T(Tx.rotate_output)
            : !Dm.truthy(m.harvesting) && !Dm.truthy(m.state_open) && m.occupant != null ? I18n.T(Tx.start_harvesting) : null, true),
        Alt<obj_machinery_sleeper>((_, m) => Dm.truthy(m.state_open) ? I18n.T(Tx.close) : I18n.T(Tx.open)),
        Alt<obj_machinery_space_heater_improvised_chem_heater>((_, m) => m.beaker != null ? I18n.T(Tx.remove_beaker) : null, true),
        Alt<obj_machinery_stasis>((_, m) => Dm.world.time < Dm.num(m.stasis_can_toggle) ? null : Dm.truthy(m.stasis_enabled) ? I18n.T(Tx.turn_off) : I18n.T(Tx.turn_on), true),

        // code/game/objects
        Alt<obj_item_airlock_painter_decal_cyborg>((_, _) => null, true),
        Alt<obj_item_airlock_painter>((_, p) => p.ink != null ? I18n.T(Tx.remove_ink) : null, true),
        Alt<obj_item_analyzer>((_, a) => Dm.truthy(a.cooldown) ? null : I18n.T(Tx.check_barometer), true),
        Alt<obj_item_borg_apparatus_organ_storage>((_, a) => a.stored != null ? I18n.T(Tx.drop_organ) : null, true),
        Alt<obj_item_borg_apparatus>((user, a) => a.stored != null && issilicon(user) ? I18n.T(Tx.drop_item) : null, true),
        Alt<obj_item_borg_cleaner_box>((_, b) => Dm.truthy(b.locked) ? I18n.T(Tx.unlock) : I18n.T(Tx.@lock)),
        Alt<obj_item_broadcast_camera>((_, c) => Dm.truthy(c.active_microphone) ? I18n.T(Tx.microphone_off) : I18n.T(Tx.microphone_on)),
        Alt<obj_item_construction_plumbing>((_, _) => I18n.T(Tx.open_menu)),
        Alt<obj_item_desynchronizer>((_, _) => I18n.T(Tx.set_duration)),
        Alt<obj_item_flamethrower>((_, f) => f.ptank != null ? I18n.T(Tx.remove_tank) : null),
        Alt<obj_item_geiger_counter>((_, g) => Dm.truthy(g.scanning) ? I18n.T(Tx.reset_count) : null, true),
        Alt<obj_item_healthanalyzer>((_, h) => Dm.eq(h.mode, SCANNER_NO_MODE) ? null
            : Dm.eq(h.mode, SCANNER_VERBOSE) ? I18n.T(Tx.hide_limb_damage) : I18n.T(Tx.show_limb_damage), true),
        Alt<obj_item_implantpad>((_, p) => Dm.truthy(p.inserted_case) ? I18n.T(Tx.remove_case) : null, true),
        Alt<obj_item_lipstick>((_, _) => I18n.T(Tx.change_style)),
        Alt<obj_item_pillow>((_, p) => p.pillow_trophy != null ? I18n.T(Tx.remove_tag) : null, true),
        Alt<obj_item_plunger>((_, _) => I18n.T(Tx.set_layer)),
        Alt<obj_item_quantum_keycard>((_, k) => k.qpad != null ? I18n.T(Tx.unlink) : null, true),
        Alt<obj_item_radio_headset>((user, h) => user is mob_living && Dm.truthy(h.command)
            ? Dm.truthy(h.use_command) ? I18n.T(Tx.loud_mode_off) : I18n.T(Tx.loud_mode_on) : null, true),
        Alt<obj_item_reagent_containers_borghypo>((_, _) => I18n.T(Tx.set_amount)),
        Alt<obj_item_rwd>((_, _) => I18n.T(Tx.change_cable_layer)),
        Alt<obj_item_spear_explosive>((_, _) => I18n.T(Tx.set_war_cry)),
        Alt<obj_item_stack_medical_mesh>((_, _) => null, true),
        Alt<obj_item_stack_wrapping_paper>((_, _) => I18n.T(Tx.change_colors)),
        Alt<obj_item_storage_belt_sheath>((_, s) => Dm.truthy(Dm.length(s.contents)) ? I18n.T(Tx.draw) : null, true),
        Alt<obj_item_storage_bubblegum_wrapper>((_, w) => Dm.locate<obj_item_food_bubblegum>(w.contents) != null ? I18n.T(Tx.take_gum) : null, true),
        Alt<obj_item_storage_lockbox_medal>((_, b) => Dm.truthy(b.atom_storage.locked) ? null : Dm.truthy(b.open) ? I18n.T(Tx.close_lid) : I18n.T(Tx.open_lid), true),
        Alt<obj_item_swapper>((_, s) => !QDELETED(s.linked_swapper) ? I18n.T(Tx.unlink) : null, true),
        Alt<obj_item_tank_internals>((user, t) => user is mob_living_carbon c ? c.@internal == t ? I18n.T(Tx.turn_off_internals) : I18n.T(Tx.turn_on_internals) : null),
        Alt<obj_item_taperecorder>((_, r) => r.mytape != null && !Dm.truthy(r.playing) && !Dm.truthy(r.recording) ? I18n.T(Tx.play) : null),
        Alt<obj_item_training_toolbox>((_, _) => I18n.T(Tx.press_lap)),
        Alt<obj_structure_chair_bronze>((_, c) => Dm.truthy(Dm.bitand(c.datum_flags, DF_ISPROCESSING)) ? I18n.T(Tx.stop_spinning) : I18n.T(Tx.spin)),
        Alt<obj_structure_closet_crate_secure_loot>((_, c) => Dm.truthy(c.locked) ? I18n.T(Tx.enter_code) : Dm.truthy(c.opened) ? I18n.T(Tx.close) : I18n.T(Tx.open)),
        Alt<obj_structure_etherealball>((_, b) => Dm.truthy(b.anchored) ? I18n.T(Tx.unlock) : I18n.T(Tx.@lock)),
        Alt<obj_structure_sacrificealtar>((_, a) => Dm.truthy(a.has_buckled_mobs()) ? I18n.T(Tx.sacrifice) : null, true),
        Alt<obj_structure_training_machine>((_, m) => Dm.truthy(m.has_buckled_mobs()) ? I18n.T(Tx.unbuckle)
            : m.attached_item != null && !Dm.truthy(Dm.bitand(m.obj_flags, EMAGGED)) ? I18n.T(Tx.remove_item) : null, true),

        // code/modules
        Alt<obj_structure_sign_painting>((_, p) => p.current_canvas != null ? I18n.T(Tx.change_frame) : null, true),
        Alt<obj_machinery_atmospherics_components_unary>((user, _) => HAS_TRAIT(user, TRAIT_VENTCRAWLER_NUDE) || HAS_TRAIT(user, TRAIT_VENTCRAWLER_ALWAYS)
            ? I18n.T(Tx.crawl_in) : null, true),
        Alt<obj_machinery_portable_atmospherics_pipe_scrubber>((_, _) => null, true),
        Alt<obj_machinery_portable_atmospherics>((_, p) => Dm.truthy(p.holding) ? I18n.T(Tx.remove_tank) : null, true),
        Alt<obj_item_toy_cards_deck>((_, d) => HAS_TRAIT(d, TRAIT_WIELDED) ? I18n.T(Tx.shuffle) : null, true),
        Alt<obj_item_supplypod_beacon>((_, b) => b.express_console != null ? I18n.T(Tx.unlink) : null, true),
        Alt<obj_item_clothing_glasses_debug>((_, g) => Dm.truthy(g.xray) ? I18n.T(Tx.x_ray_off) : I18n.T(Tx.x_ray_on)),
        Alt<obj_item_clothing_glasses_eyepatch>((_, _) => I18n.T(Tx.flip)),
        Alt<obj_item_clothing_head_costume_rice_hat>((_, h) => Dm.truthy(h.reversed) ? I18n.T(Tx.raise) : I18n.T(Tx.lower)),
        Alt<obj_item_clothing_head_fedora_inspector_hat>((_, _) => I18n.T(Tx.set_prefix)),
        Alt<obj_item_clothing_head_helmet_sec>((_, _) => I18n.T(Tx.flip_visor)),
        Alt<obj_item_clothing_head_helmet_space>((_, h) => Dm.truthy(h.has_visor) ? I18n.T(Tx.adjust_visor) : null),
        Alt<obj_item_clothing_head_soft>((_, _) => I18n.T(Tx.flip)),
        Alt<obj_item_clothing_mask_animal>((_, m) => Dm.truthy(Dm.bitand(m.clothing_flags, VOICEBOX_TOGGLABLE))
            ? Dm.truthy(Dm.bitand(m.clothing_flags, VOICEBOX_DISABLED)) ? I18n.T(Tx.voicebox_on) : I18n.T(Tx.voicebox_off) : null),
        // held, not worn and not tied on the head: a mask ties up on the neck, a neckerchief unties
        Alt<obj_item_clothing_mask_bandana>((user, b) => Dm.truthy(user.is_holding(b)) && !Dm.truthy(Dm.bitand(b.slot_flags, ITEM_SLOT_HEAD))
            ? Dm.truthy(Dm.bitand(b.slot_flags, ITEM_SLOT_MASK)) ? I18n.T(Tx.tie_on_neck) : I18n.T(Tx.untie) : null),
        Alt<obj_item_clothing_mask_breath>((_, m) => Dm.truthy(m.adjustable) ? I18n.T(Tx.adjust) : null),
        Alt<obj_item_clothing_mask_facescarf>((_, _) => I18n.T(Tx.adjust)),
        Alt<obj_item_clothing_suit_hooded_wintercoat>((_, c) => Dm.truthy(c.can_altclick_zip) ? Dm.truthy(c.zipped) ? I18n.T(Tx.unzip) : I18n.T(Tx.zip) : null, true),
        Alt<obj_item_clothing_suit_space>((_, s) => Dm.truthy(s.cell_cover_open) ? I18n.T(Tx.close_cell_cover) : I18n.T(Tx.open_cell_cover)),
        Alt<obj_item_detective_scanner>((_, _) => I18n.T(Tx.clear_logs)),
        Alt<obj_machinery_icecream_vat>((_, v) => v.custom_ice_cream_beaker != null ? I18n.T(Tx.remove_beaker) : null, true),
        Alt<obj_machinery_biogenerator>((_, b) => b.beaker != null ? I18n.T(Tx.remove_beaker) : null, true),
        Alt<obj_item_clothing_suit_hooded_cloak_goliath>((user, c) => Dm.truthy(user.is_holding(c)) ? I18n.T(Tx.adjust) : null),
        Alt<obj_item_stack_marker_beacon>((_, _) => I18n.T(Tx.select_color)),
        Alt<obj_machinery_mineral_ore_redemption>((_, m) => Dm.truthy(m.panel_open) ? I18n.T(Tx.rotate_input_and_output) : null, true),
        Alt<obj_structure_marker_beacon>((_, _) => I18n.T(Tx.select_color)),
        // unlock_with_id: refused when emagged, with the maintenance panel open or without access
        Alt<mob_living_basic_bot>((user, b) => !Dm.truthy(Dm.bitand(b.bot_access_flags, BOT_COVER_EMAGGED | BOT_COVER_MAINTS_OPEN)) && Dm.truthy(Waiting.NoSleep(b.allowed__proc(user)))
            ? Dm.truthy(Dm.bitand(b.bot_access_flags, BOT_COVER_LOCKED)) ? I18n.T(Tx.unlock) : I18n.T(Tx.@lock) : null),
        Alt<obj_item_brain_processor_positronic>((_, _) => I18n.T(Tx.set_personality)),
        // the frame's own click_alt passes the click to its computer (computer.dm:239): the ID first, then a pAI
        Alt<obj_machinery_modular_computer>((user, m) => m.cpu == null || issilicon(user) ? null
            : m.cpu.stored_id != null ? I18n.T(Tx.remove_id) : m.cpu.inserted_pai is obj_item_pai_card ? I18n.T(Tx.remove_pai) : null, true),
        Alt<obj_item_paper_carbon>((_, _) => null, true),
        Alt<obj_item_paper>((_, _) => I18n.T(Tx.fold_plane)),
        Alt<obj_item_papercutter>((_, c) => c.stored_paper != null ? I18n.T(Tx.take_paper)
            : c.stored_blade != null && !Dm.truthy(c.blade_secured) ? I18n.T(Tx.take_blade) : null, true),
        Alt<obj_structure_pipe_cleaner>((_, _) => I18n.T(Tx.pull_up)),
        Alt<obj_item_gun_ballistic_automatic_l6_saw>((_, g) => Dm.truthy(g.cover_open) ? I18n.T(Tx.close_cover) : I18n.T(Tx.open_cover)),
        Alt<obj_item_gun_ballistic_bow>((_, b) => b.chambered != null ? I18n.T(Tx.take_arrow) : null, true),
        Alt<obj_item_reagent_containers_chem_pack>((_, p) => Dm.truthy(Dm.bitand((p.reagents as datum_reagents)?.flags, SEALED_CONTAINER)) ? null : I18n.T(Tx.seal), true),
        Alt<obj_item_sales_tagger>((_, _) => I18n.T(Tx.set_profit_cut)),
        // only a mind whose antagonist can hijack (emergency_console.dm:45)
        Alt<obj_machinery_computer_emergency_shuttle>((user, _) => Dm.truthy(user.mind?.get_hijack_speed()) ? I18n.T(Tx.hijack) : null, true),
        Alt<obj_machinery_transport_crossing_signal>((user, s) => Dm.truthy(s.panel_open) && Dm.eq((user.get_active_held_item() as obj_item)?.tool_behaviour, TOOL_WRENCH)
            ? I18n.T(Tx.rotate) : null, true),
        // a rider's Alt click is the vehicle's (it takes the key out); anyone else's opens or shuts the hood
        Alt<obj_vehicle_ridden_golfcart>((user, c) => Dm.@in(user, c.buckled_mobs) ? c.inserted_key != null ? I18n.T(Tx.remove_key) : null
            : Dm.truthy(c.hood_open) ? I18n.T(Tx.close_hood) : I18n.T(Tx.open_hood), true),
        Alt<obj_vehicle_ridden_lavaboat_dragon>((_, _) => I18n.T(Tx.bottle)),
        Alt<obj_vehicle_ridden>((user, v) => v.inserted_key != null && v.is_occupant(user) ? I18n.T(Tx.remove_key) : null, true),
        Alt<obj_machinery_mailsorter>((_, m) => Dm.truthy(m.panel_open) ? I18n.T(Tx.rotate_output) : null, true),
    ];
}
