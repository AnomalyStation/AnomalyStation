// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/structures/factory.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blob_structures_factory;

namespace Anomaly.Core.Tg;

// PARTIAL: the factory blob (its report, its overmind's list, its pulse spawning spores up to its limit on its cooldown, its spores'
// and zombies' bookkeeping, the blobbernaut it sustains). The var blocks are generated (D111).

// tg: code/modules/antagonists/blob/structures/factory.dm:1
public partial class obj_structure_blob_special_factory : obj_structure_blob_special
{
    // tg: code/modules/antagonists/blob/structures/factory.dm:25
    public override object scannerreport()
    {
        if (blobbernaut != null)
            return I18n.T(Tx.it_is_currently_sustaining_a_blobbernaut);
        return I18n.T(Tx.will_produce_a_blob_spore_every_few);
    }

    // tg: code/modules/antagonists/blob/structures/factory.dm:30
    public override void creation_action()
    {
        if (overmind != null)
            Dm.append(ref overmind.factory_blobs, this);
    }

    // tg: code/modules/antagonists/blob/structures/factory.dm:34
    public override object Destroy(float? force = null)
    {
        spores_and_zombies = null;
        blobbernaut = null;
        if (overmind != null)
            Dm.remove(ref overmind.factory_blobs, this);
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/blob/structures/factory.dm:41
    public override async DmTask<object> Be_Pulsed()
    {
        object dot = await base.Be_Pulsed();
        if (blobbernaut != null)
            return dot;
        if (length(spores_and_zombies) >= max_spores)
            return dot;
        if (!(spore_delay <= world.time)) // COOLDOWN_FINISHED(src, spore_delay)
            return dot;
        spore_delay = world.time + spore_cooldown; // COOLDOWN_START(src, spore_delay, spore_cooldown)
        // tg's bare new(loc) takes the var's declared type, the abstract /mob/living/basic/blob_minion ("Blob Error"): an
        // overmind-less factory makes that, as in tg.
        var created_spore = overmind != null
            ? (mob_living_basic_blob_minion)await overmind.create_spore(loc as turf)
            : Dm.@new<mob_living_basic_blob_minion>(loc);
        register_mob(created_spore);
        RegisterSignal(created_spore, COMSIG_BLOB_ZOMBIFIED, nameof(on_zombie_created));
        return dot;
    }

    /// Tracks the existence of a mob in our mobs list
    // tg: code/modules/antagonists/blob/structures/factory.dm:55
    public virtual void register_mob(mob_living_basic_blob_minion blob_mob = null)
    {
        Dm.combine(ref spores_and_zombies, blob_mob);
        blob_mob.link_to_factory(this);
        RegisterSignal(blob_mob, COMSIG_LIVING_DEATH, nameof(on_spore_died));
        RegisterSignal(blob_mob, COMSIG_QDELETING, nameof(on_spore_lost));
    }

    /// When a spore or zombie dies reset our spawn cooldown so we don't instantly replace it
    // tg: code/modules/antagonists/blob/structures/factory.dm:62
    [SignalHandler]
    public virtual void on_spore_died(mob_living dead_spore = null)
    {
        spore_delay = world.time + spore_cooldown; // COOLDOWN_START(src, spore_delay, spore_cooldown)
    }

    /// When a spore is deleted remove it from our list
    // tg: code/modules/antagonists/blob/structures/factory.dm:67
    [SignalHandler]
    public virtual void on_spore_lost(mob_living dead_spore = null)
    {
        Dm.remove(ref spores_and_zombies, dead_spore);
    }

    /// When a spore makes a zombie add it to our mobs list
    // tg: code/modules/antagonists/blob/structures/factory.dm:72
    [SignalHandler]
    public virtual void on_zombie_created(mob_living spore = null, mob_living zombie = null)
    {
        register_mob(zombie as mob_living_basic_blob_minion);
    }

    /// Produce a blobbernaut
    // tg: code/modules/antagonists/blob/structures/factory.dm:77
    public virtual async DmTask assign_blobbernaut(mob_living new_naut = null)
    {
        is_creating_blobbernaut = FALSE;
        if (new_naut == null)
            return;

        await modify_max_integrity(Dm.initial(this, (obj_structure_blob_special_factory p) => p.max_integrity) * 0.25f); //factories that produced a blobbernaut have much lower health
        visible_message(span_boldwarning(I18n.T(Tx.the_blobbernaut_its_way_out_of_the, pick("rips", "tears", "shreds"))));
        playsound(loc, Dm.resource("sound/effects/splat.ogg"), 50, TRUE);

        blobbernaut = new_naut as mob_living_basic_blob_minion_blobbernaut_minion;
        blobbernaut.link_to_factory(this);
        RegisterSignals(new_naut, Dm.list(COMSIG_QDELETING, COMSIG_LIVING_DEATH), nameof(on_blobbernaut_death));
        update_appearance(UPDATE_ICON);
    }

    /// When our brave soldier dies, reset our max integrity
    // tg: code/modules/antagonists/blob/structures/factory.dm:92
    [SignalHandler]
    public virtual void on_blobbernaut_death(mob_living death_naut = null)
    {
        if (blobbernaut == null || blobbernaut != death_naut)
            return;
        blobbernaut = null;
        max_integrity = Dm.initial(this, (obj_structure_blob_special_factory p) => p.max_integrity);
        update_appearance(UPDATE_ICON);
    }
}
