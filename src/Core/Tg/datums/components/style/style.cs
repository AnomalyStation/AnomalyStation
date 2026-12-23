// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/style/style.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using System.Globalization;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_components_style_style;

namespace Anomaly.Core.Tg;

public partial class datum_component_style
{
    private const int STYLE_DULL = 1;
    private const int STYLE_COOL = 2;
    private const int STYLE_BRUTAL = 3;
    private const int STYLE_ABSOLUTE = 4;
    private const int STYLE_SPACED = 5;

    private const string ACTION_KILL = "KILL";
    private const string ACTION_MINOR_KILL = "MINOR KILL";
    private const string ACTION_MAJOR_KILL = "MAJOR KILL";
    private const string ACTION_DISRESPECT = "DISRESPECT";
    private const string ACTION_MELEED = "MELEE'D";
    private const string ACTION_ORE_MINED = "ORE MINED";
    private const string ACTION_TRAPPER = "TRAPPER";
    private const string ACTION_PARRIED = "PARRIED";
    private const string ACTION_PROJECTILE_BOOST = "PROJECTILE BOOST";
    private const string ACTION_GIBTONITE_HIT = "GIBTONITE HIT";
    private const string ACTION_GIBTONITE_BOOM = "GIBTONITE BOOM";
    private const string ACTION_GIBTONITE_DEFUSED = "GIBTONITE DEFUSED";
    private const string ACTION_MARK_DETONATED = "MARK DETONATED";
    private const string ACTION_GEYSER_MARKED = "GEYSER MARKED";
    private const string ACTION_VENT_TAPPED = "VENT TAPPED";

    // tg: code/datums/components/style/style.dm:44  var/static/list/rankup_sounds, in rank order
    public static DmList rankup_sounds => TgState.Current.datum_component_style__rankup_sounds ??= Dm.list(
            Dm.list(Dm.resource("sound/items/style/combo_dull1.ogg"), Dm.resource("sound/items/style/combo_dull2.ogg"), Dm.resource("sound/items/style/combo_dull3.ogg")),
            Dm.list(Dm.resource("sound/items/style/combo_cool1.ogg"), Dm.resource("sound/items/style/combo_cool2.ogg"), Dm.resource("sound/items/style/combo_cool3.ogg")),
            Dm.list(Dm.resource("sound/items/style/combo_brutal1.ogg"), Dm.resource("sound/items/style/combo_brutal2.ogg"), Dm.resource("sound/items/style/combo_brutal3.ogg")),
            Dm.list(Dm.resource("sound/items/style/combo_absolute1.ogg"), Dm.resource("sound/items/style/combo_absolute2.ogg"), Dm.resource("sound/items/style/combo_absolute3.ogg")),
            Dm.list(Dm.resource("sound/items/style/combo_spaced1.ogg"), Dm.resource("sound/items/style/combo_spaced2.ogg")));
}

public sealed partial class TgState
{
    internal DmList datum_component_style__rankup_sounds;
}

// The mining style meter's component: points for stylish acts, a rank shown on the HUD, more ore at high rank, and hotswapping.
// tg: code/datums/components/style/style.dm:25
public partial class datum_component_style : datum_component
{
    // tg: code/datums/components/style/style.dm:75
    [DmParams("multitooled", "stored_permanent_multiplier")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        await DmTask.CompletedTask;
        object multitooled_arg = Dm.arg(__extra, 0);
        float? stored_permanent_multiplier = Dm.arg<float?>(__extra, 1);
        if (parent is not mob)
            return COMPONENT_INCOMPATIBLE;

        START_PROCESSING(SSdcs, this);
        if (Dm.truthy(multitooled_arg))
            multitooled = Dm.num(multitooled_arg);
        if (stored_permanent_multiplier is float stored && stored != 0)
            permanent_multiplier = stored;
        return null;
    }

