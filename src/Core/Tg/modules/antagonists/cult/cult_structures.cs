// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/cult_structures.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the cult buildings' base (its cult team, its examine, its "_off" sprite when unsecured, the concealing spell's hide and
// reveal), the item dispensers (altar, archives, forge) with the radial menu they offer, the gateway and the cult turf overlay.
// The var block is generated.

// Cult buildings!
// tg: code/modules/antagonists/cult/cult_structures.dm:2
public partial class obj_structure_destructible_cult : obj_structure_destructible
{
    // tg: code/modules/antagonists/cult/cult_structures.dm:18
    public override object Destroy(float? force = null)
    {
        cult_team = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/cult/cult_structures.dm:22
    public override async DmTask on_craft_completion(DmList components = null, datum_crafting_recipe current_recipe = null, atom crafter = null)
    {
        await base.on_craft_completion(components, current_recipe, crafter);
        if (!ismob(crafter))
            return;
        mob_living builder = crafter as mob_living;
        datum_antagonist_cult cultist = builder?.mind?.has_antag_datum(typeof(datum_antagonist_cult), TRUE) as datum_antagonist_cult;
        cult_team = cultist?.get_team() as datum_team_cult;
    }

    /// Tries to find a cultist. If it succeeds, it also takes advantage of the moment to define the structure's cult team if it's not set yet.
    // tg: code/modules/antagonists/cult/cult_structures.dm:31
    public virtual object is_cultist_check(mob fool = null)
    {
        if (!Dm.truthy(IS_CULTIST(fool)))
            return FALSE;

        if (cult_team == null)
        {
            datum_antagonist_cult cultist = fool.mind?.has_antag_datum(typeof(datum_antagonist_cult), TRUE) as datum_antagonist_cult;
            cult_team = cultist?.get_team() as datum_team_cult;
        }

        return TRUE;
    }

    // tg: code/modules/antagonists/cult/cult_structures.dm:42
    public override object examine_status(mob user = null)
    {
        if (Dm.truthy(is_cultist_check(user)) || isobserver(user))
            return span_cult(I18n.T("It's at <b>[]%</b> stability.", round(Dm.num(atom_integrity) * 100 / Dm.num(max_integrity))));
        return base.examine_status(user);
    }

    // tg: code/modules/antagonists/cult/cult_structures.dm:47
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList ?? Dm.list();
        Dm.append(ref dot, span_notice(I18n.T("[] is [] the floor.", this, Dm.truthy(anchored) ? I18n.T("secured to") : I18n.T("unsecured from"))));
        if (Dm.truthy(is_cultist_check(user)) || isobserver(user))
        {
            if (Dm.truthy(cult_examine_tip))
                Dm.append(ref dot, span_cult(Dm.str(cult_examine_tip)));
            if (!(use_cooldown_duration <= world.time)) // COOLDOWN_FINISHED(src, use_cooldown_duration), as tg names it
                Dm.append(ref dot, span_cult_italic(I18n.T("The magic in [] is too weak, it will be ready to use again in <b>[]</b>.", this, DisplayTimeText(max(0, use_cooldown_duration - world.time))))); // COOLDOWN_TIMELEFT
        }
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_structures.dm:56
    public override async DmTask<object> set_anchored(object anchorvalue = null)
    {
        object dot = await base.set_anchored(anchorvalue);
        if (dot == null)
            return dot;
        update_appearance(UPDATE_ICON);
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_structures.dm:62
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = Dm.text("[][]", Dm.initial(this, (atom p) => p.icon_state), Dm.truthy(anchored) ? "" : "_off");
        return await base.update_icon_state(__extra);
    }

    /*
     * Proc for use with the concealing spell. Hides the building (makes it invisible).
     */
    // tg: code/modules/antagonists/cult/cult_structures.dm:69
    public virtual void conceal()
    {
        set_density(FALSE);
        visible_message(span_danger(I18n.T("[] fades away.", this)));
        SetInvisibility(INVISIBILITY_OBSERVER, id: type);
        alpha = 100;
        set_light_power(0);
        set_light_range(0);
        update_light();
    }

    /*
     * Proc for use with the concealing spell. Reveals the building (makes it visible).
     */
    // tg: code/modules/antagonists/cult/cult_structures.dm:81
    public virtual void reveal()
    {
        set_density(Dm.initial(this, (atom p) => p.density));
        RemoveInvisibility(type);
        visible_message(span_danger(I18n.T("[] suddenly appears!", this)));
        alpha = Dm.initial(this, (atom p) => p.alpha);
        set_light_range(Dm.initial(this, (atom p) => p.light_range));
        set_light_power(Dm.initial(this, (atom p) => p.light_power));
        update_light();
    }
}

// Cult buildings that dispense items to cultists.
// tg: code/modules/antagonists/cult/cult_structures.dm:91
public partial class obj_structure_destructible_cult_item_dispenser : obj_structure_destructible_cult
{
    // tg: code/modules/antagonists/cult/cult_structures.dm:97
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        setup_options();
        return dot;
    }

