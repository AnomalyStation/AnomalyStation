// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/turtle/turtle.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using System;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_turtle_turtle;

namespace Anomaly.Core.Tg;

// The whole file: the flora turtle. Fed plant nutrients, it grows a tree on its back over time; the nutrient it got most
// decides the tree (a plant healer, a pest killer or a plant mutator) and the tree's ability (turtle_ability.cs).

// tg: code/modules/mob/living/basic/turtle/turtle.dm:8
public partial class mob_living_basic_turtle : mob_living_basic
{
    private const string PATH_PEST_KILLER = "path_pest_killer";
    private const string PATH_PLANT_HEALER = "path_plant_healer";
    private const string PATH_PLANT_MUTATOR = "path_plant_mutator";
    private const float REQUIRED_TREE_GROWTH = 250;
    private const float UPPER_BOUND_VOLUME = 50;
    private const float LOWER_BOUND_VOLUME = 10;

    ///what nutrients leads to each evolution path
    // tg: code/modules/mob/living/basic/turtle/turtle.dm:37
    private static DmList path_requirements => TgState.Current.mob_living_basic_turtle__path_requirements ??= Dm.list(
        //plant healers
        Dm.kv(typeof(datum_reagent_plantnutriment_eznutriment), PATH_PLANT_HEALER),
        Dm.kv(typeof(datum_reagent_plantnutriment_robustharvestnutriment), PATH_PLANT_HEALER),
        Dm.kv(typeof(datum_reagent_plantnutriment_endurogrow), PATH_PLANT_HEALER),
        //plant mutators
        Dm.kv(typeof(datum_reagent_plantnutriment_left4zednutriment), PATH_PLANT_MUTATOR),
        Dm.kv(typeof(datum_reagent_uranium), PATH_PLANT_MUTATOR),
        //pest killers
        Dm.kv(typeof(datum_reagent_toxin_pestkiller), PATH_PEST_KILLER));

    ///seeds our stomach cannot process into fruit, we will spit these seeds out after a short time instead
    // tg: code/modules/mob/living/basic/turtle/turtle.dm:53
    private static DmList indigestible_seeds => TgState.Current.mob_living_basic_turtle__indigestible_seeds ??= typecacheof(Dm.list(typeof(obj_item_seeds_random))) as DmList;

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:56
    private static DmList headbutt_targets => TgState.Current.mob_living_basic_turtle__headbutt_targets ??= Dm.list(typeof(mob_living_carbon_human));

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:59
    private static DmList flora_to_smell => TgState.Current.mob_living_basic_turtle__flora_to_smell ??= Dm.list(typeof(obj_machinery_hydroponics), typeof(obj_item_kirbyplants));

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:76
    private static DmList eatable_food => TgState.Current.mob_living_basic_turtle__eatable_food ??= Dm.list(typeof(obj_item_seeds));

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:155
    private static DmList evolution_gains => TgState.Current.mob_living_basic_turtle__evolution_gains ??= Dm.list(
        Dm.kv(PATH_PLANT_HEALER, Dm.list(
            Dm.kv("tree_appearance", "healer_tree"),
            Dm.kv("tree_ability", typeof(datum_action_cooldown_mob_cooldown_turtle_tree_healer)))),
        Dm.kv(PATH_PEST_KILLER, Dm.list(
            Dm.kv("tree_appearance", "killer_tree"),
            Dm.kv("tree_ability", typeof(datum_action_cooldown_mob_cooldown_turtle_tree_killer)))),
        Dm.kv(PATH_PLANT_MUTATOR, Dm.list(
            Dm.kv("tree_appearance", "mutator_tree"),
            Dm.kv("tree_ability", typeof(datum_action_cooldown_mob_cooldown_turtle_tree_mutator)))));

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:65
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        desc = (string)pick(
            I18n.T(Tx.likely_dog),
            I18n.T(Tx.praise_the_dog),
            I18n.T(Tx.dog_ahead),
            I18n.T(Tx.could_this_be_a_dog));