    // tg: code/datums/components/style/style.dm:85
    public override async DmTask RegisterWithParent()
    {
        await DmTask.CompletedTask;
        RegisterSignal(parent, COMSIG_USER_PRE_ITEM_ATTACK, nameof(hotswap));
        RegisterSignal(parent, COMSIG_MOB_MINED, nameof(on_mine));
        RegisterSignal(parent, COMSIG_MOB_APPLY_DAMAGE, nameof(on_take_damage));
        RegisterSignal(parent, COMSIG_MOB_EMOTED("taunt"), nameof(on_taunt));
        RegisterSignal(parent, COMSIG_MOB_ITEM_ATTACK, nameof(on_attack));
        RegisterSignal(parent, COMSIG_LIVING_UNARMED_ATTACK, nameof(on_punch));
        RegisterSignal(SSdcs, COMSIG_GLOB_MOB_DEATH, nameof(on_death));
        RegisterSignal(parent, COMSIG_LIVING_RESONATOR_BURST, nameof(on_resonator_burst));
        RegisterSignal(parent, COMSIG_LIVING_PROJECTILE_PARRIED, nameof(on_projectile_parry));
        RegisterSignal(parent, COMSIG_LIVING_DEFUSED_GIBTONITE, nameof(on_gibtonite_defuse));
        RegisterSignal(parent, COMSIG_LIVING_CRUSHER_DETONATE, nameof(on_crusher_detonate));
        RegisterSignal(parent, COMSIG_LIVING_DISCOVERED_GEYSER, nameof(on_geyser_discover));
        RegisterSignal(parent, COMSIG_LIVING_ON_VENT_WIN, nameof(on_vent_win));
        RegisterSignal(parent, COMSIG_MOB_HUD_CREATED, nameof(on_hud_created));
        ADD_TRAIT(parent, TRAIT_MINING_PARRYING, STYLE_TRAIT);
        if (((mob)parent).hud_used != null)
            on_hud_created();
    }