    // tg: code/modules/antagonists/cult/cult_structures.dm:101
    public override async DmTask<object> rust_heretic_act(object rust_strength = null)
    {
        visible_message(span_notice(I18n.T("[] crumbles to dust. In its midst, you spot \\a [].", this, Dm.initial(mansus_conversion_path, "name"))));
        turf turfy = get_turf(this);
        Dm.@new(mansus_conversion_path, turfy);
        await turfy.rust_heretic_act();
        return await base.rust_heretic_act(rust_strength);
    }

    // tg: code/modules/antagonists/cult/cult_structures.dm:108
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers, __extra);
        if (Dm.truthy(dot))
            return dot;
        if (!isliving(user) || !Dm.truthy(is_cultist_check(user)))
        {
            to_chat(user, span_warning(I18n.T("You're pretty sure you know exactly what this is used for and you can't seem to touch it.")));
            return null;
        }
        if (!Dm.truthy(anchored))
        {
            to_chat(user, span_cult_italic(I18n.T("You need to anchor [] to the floor first.", this)));
            return null;
        }
        if (!(use_cooldown <= world.time)) // COOLDOWN_FINISHED
        {
            to_chat(user, span_cult_italic(I18n.T("The magic in [] is too weak, it will be ready to use again in <b>[]</b>.", this, DisplayTimeText(Math.Max(0, use_cooldown - world.time)))));
            return null;
        }

        setup_options();

        var spawned_items = await get_items_to_spawn(user as mob_living) as DmList;
        if (!Dm.truthy(LAZYLEN(spawned_items)))
            return null;
        if (Dm.truthy(QDELETED(this)) || !Dm.truthy(anchored) || !Dm.truthy(await Adjacent(user)) || !Dm.truthy(check_menu(user)) || !(use_cooldown <= world.time))
            return null;

        use_cooldown = world.time + use_cooldown_duration; // COOLDOWN_START
        foreach (Type item_to_make in Dm.each<Type>(spawned_items))
        {
            var made_item = Dm.@new(item_to_make, get_turf(this)) as obj_item;
            ADD_TRAIT(made_item, TRAIT_CONTRABAND, INNATE_TRAIT);
            succcess_message(user as mob_living, made_item);
        }
        return null;
    }

    /*
     * Set up and populate our list of options.
     * Overridden by subtypes.
     *
     * The list of options is a associated list of format:
     *   item_name = list(
     *     preview = image(),
     *     output = list(paths),
     *   )
     */
    // tg: code/modules/antagonists/cult/cult_structures.dm:147
    public virtual void setup_options()
    {
    }

    /*
     * Extra options, currently used for items unlocked after sacrificing a heretic.
     *
     * The list of options is a associated list of format:
     *   item_name = list(
     *     preview = image(),
     *     output = list(paths),
     *   )
     */
    // tg: code/modules/antagonists/cult/cult_structures.dm:159
    public virtual object extra_options()
    {
        return null;
    }

    /// Builds one entry of the options list (preview, items it makes, radial description).
    protected static DmList dispenser_option(object preview, DmList output, string radial_desc)
    {
        return Dm.list(Dm.kv(PREVIEW_IMAGE, preview), Dm.kv(OUTPUT_ITEMS, output), Dm.kv(RADIAL_DESC, radial_desc));
    }

    /// The altar, forge and archives share the static option list and the unlocked extra item: tg's `options = items; options += extra_item`.
    protected void set_options(DmList items, object extra_item)
    {
        options = items;
        if (extra_item is DmList extra)
        {
            // list + list makes a new list; the static list stays as it was
            DmList merged = Dm.list();
            foreach (object key in Dm.each<object>(items))
                merged[key] = items[key];
            foreach (object key in Dm.each<object>(extra))
                merged[key] = extra[key];
            options = merged;
        }
    }

    /*
     * Get all items that this cult building will spawn when interacted with.
     * Opens a radial menu for the user and shows them the list of options, which they can choose from.
     *
     * Return a list: A list of typepaths to items that this building will spawn, chosen by the user.
     */
    // tg: code/modules/antagonists/cult/cult_structures.dm:168
    public virtual async DmTask<object> get_items_to_spawn(mob_living user = null)
    {
        if (!Dm.truthy(LAZYLEN(options)))
            throw Dm.CRASH(Dm.text("[] did not set any options via setup_options!", GetType()), "code/modules/antagonists/cult/cult_structures.dm", 169);

        DmList choices = Dm.list();
        foreach (object item in Dm.each<object>(options))
        {
            var cultitem = Dm.@new<datum_radial_menu_choice>();
            cultitem.name = Dm.str(item);
            cultitem.info = span_cult_italic(Dm.str((options[item] as DmList)[RADIAL_DESC]));
            cultitem.image = (options[item] as DmList)[PREVIEW_IMAGE];
            cultitem.tooltip_theme = "cult";
            choices[item] = cultitem;
        }

        object picked_choice = await show_radial_menu(
            user,
            this,
            choices,
            custom_check: Dm.@new<datum_callback>(this, nameof(check_menu), user),
            require_near: TRUE,
            tooltips: TRUE);

        if (!Dm.truthy(picked_choice))
            return null;

        return (options[picked_choice] as DmList)[OUTPUT_ITEMS];
    }

    /*
     * Gives feedback to [user] after creating a [spawned_item].
     * Override for unique feedback messages on item spawn.
     */
    // tg: code/modules/antagonists/cult/cult_structures.dm:199
    public virtual void succcess_message(mob_living user = null, obj_item spawned_item = null)
    {
        to_chat(user, span_cult_italic(I18n.T("[] produces a [].", this, spawned_item.name)));
    }

    /*
     * Simple proc intended for use in callbacks to determine if [user] can continue to use a radial menu.
     *
     * Returns TRUE if the user is a living mob that is a cultist and is not incapacitated.
     */
    // tg: code/modules/antagonists/cult/cult_structures.dm:207
    public virtual object check_menu(mob user = null)
    {
        return isliving(user) && Dm.truthy(is_cultist_check(user)) && !Dm.truthy(user.incapacitated) ? TRUE : FALSE;
    }
}

