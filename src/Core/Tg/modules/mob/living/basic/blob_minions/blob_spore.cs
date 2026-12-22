// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/blob_minions/blob_spore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:31
public partial class mob_living_basic_blob_minion_spore : mob_living_basic_blob_minion
{
    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:33
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_simple_flying)));
        Waiting.NoSleep(AddElement(typeof(datum_element_swabable), CELL_LINE_TABLE_BLOBSPORE, CELL_VIRUS_TABLE_GENERIC_MOB, 1, 5));
        ADD_TRAIT(this, TRAIT_VENTCRAWLER_ALWAYS, INNATE_TRAIT);
        return dot;
    }

    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:39
    public override async DmTask<object> death(object gibbed = null, params object[] __extra) => await base.death(gibbed, __extra);
    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:42
    public override void on_factory_destroyed() => Waiting.Detach(death());

    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:45
    public override async DmTask<object> melee_attack(atom target = null, DmList modifiers = null, float? ignore_cooldown = null)
    {
        object dot = await base.melee_attack(target, modifiers, ignore_cooldown);
        if (target is mob_living_carbon_human human && human.stat == DEAD)
            await zombify(human);
        return dot;
    }

    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:52
    public virtual async DmTask zombify(mob_living_carbon_human target)
    {
        visible_message(span_warning(I18n.T("The corpse of [] suddenly rises!", target.name)));
        var zombie = await change_mob_type(zombie_type, loc as atom, Dm.initial(zombie_type, (mob m) => m.name)) as mob_living_basic_blob_minion_zombie;
        zombie.pass_flags = Dm.num(Dm.bitor(zombie.pass_flags, PASSBLOB));
        zombie.add_faction(get_faction());
        zombie.add_ally(allies?.Copy());
        zombie.set_name();
        await zombie.consume_corpse(target);
        if (Dm.truthy(_listen_lookup?[COMSIG_BLOB_ZOMBIFIED]))
            _SendSignal(COMSIG_BLOB_ZOMBIFIED, Dm.list(this, zombie));
        qdel(this);
    }
}

// tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:68
public partial class mob_living_basic_blob_minion_spore_minion : mob_living_basic_blob_minion_spore
{
    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:70
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        RegisterSignal(this, COMSIG_MOVABLE_Z_CHANGED, nameof(on_z_changed));
        return dot;
    }

    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:75
    [SignalHandler]
    public void on_z_changed()
    {
        if (z_turf != null && !Dm.truthy(is_valid_z_level(get_turf(this) as turf, z_turf)))
            Waiting.Detach(death());
    }

    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:83
    public override void link_to_factory(obj_structure_blob_special_factory factory)
    {
        base.link_to_factory(factory);
        z_turf = get_turf(factory) as turf;
    }

    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:88
    public override void on_strain_updated(mob_eye_blob overmind = null, datum_blobstrain new_strain = null)
    {
        if (overmind == null)
            REMOVE_TRAIT(this, TRAIT_PERMANENTLY_MORTAL, INNATE_TRAIT);
        else
            ADD_TRAIT(this, TRAIT_PERMANENTLY_MORTAL, INNATE_TRAIT);
        if (new_strain is datum_blobstrain_reagent_distributed_neurons)
            Waiting.Detach(AddComponent(typeof(datum_component_ghost_direct_control), ROLE_BLOB_INFECTION, null, null, TRUE, null, null, null, POLL_IGNORE_BLOB));
        else
            qdel(GetComponent(typeof(datum_component_ghost_direct_control)));
    }
}

// tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:125
/// Independent spore spawned by cytology, extremely weak and shitty like all spores but exhibits a high degree of sentience in addition to the predatory nature of inherent to blob creatures.
public partial class mob_living_basic_blob_minion_spore_independent : mob_living_basic_blob_minion_spore
{
    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:133
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        //free but incredibly shitty antag. Good job hazard to add some friction to gathering spore toxin.
        Waiting.Detach(AddComponent(typeof(datum_component_ghost_direct_control), ROLE_FREE_BLOB, null, null, TRUE, null, null, null, POLL_IGNORE_FREE_SPORE, null, null,
            Dm.@new<datum_callback>(this, nameof(on_assumed_control))));
        return dot;
    }

    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:141
    public virtual void on_assumed_control()
    {
        to_chat(this, span_blobannounce(I18n.T("You are a spore born free from the shackles of an overmind.\n\nHowever this strange predicament has not muted the hostility you feel towards creatures that are not your kin, this base instinct appears to be a part of your true self.")));
        Dm.output_to(this, Dm.sound(Dm.resource("sound/music/antag/blobalert.ogg"), volume: 50)); // SEND_SOUND
    }
}

/// Weakened spore spawned by distributed neurons, can't zombify people and makes a teeny explosion
// tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:106
public partial class mob_living_basic_blob_minion_spore_minion_weak : mob_living_basic_blob_minion_spore_minion
{
    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:115
    public override async DmTask zombify(mob_living_carbon_human target)
    {
    }

    // tg: code/modules/mob/living/basic/blob_minions/blob_spore.dm:118
    public override void on_strain_updated(mob_eye_blob overmind = null, datum_blobstrain new_strain = null)
    {
    }
}