    // tg: code/datums/components/style/style.dm:105
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        await DmTask.CompletedTask;
        UnregisterSignal(parent, COMSIG_USER_PRE_ITEM_ATTACK);
        UnregisterSignal(parent, COMSIG_MOB_MINED);
        UnregisterSignal(parent, COMSIG_MOB_APPLY_DAMAGE);
        UnregisterSignal(parent, COMSIG_MOB_EMOTED("taunt"));
        UnregisterSignal(parent, Dm.list(COMSIG_MOB_ITEM_ATTACK, COMSIG_LIVING_UNARMED_ATTACK));
        UnregisterSignal(SSdcs, COMSIG_GLOB_MOB_DEATH);
        UnregisterSignal(parent, COMSIG_LIVING_RESONATOR_BURST);
        UnregisterSignal(parent, COMSIG_LIVING_PROJECTILE_PARRIED);
        UnregisterSignal(parent, COMSIG_LIVING_DEFUSED_GIBTONITE);
        UnregisterSignal(parent, COMSIG_LIVING_CRUSHER_DETONATE);
        UnregisterSignal(parent, COMSIG_LIVING_DISCOVERED_GEYSER);
        UnregisterSignal(parent, COMSIG_MOB_HUD_CREATED);
        REMOVE_TRAIT(parent, TRAIT_MINING_PARRYING, STYLE_TRAIT);
    }

    // tg: code/datums/components/style/style.dm:120
    public override object Destroy(float? force = null)
    {
        STOP_PROCESSING(SSdcs, this);
        QDEL_NULL(ref meter);
        QDEL_NULL(ref meter_image);
        var mob_parent = (mob)parent;
        if (mob_parent.hud_used != null)
            Waiting.NoSleep(mob_parent.hud_used.show_hud(mob_parent.hud_used.hud_version));
        return base.Destroy(force);
    }

    // tg: code/datums/components/style/style.dm:130
    [SignalHandler]
    public virtual void on_hud_created(datum source = null)
    {
        var owner = (mob)parent;
        meter = Waiting.NoSleep(owner.hud_used.add_screen_object(typeof(atom_movable_screen_style_meter_background), HUD_MOB_STYLE_METER, update_screen: TRUE)) as atom_movable_screen_style_meter_background;
        meter_image = Dm.@new<atom_movable_screen_style_meter>();
        Dm.append(meter.vis_contents, meter_image);
        meter_image.add_filter("meter_mask", 1, Dm.list(Dm.kv("type", "alpha"), Dm.kv("icon", icon(Dm.resource("icons/hud/style_meter.dmi"), "style_meter")), Dm.kv("flags", MASK_INVERSE)));
        meter.update_appearance();
        meter_image.update_appearance();
        update_screen();
    }

    // tg: code/datums/components/style/style.dm:142
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        float seconds = Dm.num(seconds_per_tick);
        point_multiplier = Dm.round(Math.Max(point_multiplier - 0.2f * seconds, 1), 0.1f);
        change_points(-5 * seconds * MathF.Ceiling((style_points + 1) / 200), use_multiplier: false);
        update_screen();
        return null;
    }

    // tg: code/datums/components/style/style.dm:147
    public virtual void add_action(string action, float amount)
    {
        if (Dm.num(length(actions)) > 9)
            actions.Cut(1, 2);
        int action_id = 0;
        int count = (int)Dm.num(length(actions));
        if (count > 0)
        {
            string last_action = Dm.str(actions[count]);
            if (action == Dm.str(actions[last_action]))
                amount *= 0.5f;
            action_id = (int)Dm.num(text2num(last_action)) + 1;
        }
        actions[action_id.ToString(CultureInfo.InvariantCulture)] = action;
        change_points(amount);
        _addtimer(Dm.@new<datum_callback>(this, nameof(remove_action), action_id.ToString(CultureInfo.InvariantCulture)), 10 * SECONDS, file: "code/datums/components/style/style.dm", line: 157);
    }

    // tg: code/datums/components/style/style.dm:159
    public virtual void remove_action(object action_id = null)
    {
        actions.Remove(action_id);
        update_screen();
    }

    // tg: code/datums/components/style/style.dm:163
    public virtual void change_points(float amount, bool use_multiplier = true)
    {
        if (amount == 0)
            return;

        float modified_amount = amount * (amount > 0 ? 1 - 0.1f * rank : 1) * (use_multiplier ? permanent_multiplier + point_multiplier : 1);
        style_points = Math.Max(style_points + modified_amount, -1);
        update_screen();

        if (style_points > high_score)
        {
            var mob_parent = (mob)parent;
            if (((int)Dm.num(mob_parent.flags_1) & ADMIN_SPAWNED_1) != 0 || ((int)Dm.num(mob_parent.datum_flags) & DF_VAR_EDITED) != 0 || ((int)Dm.num(datum_flags) & DF_VAR_EDITED) != 0 || !Dm.truthy(SSachievements?.achievements_enabled) || mob_parent.client == null) // No varediting/spawning this or the owner
                return;

            float award_status = Dm.num(mob_parent.client.get_award_status(typeof(datum_award_score_style_score)));

            if (award_status >= style_points)
            {
                high_score = style_points;
                return;
            }

            mob_parent.client.give_award(typeof(datum_award_score_style_score), mob_parent, style_points - award_status);
            high_score = style_points;
        }
    }

    // tg: code/datums/components/style/style.dm:186
    public virtual void update_screen(object rank_changed = null)
    {
        float? go_back = null;
        if (rank_changed != null)
        {
            timerid = null;
            int new_rank = (int)Dm.num(rank_changed);
            if (new_rank == point_to_rank())
            {
                go_back = rank > new_rank ? 100 : 0;

                var mob_parent = (mob)parent;
                if (Dm.truthy(multitooled) && new_rank > rank) // make funny noises
                    mob_parent.playsound_local(get_turf(mob_parent), pick((DmList)rankup_sounds[new_rank]), 70, vary: FALSE);

                if (rank < hotswap_rank && new_rank >= hotswap_rank)
                    mob_parent.balloon_alert(mob_parent, I18n.T(Tx.hotswapping_enabled));
                else if (rank >= hotswap_rank && new_rank < hotswap_rank)
                    mob_parent.balloon_alert(mob_parent, I18n.T(Tx.hotswapping_disabled));

                rank = new_rank;
            }
        }

        if (meter == null)
            return;
        meter.maptext = format_rank_string((int)rank) + generate_multiplier() + generate_actions();
        meter.maptext_y = Dm.num(Dm.initial(meter, (atom_movable_screen_style_meter_background p) => p.maptext_y)) - 12 * Dm.num(length(actions));
        update_meter(point_to_rank(), go_back);
    }

    // tg: code/datums/components/style/style.dm:213
    public virtual void update_meter(int new_rank, float? go_back = null)
    {
        if (go_back != null)
            Dm.animate(meter_image.get_filter("meter_mask"), Dm.named("time", 0 * SECONDS), Dm.named("flags", ANIMATION_END_NOW), Dm.named("x", go_back));
        float x = rank > new_rank ? 0 : (rank < new_rank || style_points >= 500 ? 100 : (style_points % 100) + 1);
        Dm.animate(meter_image.get_filter("meter_mask"), Dm.named("time", 1 * SECONDS), Dm.named("x", x));
        if (new_rank != rank && timerid == null)
            timerid = _addtimer(Dm.@new<datum_callback>(this, nameof(update_screen), new_rank), 1 * SECONDS, file: "code/datums/components/style/style.dm", line: 218);
    }

    // tg: code/datums/components/style/style.dm:220
    public virtual string rank_to_color(int new_rank) => new_rank switch
    {
        STYLE_DULL => "#aaaaaa",
        STYLE_COOL => "#aaaaff",
        STYLE_BRUTAL => "#aaffff",
        STYLE_ABSOLUTE => "#66ffff",
        STYLE_SPACED => "#ffaa00",
        _ => null,
    };

    // tg: code/datums/components/style/style.dm:233
    public virtual int point_to_rank() => style_points switch
    {
        < 100 => STYLE_DULL,
        < 200 => STYLE_COOL,
        < 300 => STYLE_BRUTAL,
        < 400 => STYLE_ABSOLUTE,
        _ => STYLE_SPACED,
    };

    // tg: code/datums/components/style/style.dm:247
    public virtual string rank_to_string(int new_rank) => new_rank switch
    {
        STYLE_DULL => I18n.T(Tx.dull),
        STYLE_COOL => I18n.T(Tx.cool),
        STYLE_BRUTAL => I18n.T(Tx.brutal),
        STYLE_ABSOLUTE => I18n.T(Tx.absolute),
        STYLE_SPACED => I18n.T(Tx.spaced),
        _ => null,
    };

    // tg: code/datums/components/style/style.dm:260
    public virtual string format_rank_string(int new_rank) => MAPTEXT_PIXELLARI(Dm.text("<font color='[]'>[]</font>", rank_to_color(new_rank), rank_to_string(new_rank)));

    // tg: code/datums/components/style/style.dm:263
    public virtual string generate_multiplier() => "<br>" + MAPTEXT_GRAND9K(I18n.T(Tx.multiplier_x, permanent_multiplier + point_multiplier));

    // tg: code/datums/components/style/style.dm:266
    public virtual string generate_actions()
    {
        string action_string = "";
        int count = (int)Dm.num(length(actions));
        for (int i = 0; i < count; i++)
        {
            object action = actions[count - i];
            string name = Dm.str(actions[action]);
            action_string += "<br>" + MAPTEXT_GRAND9K(Dm.text("+ <font color='[]'>[]</font>", action_to_color(name), I18n.T(name)));
        }
        return action_string;
    }

    // tg: code/datums/components/style/style.dm:273
    public virtual string action_to_color(string action) => action switch
    {
        ACTION_KILL => "#ff0000",
        ACTION_MINOR_KILL => "#ff6666",
        ACTION_MAJOR_KILL => "#ffaa00",
        ACTION_DISRESPECT => "#990000",
        ACTION_MELEED => "#660033",
        ACTION_ORE_MINED => "#663366",
        ACTION_TRAPPER => "#363366",
        ACTION_PARRIED => "#591324",
        ACTION_PROJECTILE_BOOST => "#80112c",
        ACTION_GIBTONITE_HIT => "#201d40",
        ACTION_GIBTONITE_BOOM => "#1e176e",
        ACTION_GIBTONITE_DEFUSED => "#2b2573",
        ACTION_MARK_DETONATED => "#ac870e",
        ACTION_GEYSER_MARKED => "#364866",
        ACTION_VENT_TAPPED => "#366b55",
        _ => null,
    };

    /// Lets a user with rank >= hotswap_rank swap a stored item with the one in hand by hitting it with the held one
    // tg: code/datums/components/style/style.dm:307
    [SignalHandler]
    public virtual object hotswap(mob_living source = null, obj_item weapon = null, atom target = null, DmList modifiers = null)
    {
        if (rank < hotswap_rank || target is not obj_item item_target || get(target, typeof(mob_living)) != source)
            return NONE;

        if (((int)Dm.num(item_target.item_flags) & IN_STORAGE) == 0)
            return NONE;

        Waiting.Detach(hotswap_interact(source, weapon, item_target, modifiers));
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/datums/components/style/style.dm:319
    public virtual async DmTask hotswap_interact(mob_living source = null, obj_item weapon = null, obj_item target = null, DmList modifiers = null)
    {
        datum_storage atom_storage = target.loc.atom_storage;
        if (!Dm.truthy(atom_storage.can_insert(weapon, source, messages: FALSE)))
        {
            source.balloon_alert(source, I18n.T(Tx.unable_to_hotswap));
            return;
        }

        if (Dm.truthy(atom_storage.attempt_insert(weapon, source, @override: TRUE)) && Dm.truthy(await source.put_in_hands(target)))
            source.visible_message(span_notice(I18n.T(Tx.quickly_swaps_out_with, source, weapon, target)), span_notice(I18n.T(Tx.you_quickly_swap_with, weapon, target)));
        else
            source.balloon_alert(source, I18n.T(Tx.unable_to_hotswap));
    }

    /// Increase our permanent multiplier based on the modifier.
    // tg: code/datums/components/style/style.dm:331
    public virtual void adjust_permanent_multiplier(float modifier)
    {
        permanent_multiplier += modifier;
    }

    // tg: code/datums/components/style/style.dm:335
    [SignalHandler]
    public virtual void on_punch(mob_living_carbon_human punching_person = null, atom attacked_atom = null, object proximity = null)
    {
        if (!Dm.truthy(proximity) || !Dm.truthy(punching_person.combat_mode) || attacked_atom is not mob_living disrespected)
            return;

        if (IS_UNCONSCIOUS_OR_CRIT(disrespected) || Dm.truthy(disrespected.faction_check_atom(punching_person)) || !Dm.truthy(disrespected.has_faction(FACTION_MINING)))
            return;

        add_action(ACTION_DISRESPECT, 60 * (ismegafauna(disrespected) ? 2 : 1));
    }

    // tg: code/datums/components/style/style.dm:347
    [SignalHandler]
    public virtual void on_attack(mob_living attacking_person = null, mob_living attacked_mob = null)
    {
        if (attacked_mob == null || IS_UNCONSCIOUS_OR_CRIT(attacked_mob))
            return;

        var mob_parent = (mob)parent;
        if (Dm.truthy(attacking_person.faction_check_atom(attacked_mob)) || !Dm.truthy(attacked_mob.has_faction(FACTION_MINING))
            || (mob_parent.get_active_held_item() is obj_item_kinetic_crusher && Dm.truthy(attacked_mob.has_status_effect(typeof(datum_status_effect_crusher_mark)))))
            return;

        add_action(ACTION_MELEED, 50 * (ismegafauna(attacked_mob) ? 1.5f : 1));
    }

    // tg: code/datums/components/style/style.dm:360
    [SignalHandler]
    public virtual void on_mine(datum source = null, turf_closed_mineral rock = null, object exp_multiplier = null)
    {
        if (rock is turf_closed_mineral_gibtonite gib_rock)
        {
            switch ((int)gib_rock.stage)
            {
                case GIBTONITE_UNSTRUCK:
                    add_action(ACTION_GIBTONITE_HIT, 40);
                    return;
                case GIBTONITE_ACTIVE:
                case GIBTONITE_DETONATE:
                    add_action(ACTION_GIBTONITE_BOOM, 50);
                    return;
            }
        }

        if (rock.mineral_type != null)
        {
            if (Dm.truthy(exp_multiplier))
                add_action(ACTION_ORE_MINED, 40);
            rock.mineral_amt = MathF.Ceiling(Dm.num(rock.mineral_amt) * (1 + ((rank * 0.1f) - 0.3f))); // 20% less ore at first, up to 20% more at S-tier
        }
    }

    // tg: code/datums/components/style/style.dm:383
    [SignalHandler]
    public virtual void on_resonator_burst(datum source = null, mob creator = null, mob_living hit_living = null)
    {
        if (Dm.truthy(creator.faction_check_atom(hit_living)) || IS_UNCONSCIOUS_OR_CRIT(hit_living) || !Dm.truthy(hit_living.has_faction(FACTION_MINING)))
            return;

        add_action(ACTION_TRAPPER, 70);
    }

    // tg: code/datums/components/style/style.dm:391
    [SignalHandler]
    public virtual void on_projectile_parry(datum source = null, obj_projectile parried = null)
    {
        if (parried.firer == parent)
            add_action(ACTION_PROJECTILE_BOOST, 160); // This is genuinely really impressive
        else
            add_action(ACTION_PARRIED, 110);
    }

    // tg: code/datums/components/style/style.dm:399
    [SignalHandler]
    public virtual void on_gibtonite_defuse(datum source = null, object det_time = null)
    {
        add_action(ACTION_GIBTONITE_DEFUSED, Math.Min(40, 20 * (10 - Dm.num(det_time)))); // 40 to 180 points depending on speed
    }

    // tg: code/datums/components/style/style.dm:404
    [SignalHandler]
    public virtual void on_crusher_detonate(datum source = null, mob_living target = null, obj_item_kinetic_crusher crusher = null, object backstabbed = null)
    {
        if (target.stat == DEAD)
            return;

        bool has_brimdemon_trophy = locate<obj_item_crusher_trophy_brimdemon_fang>(crusher.trophies) != null;

        add_action(ACTION_MARK_DETONATED, Dm.round((Dm.truthy(backstabbed) ? 60 : 30) * (ismegafauna(target) ? 1.5f : 1) * (has_brimdemon_trophy ? 1.25f : 1), 1));
    }

    // tg: code/datums/components/style/style.dm:415
    [SignalHandler]
    public virtual void on_geyser_discover(datum source = null, obj_structure_geyser geyser = null)
    {
        add_action(ACTION_GEYSER_MARKED, 100);
    }

    // tg: code/datums/components/style/style.dm:420
    [SignalHandler]
    public virtual void on_vent_win(datum source = null, obj_structure_ore_vent vent = null)
    {
        float vent_value = Dm.num(vent.boulder_size) / BOULDER_SIZE_MEDIUM;
        add_action(ACTION_VENT_TAPPED, 250 * vent_value);
    }

    // Emote-based multipliers
    // tg: code/datums/components/style/style.dm:427
    [SignalHandler]
    public virtual void on_taunt()
    {
        point_multiplier = Dm.round(Math.Min(point_multiplier + 0.5f, 3), 0.1f);
        update_screen();
    }

    // Negative effects
    // tg: code/datums/components/style/style.dm:434
    [SignalHandler]
    public virtual void on_take_damage()
    {
        point_multiplier = Dm.round(Math.Max(point_multiplier - 0.3f, 1), 0.1f);
        change_points(-30, use_multiplier: false);
    }

    // tg: code/datums/components/style/style.dm:440
    [SignalHandler]
    public virtual void on_death(datum source = null, mob_living died = null, object gibbed = null)
    {
        var mob_parent = (mob)parent;
        if (died == parent)
        {
            change_points(-500, use_multiplier: false);
            return;
        }
        if (Dm.truthy(mob_parent.faction_check_atom(died)) || !ismining(died) || died.z != mob_parent.z || !Dm.@in(died, view(mob_parent.client?.view, get_turf(mob_parent))))
            return;

        if (ismegafauna(died))
            add_action(ACTION_MAJOR_KILL, 350);
        else if (died.maxHealth >= 75) //at least legions
            add_action(ACTION_KILL, 125);
        else if (died.maxHealth >= 30) //at least goliath children, dont count legion skulls
            add_action(ACTION_MINOR_KILL, 75);
    }
}