        add_traits(Dm.list(TRAIT_NODROWN, TRAIT_SWIMMER), INNATE_TRAIT);
        datum_ai_controller controller = ai_controller as datum_ai_controller;
        controller.set_blackboard_key(BB_BASIC_FOODS, typecacheof(eatable_food));
        controller.set_blackboard_key(BB_TURTLE_HEADBUTT_TYPES, typecacheof(headbutt_targets));
        controller.set_blackboard_key(BB_TURTLE_FLORA_TYPES, typecacheof(flora_to_smell));
        Waiting.NoSleep(AddElement(typeof(datum_element_basic_eating), null, null, null, null, null, null, eatable_food));
        Waiting.NoSleep(AddComponent(typeof(datum_component_happiness)));
        RegisterSignal(this, COMSIG_MOB_PRE_EAT, nameof(pre_eat_food));
        RegisterSignal(this, COMSIG_MOB_ATE, nameof(post_eat));
        update_appearance();
        create_reagents(150, REAGENT_HOLDER_ALIVE);
        add_verb(this, typeof(mob_living).GetMethod(nameof(toggle_resting)));
        START_PROCESSING(SSprocessing, this);
        return dot;
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:89
    public override async DmTask setDir(object newdir = null)
    {
        // the sprite faces west; it is mirrored when the turtle turns to the other side
        if (Dm.truthy(Dm.bitand(REVERSE_DIR(last_direction), newdir)))
        {
            transform = Dm.matrix(transform).Scale(-1, 1);
            last_direction = Dm.num(REVERSE_DIR(last_direction));
        }
        await base.setDir(newdir);
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:95
    public virtual object retrieve_destined_path()
    {
        float current_max_growth = 0;
        object destined_path = null;
        foreach (object evolution_path in Dm.each<object>(path_growth_progress))
        {
            if (Dm.num(path_growth_progress[evolution_path]) > current_max_growth)
            {
                destined_path = evolution_path;
                current_max_growth = Dm.num(path_growth_progress[evolution_path]);
            }
        }
        if (destined_path == null)
            destined_path = PATH_PLANT_HEALER;
        return destined_path;
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:106
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (HAS_TRAIT(this, TRAIT_STASIS))
            return null;
        datum_reagents holder = reagents as datum_reagents;
        if (holder == null || !Dm.truthy(Dm.length(holder.reagent_list))) //if we have no reagents, default to our highest destined path
        {
            set_plant_growth(retrieve_destined_path(), 0.5f);
            return null;
        }

        foreach (datum_reagent existing_reagent in Dm.each<datum_reagent>(holder.reagent_list))
        {
            object evolution_path = path_requirements[existing_reagent.type];

            float volume = Dm.num(existing_reagent.volume);
            if (volume >= UPPER_BOUND_VOLUME)
                set_plant_growth(evolution_path, 3);
            else if (volume >= LOWER_BOUND_VOLUME)
                set_plant_growth(evolution_path, 2);
            else if (volume >= 1)
                set_plant_growth(evolution_path, 1);

            Waiting.NoSleep(holder.remove_reagent(existing_reagent.type, 0.5f));
        }
        return null;
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:126
    public virtual void set_plant_growth(object evolution_path = null, float amount = 0)
    {
        path_growth_progress[evolution_path] = Dm.num(path_growth_progress[evolution_path]) + amount;
        if (Dm.num(path_growth_progress[evolution_path]) >= REQUIRED_TREE_GROWTH)
            evolve_turtle(evolution_path);
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:131
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);

        if (stat == DEAD)
        {
            Dm.append(ref dot, span_notice(I18n.T(Tx.its_tree_seems_to_be_all_withered)));
            return dot;
        }

        object destined_path = retrieve_destined_path();
        float current_max_growth = Dm.num(path_growth_progress[destined_path]);

        string properties = destined_path switch
        {
            PATH_PEST_KILLER => I18n.T(Tx.pest_killing),
            PATH_PLANT_HEALER => I18n.T(Tx.plant_healing),
            PATH_PLANT_MUTATOR => I18n.T(Tx.plant_mutating),
            _ => "",
        };

        Dm.append(ref dot, span_notice(I18n.T(Tx.its_tree_seems_to_be_exuding_properties, properties,
            current_max_growth >= REQUIRED_TREE_GROWTH ? I18n.T(Tx.seems_to_be_fully_grown) : I18n.T(Tx.is_yet_to_develop))));
        return dot;
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:154
    public virtual void evolve_turtle(object evolution_path = null)
    {
        DmList gains = evolution_gains[evolution_path] as DmList;
        string tree_icon_state = gains["tree_appearance"] as string;
        grown_tree = mutable_appearance(icon: Dm.resource("icons/mob/simple/turtle_trees.dmi"), icon_state: tree_icon_state) as mutable_appearance;

        Type new_ability_path = gains["tree_ability"] as Type;
        developed_path = evolution_path;
        datum_action_cooldown tree_ability = Dm.@new(new_ability_path, this) as datum_action_cooldown;
        if (tree_ability != null)
            Waiting.NoSleep(tree_ability.Grant(this));
        (ai_controller as datum_ai_controller)?.set_blackboard_key(BB_GENERIC_ACTION, tree_ability);
        STOP_PROCESSING(SSprocessing, this);
        update_appearance();
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:181
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        if (stat == DEAD)
            return dot;
        icon_state = Dm.truthy(resting) ? Dm.text("[]_resting", base_icon_state) : Dm.str(base_icon_state);
        return dot;
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:187
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        DmList dot = await base.update_overlays(__extra) as DmList;
        if (stat == DEAD)
        {
            mutable_appearance dead_overlay = mutable_appearance(icon: Dm.resource("icons/mob/simple/pets.dmi"), icon_state: Dm.truthy(developed_path) ? "dead_tree" : "growing_tree") as mutable_appearance;
            dead_overlay.pixel_z = -2;
            Dm.append(ref dot, dead_overlay);
            return dot;
        }
        float pixel_offset = Dm.truthy(resting) ? -2 : 2;
        mutable_appearance living_tree = grown_tree ?? mutable_appearance(icon: icon, icon_state: "growing_tree") as mutable_appearance;
        living_tree.pixel_z = pixel_offset;
        Dm.append(ref dot, living_tree);
        return dot;
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:199
    public override void update_resting()
    {
        base.update_resting();
        if (stat == DEAD)
            return;
        update_appearance();
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:205
    public override async DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (tool is not obj_item_reagent_containers)
            return NONE;

        datum_reagents tool_reagents = tool.reagents as datum_reagents;
        if (tool_reagents == null)
        {
            balloon_alert(user, I18n.T(Tx.empty));
            return ITEM_INTERACT_SUCCESS;
        }

        if (stat == DEAD)
        {
            balloon_alert(user, I18n.T(Tx.its_dead));
            return ITEM_INTERACT_SUCCESS;
        }

        bool should_transfer = false;
        foreach (object reagent in Dm.each<object>(path_requirements))
        {
            if (Dm.truthy(tool_reagents.has_reagent(reagent)))
            {
                should_transfer = true;
                break;
            }
        }

        if (!should_transfer)
        {
            balloon_alert(user, I18n.T(Tx.refuses_to_drink));
            return ITEM_INTERACT_SUCCESS;
        }

        if (!Dm.truthy(await do_after(user, 1.5f * SECONDS, target: this)))
            return ITEM_INTERACT_SUCCESS;

        await tool_reagents.trans_to(reagents, 5);
        balloon_alert(user, I18n.T(Tx.drinks_happily));
        playsound(this, Dm.resource("sound/items/drink.ogg"), 25, TRUE);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:235
    [SignalHandler]
    public virtual object pre_eat_food(datum source = null, object potential_food = null)
    {
        if (potential_food is not obj_item_seeds seed)
            return NONE;

        return ispath(seed.product, typeof(obj_item_food_grown)) ? NONE : COMSIG_MOB_CANCEL_EAT;
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:243
    [SignalHandler]
    public virtual object post_eat(datum source = null, object potential_food = null)
    {
        obj_item_seeds seed = potential_food as obj_item_seeds;
        if (Dm.truthy(is_type_in_typecache(seed, indigestible_seeds)))
        {
            Waiting.NoSleep(seed.forceMove(this));
            _addtimer(Dm.@new<datum_callback>(this, nameof(process_food), seed), 20 * SECONDS, file: "code/modules/mob/living/basic/turtle/turtle.dm", line: 247);
            return COMSIG_MOB_TERMINATE_EAT;
        }

        _addtimer(Dm.@new<datum_callback>(this, nameof(process_food), seed?.product), 30 * SECONDS, file: "code/modules/mob/living/basic/turtle/turtle.dm", line: 250);
        return NONE;
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:253
    public virtual void process_food(object potential_food = null)
    {
        if (QDELETED(this) || IS_UNCONSCIOUS_OR_CRIT(this))
            return;

        if (potential_food is Type food_path)
            Dm.@new(food_path, drop_location());
        else if (potential_food != null && Dm.@in(potential_food, contents))
        {
            atom_movable movable_food = potential_food as atom_movable;
            Waiting.NoSleep(movable_food.forceMove(drop_location() as atom));
        }

        balloon_alert_to_viewers(I18n.T(Tx.spits_out_some_food));
    }

    // tg: code/modules/mob/living/basic/turtle/turtle.dm:266
    public override async DmTask<object> death(object gibbed = null, params object[] __extra)
    {
        object dot = await base.death(gibbed, __extra);
        STOP_PROCESSING(SSprocessing, this);
        return dot;
    }
}

// rules 10.6: the static vars above, made on first use
public sealed partial class TgState
{
    internal DmList mob_living_basic_turtle__path_requirements;
    internal DmList mob_living_basic_turtle__indigestible_seeds;
    internal DmList mob_living_basic_turtle__headbutt_targets;
    internal DmList mob_living_basic_turtle__flora_to_smell;
    internal DmList mob_living_basic_turtle__eatable_food;
    internal DmList mob_living_basic_turtle__evolution_gains;
}