// Spooky looking door used in gateways. Or something.
// tg: code/modules/antagonists/cult/cult_structures.dm:211
public partial class obj_effect_gateway : obj_effect
{
    // tg: code/modules/antagonists/cult/cult_structures.dm:219
    public override async DmTask<object> singularity_act()
    {
        return null;
    }

    // tg: code/modules/antagonists/cult/cult_structures.dm:222
    public override async DmTask<object> singularity_pull(atom singularity = null, object current_size = null)
    {
        return null;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/cult/cult_structure_*.dm  the dispensers' static option lists
    internal DmList cult_altar_items;
    internal DmList cult_archive_items;
    internal DmList cult_forge_items;
}

/// Some defines for items the cult altar can create.
// Cult altar. Gives out consumable items.
// tg: code/modules/antagonists/cult/cult_structure_altar.dm:8
public partial class obj_structure_destructible_cult_item_dispenser_altar : obj_structure_destructible_cult_item_dispenser
{
    private const string ELDRITCH_WHETSTONE = "Eldritch Whetstone";
    private const string CONSTRUCT_SHELL = "Construct Shell";
    private const string UNHOLY_WATER = "Flask of Unholy Water";
    private const string PROTEON_ORB = "Portal Summoning Orb";

    // tg: code/modules/antagonists/cult/cult_structure_altar.dm:17
    public override void setup_options()
    {
        DmList altar_items = TgState.Current.cult_altar_items ??= Dm.list(
            Dm.kv(ELDRITCH_WHETSTONE, dispenser_option(
                Dm.image(Dm.resource("icons/obj/antags/cult/items.dmi"), icon_state: "cult_sharpener"),
                Dm.list(typeof(obj_item_sharpener_cult)),
                I18n.T("Provides \\a [] usable to increase the damage of swords and daggers. One use only.", Dm.initial(typeof(obj_item_sharpener_cult), "name")))),
            Dm.kv(CONSTRUCT_SHELL, dispenser_option(
                Dm.image(Dm.resource("icons/mob/shells.dmi"), icon_state: "construct_cult"),
                Dm.list(typeof(obj_structure_constructshell)),
                I18n.T("Produces \\a [], which - once supplied a shade via a soulstone - will birth a construct. Constructs bring strength, agility, or utility to your team.", Dm.initial(typeof(obj_structure_constructshell), "name")))),
            Dm.kv(UNHOLY_WATER, dispenser_option(
                Dm.image(Dm.resource("icons/obj/drinks/bottles.dmi"), icon_state: "unholyflask"),
                Dm.list(typeof(obj_item_reagent_containers_cup_beaker_unholywater)),
                I18n.T("Provides \\a [], which can be sipped to heal all damage types, including blood loss. Also acts as a coagulant and mild stimulant (providing token resistance to stuns and stamina damage).", Dm.initial(typeof(obj_item_reagent_containers_cup_beaker_unholywater), "name")))));

        set_options(altar_items, extra_options());
    }

