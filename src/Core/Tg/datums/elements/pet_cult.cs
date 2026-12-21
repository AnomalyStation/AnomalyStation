// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/pet_cult.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file. The var block is generated.

/// A pet the cult can sacrifice-convert into a terrifying beast that serves it.
// tg: code/datums/elements/pet_cult.dm:4
public partial class datum_element_cultist_pet : datum_element
{
    private const int PET_CULT_ATTACK_UPPER = 15;
    private const int PET_CULT_HEALTH = 50;

    // tg: code/datums/elements/pet_cult.dm:12
    [DmParams("target", "pet_cult_icon", "pet_cult_icon_state")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);

        if (!isliving(target))
            return ELEMENT_INCOMPATIBLE;

        pet_cult_icon = Dm.arg(__extra, 0) ?? Dm.resource("icons/mob/simple/pets.dmi");
        pet_cult_icon_state = Dm.arg(__extra, 1);

        RegisterSignal(target, COMSIG_LIVING_CULT_SACRIFICED, nameof(become_cultist));
        RegisterSignal(target, COMSIG_MOB_CLIENT_LOGIN, nameof(on_login));
        RegisterSignal(target, COMSIG_ATOM_UPDATE_ICON_STATE, nameof(on_icon_state_updated));
        RegisterSignal(target, COMSIG_ATOM_UPDATE_OVERLAYS, nameof(on_overlays_updated));
        return dot;
    }

    // tg: code/datums/elements/pet_cult.dm:28
    public override object Detach(datum source = null, params object[] __extra)
    {
        object dot = base.Detach(source, __extra);
        UnregisterSignal(source, Dm.list(
            COMSIG_MOB_LOGIN,
            COMSIG_LIVING_CULT_SACRIFICED,
            COMSIG_ATOM_UPDATE_ICON_STATE,
            COMSIG_ATOM_UPDATE_OVERLAYS));
        return dot;
    }

    // tg: code/datums/elements/pet_cult.dm:37
    public virtual void on_overlays_updated(mob_living_basic source = null, DmList overlays = null)
    {
        if (source.mind == null && Dm.truthy(source.has_faction(FACTION_CULT))) //cult indicator we show for non sentient pets
        {
            var cult_indicator = Dm.image(Dm.resource("icons/mob/simple/pets.dmi"), icon_state: "pet_cult_indicator");
            cult_indicator.layer = ABOVE_GAME_PLANE;
            Dm.append(ref overlays, cult_indicator);
        }
    }

    // tg: code/datums/elements/pet_cult.dm:44
    public virtual void on_icon_state_updated(mob_living_basic source = null)
    {
        if (Dm.truthy(pet_cult_icon_state) && Dm.truthy(source.has_faction(FACTION_CULT)))
        {
            source.icon_state = Dm.str(pet_cult_icon_state);
            source.icon_living = Dm.str(pet_cult_icon_state);
        }
    }

    ///turn into terrifying beasts
    // tg: code/datums/elements/pet_cult.dm:52
    public virtual object become_cultist(mob_living_basic source = null, DmList invokers = null, datum_team team = null)
    {
        if (Dm.eq(source.stat, DEAD))
            return null;

        if (Dm.truthy(source.has_faction(FACTION_CULT)))
            return STOP_SACRIFICE;

        if (source.mind != null)
            Waiting.NoSleep(source.mind.add_antag_datum(typeof(datum_antagonist_cult), team));
        qdel(source.GetComponent(typeof(datum_component_obeys_commands))); //if we obey commands previously, forget about them
        source.melee_damage_lower = System.Math.Max(PET_CULT_ATTACK_UPPER - 5, Dm.initial(source.GetType(), (mob_living_basic p) => p.melee_damage_lower));
        source.melee_damage_upper = System.Math.Max(PET_CULT_ATTACK_UPPER, Dm.initial(source.GetType(), (mob_living_basic p) => p.melee_damage_upper));
        source.maxHealth = System.Math.Max(PET_CULT_HEALTH, Dm.initial(source.GetType(), (mob_living_basic p) => p.maxHealth));
        Waiting.NoSleep(source.fully_heal());

        source.set_faction(Dm.list(FACTION_CULT)); //we only serve the cult

        if (pet_cult_icon_state == null)
            Waiting.NoSleep(source.add_atom_colour(RUNE_COLOR_MEDIUMRED, FIXED_COLOUR_PRIORITY));

        var cult_appetite = TgState.Current.datum_element_cultist_pet__become_cultist__cult_appetite ??= Dm.list(
            typeof(obj_item_organ),
            typeof(obj_effect_decal_cleanable_blood));

        var death_loot = TgState.Current.datum_element_cultist_pet__become_cultist__death_loot ??= Dm.list(
            typeof(obj_effect_gibspawner_generic),
            typeof(obj_item_soulstone));

        Waiting.NoSleep(source.AddElement(typeof(datum_element_basic_eating), 15, null, null, null, null, null, cult_appetite));
        Waiting.NoSleep(source.AddElement(typeof(datum_element_death_drops), death_loot));

        source.basic_mob_flags = Dm.num(Dm.bitand(source.basic_mob_flags, DEL_ON_DEATH));
        qdel(source.ai_controller);
        var controller = Dm.@new<datum_ai_controller_basic_controller_pet_cult>(source);
        source.ai_controller = controller;
        var rune_ability = Dm.@new<datum_action_cooldown_spell_conjure_revive_rune>(source);
        Waiting.NoSleep(rune_ability.Grant(source));
        controller.set_blackboard_key(BB_RUNE_ABILITY, rune_ability);
        controller.set_blackboard_key(BB_CULT_TEAM, team);

        var new_pet_commands = TgState.Current.datum_element_cultist_pet__become_cultist__new_pet_commands ??= Dm.list(
            typeof(datum_pet_command_move),
            typeof(datum_pet_command_attack),
            typeof(datum_pet_command_follow),
            typeof(datum_pet_command_free),
            typeof(datum_pet_command_idle),
            typeof(datum_pet_command_untargeted_ability_draw_rune));
        Waiting.NoSleep(source.AddComponent(typeof(datum_component_obeys_commands), new_pet_commands));
        RegisterSignal(source, COMSIG_HOSTILE_PRE_ATTACKINGTARGET, nameof(activate_rune));
        source.update_appearance();
        return STOP_SACRIFICE;
    }

    // tg: code/datums/elements/pet_cult.dm:99
    public virtual object activate_rune(datum source = null, atom target = null)
    {
        if (target is not obj_effect_rune_raise_dead) //we can only revive people...
            return NONE;

        Waiting.Detach(target.attack_hand(source as mob));
        return COMPONENT_CANCEL_ATTACK_CHAIN;
    }

    // tg: code/datums/elements/pet_cult.dm:107
    public virtual void on_login(mob_living source = null)
    {
        if (!Dm.truthy(source.has_faction(FACTION_CULT)))
            return;
        var cult_team = (source.ai_controller as datum_ai_controller)?.blackboard[BB_CULT_TEAM] as datum_team;
        if (cult_team == null)
            return;
        Waiting.NoSleep(source.mind.add_antag_datum(typeof(datum_antagonist_cult), cult_team));
        source.update_appearance(UPDATE_OVERLAYS);
    }
}

public sealed partial class TgState
{
    // tg: code/datums/elements/pet_cult.dm:70-87  the three var/static lists of become_cultist
    internal DmList datum_element_cultist_pet__become_cultist__cult_appetite;
    internal DmList datum_element_cultist_pet__become_cultist__death_loot;
    internal DmList datum_element_cultist_pet__become_cultist__new_pet_commands;
}