    // tg: code/modules/antagonists/cult/cult_structure_altar.dm:45
    public override object extra_options()
    {
        if (!Dm.truthy(cult_team?.unlocked_heretic_items[PROTEON_ORB_UNLOCKED]))
            return null;
        return Dm.list(Dm.kv(PROTEON_ORB, dispenser_option(
            Dm.image(Dm.resource("icons/obj/antags/cult/items.dmi"), icon_state: "summoning_orb"),
            Dm.list(typeof(obj_item_proteon_orb)),
            I18n.T("Provides \\a [] which can be used to create a portal, releasing minor constructs into the station.", Dm.initial(typeof(obj_item_proteon_orb), "name")))));
    }

    // tg: code/modules/antagonists/cult/cult_structure_altar.dm:55
    public override void succcess_message(mob_living user = null, obj_item spawned_item = null)
    {
        to_chat(user, span_cult_italic(I18n.T("You kneel before [] and your faith is rewarded with []!", this, spawned_item)));
    }
}

// Cult archives. Gives out utility items.
// tg: code/modules/antagonists/cult/cult_structure_archives.dm:8
public partial class obj_structure_destructible_cult_item_dispenser_archives : obj_structure_destructible_cult_item_dispenser
{
    private const string CULT_BLINDFOLD = "Zealot's Blindfold";
    private const string CURSE_ORB = "Shuttle Curse";
    private const string VEIL_WALKER = "Veil Walker";
    private const string CRIMSON_MEDALLION = "Crimson Medallion";

    // tg: code/modules/antagonists/cult/cult_structure_archives.dm:19
    public override void setup_options()
    {
        DmList archive_items = TgState.Current.cult_archive_items ??= Dm.list(
            Dm.kv(CULT_BLINDFOLD, dispenser_option(
                Dm.image(Dm.resource("icons/obj/clothing/glasses.dmi"), icon_state: "blindfold"),
                Dm.list(typeof(obj_item_clothing_glasses_hud_health_night_cultblind)),
                I18n.T("Creates \\a [], a special blindfold which does not blind cultists. Additionally, it reports the health of friends and foes alike, offers night vision, and even protects from bright lights.", Dm.initial(typeof(obj_item_clothing_glasses_hud_health_night_cultblind), "name")))),
            Dm.kv(CURSE_ORB, dispenser_option(
                Dm.image(Dm.resource("icons/obj/antags/cult/items.dmi"), icon_state: "shuttlecurse"),
                Dm.list(typeof(obj_item_shuttle_curse)),
                I18n.T("Produces a delicate [] which can be shattered to curse the shuttle if it has been called, delaying its arrival by some time. Only [] can be used.", Dm.initial(typeof(obj_item_shuttle_curse), "name"), MAX_SHUTTLE_CURSES))),
            Dm.kv(VEIL_WALKER, dispenser_option(
                Dm.image(Dm.resource("icons/obj/antags/cult/items.dmi"), icon_state: "shifter"),
                Dm.list(typeof(obj_item_cult_shift)),
                I18n.T("Creates \\a [], a small wand that teleports the user - and anyone the user is dragging - forward some distance.  Has [] uses.", Dm.initial(typeof(obj_item_cult_shift), "name"), Dm.initial(typeof(obj_item_cult_shift), "uses")))));

        set_options(archive_items, extra_options());
    }

    // tg: code/modules/antagonists/cult/cult_structure_archives.dm:47
    public override object extra_options()
    {
        if (!Dm.truthy(cult_team?.unlocked_heretic_items[CRIMSON_MEDALLION_UNLOCKED]))
            return null;
        return Dm.list(Dm.kv(CRIMSON_MEDALLION, dispenser_option(
            Dm.image(Dm.resource("icons/obj/clothing/neck.dmi"), icon_state: "crimson_medallion"),
            Dm.list(typeof(obj_item_clothing_neck_heretic_focus_crimson_medallion)),
            I18n.T("Creates a [], a powerful artifact that provides passive healing and the ability to prepare an additional spell. It can also be squished in hand, consuming it for a powerful healing effect.", Dm.initial(typeof(obj_item_clothing_neck_heretic_focus_crimson_medallion), "name")))));
    }

    // tg: code/modules/antagonists/cult/cult_structure_archives.dm:58
    public override void succcess_message(mob_living user = null, obj_item spawned_item = null)
    {
        to_chat(user, span_cult_italic(I18n.T("You summon [] from []!", spawned_item, this)));
    }
}

// Cult forge. Gives out combat weapons.
// tg: code/modules/antagonists/cult/cult_structure_forge.dm:7
public partial class obj_structure_destructible_cult_item_dispenser_forge : obj_structure_destructible_cult_item_dispenser
{
    private const string NARSIE_ARMOR = "Nar'Sien Hardened Armor";
    private const string ELDRITCH_SWORD = "Eldritch Longsword";
    private const string CURSED_BLADE = "Cursed Ritual Blade";

    // tg: code/modules/antagonists/cult/cult_structure_forge.dm:18
    public override void setup_options()
    {
        DmList forge_items = TgState.Current.cult_forge_items ??= Dm.list(
            Dm.kv(NARSIE_ARMOR, dispenser_option(
                Dm.image(Dm.resource("icons/obj/clothing/suits/armor.dmi"), icon_state: "cult_armor"),
                Dm.list(typeof(obj_item_clothing_suit_hooded_cultrobes_hardened)),
                I18n.T("Smiths a set of [], a robust suit of armor that can withstand space.", Dm.initial(typeof(obj_item_clothing_suit_hooded_cultrobes_hardened), "name")))),
            Dm.kv(ELDRITCH_SWORD, dispenser_option(
                Dm.image(Dm.resource("icons/obj/weapons/sword.dmi"), icon_state: "cultblade"),
                Dm.list(typeof(obj_item_melee_cultblade)),
                I18n.T("Smiths \\a [], a powerful blade that can cleave through the toughest of armor.", Dm.initial(typeof(obj_item_melee_cultblade), "name")))));

        set_options(forge_items, extra_options());
    }

    // tg: code/modules/antagonists/cult/cult_structure_forge.dm:38
    public override object extra_options()
    {
        if (!Dm.truthy(cult_team?.unlocked_heretic_items[CURSED_BLADE_UNLOCKED]))
            return null;
        return Dm.list(Dm.kv(CURSED_BLADE, dispenser_option(
            Dm.image(Dm.resource("icons/obj/weapons/khopesh.dmi"), icon_state: "cursed_blade"),
            Dm.list(typeof(obj_item_melee_sickly_blade_cursed)),
            I18n.T("Smiths a [], an upgraded dagger that can be broken for an emergency teleport.", Dm.initial(typeof(obj_item_melee_sickly_blade_cursed), "name")))));
    }

    // tg: code/modules/antagonists/cult/cult_structure_forge.dm:49
    public override void succcess_message(mob_living user = null, obj_item spawned_item = null)
    {
        to_chat(user, span_cult_italic(I18n.T("You work [] as dark knowledge guides your hands, creating []!", this, spawned_item)));
    }
}

//an "overlay" used by cult walls and floors to appear normal to mesons.
// tg: code/modules/antagonists/cult/cult_turf_overlay.dm:2
public partial class obj_effect_cult_turf : obj_effect
{
    // tg: code/modules/antagonists/cult/cult_turf_overlay.dm:11
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        if (linked != null)
            return await linked.examine(user);
        return Dm.list();
    }

    // tg: code/modules/antagonists/cult/cult_turf_overlay.dm:16
    public override async DmTask<object> singularity_act()
    {
        return null;
    }

    // tg: code/modules/antagonists/cult/cult_turf_overlay.dm:19
    public override async DmTask<object> singularity_pull(atom singularity = null, object current_size = null)
    {
        return null;
    }

    // tg: code/modules/antagonists/cult/cult_turf_overlay.dm:22
    public override object Destroy(float? force = null)
    {
        if (linked != null)
            linked = null;
        return base.Destroy(force);
    }
}
