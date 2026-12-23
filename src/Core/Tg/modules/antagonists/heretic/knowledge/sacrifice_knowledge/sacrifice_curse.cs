// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_curse.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_knowledge_sacrifice_knowledge_sacrifice_curse;

namespace Anomaly.Core.Tg;

/// A curse given to people to disencourage them from retaliating against someone who sacrificed them
// tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_curse.dm:3
public partial class datum_status_effect_heretic_curse : datum_status_effect
{
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_curse.dm:11
    public override async DmTask<object> on_creation(mob_living new_owner = null, params object[] __extra)
    {
        the_curser = (__extra.Length > 0 ? __extra[0] : null) as mob_living;
        return await base.on_creation(new_owner, __extra);
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_curse.dm:15
    public override object Destroy(float? force = null)
    {
        the_curser = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_curse.dm:19
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        if (the_curser == null || !iscarbon(owner))
            return FALSE;

        await the_curser.AddElement(typeof(datum_element_relay_attackers));
        RegisterSignal(the_curser, COMSIG_ATOM_WAS_ATTACKED, nameof(on_curser_attacked));
        RegisterSignal(the_curser, COMSIG_QDELETING, nameof(on_curser_destroyed));

        await owner.AddElement(typeof(datum_element_relay_attackers));
        RegisterSignal(owner, COMSIG_ATOM_WAS_ATTACKED, nameof(on_owner_attacked));

        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_curse.dm:32
    public override DmTask<object> on_remove()
    {
        UnregisterSignal(owner, COMSIG_ATOM_WAS_ATTACKED);
        UnregisterSignal(the_curser, COMSIG_ATOM_WAS_ATTACKED);
        the_curser = null;
        return DmTask<object>.FromResult(null);
    }

    /// If the heretic that cursed us is destroyed this thing is useless now
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_curse.dm:39
    [SignalHandler]
    public virtual void on_curser_destroyed(params object[] __extra)
    {
        qdel(this);
    }

    /// If we attack the guy who cursed us, that's no good
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_curse.dm:44
    [SignalHandler]
    public virtual void on_curser_attacked(datum source = null, mob attacker = null, params object[] __extra)
    {
        if (attacker != owner)
            return;
        log_combat(owner, the_curser, "attacked", addition: "and lost some organs because they had previously been sacrificed by them.");
        Waiting.NoSleep(experience_the_consequences());
    }

    /// If we are attacked by the guy who cursed us, that's also no good
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_curse.dm:52
    [SignalHandler]
    public virtual void on_owner_attacked(datum source = null, mob attacker = null, params object[] __extra)
    {
        if (attacker != the_curser)
            return;
        log_combat(the_curser, owner, "attacked", addition: "and as they had previously sacrificed them, removed some of their organs.");
        Waiting.NoSleep(experience_the_consequences());
    }

    /// Experience something you may not enjoy which may also significantly shorten your lifespan
    // tg: code/modules/antagonists/heretic/knowledge/sacrifice_knowledge/sacrifice_curse.dm:60
    public virtual async DmTask experience_the_consequences()
    {
        if (!(consequence_cooldown <= world.time) || IS_UNCONSCIOUS_OR_CRIT(owner)) // COOLDOWN_FINISHED, inline (rules 11.1 (a))
            return;

        var carbon_owner = owner as mob_living_carbon;
        var organ_storage = owner.get_bodypart(BODY_ZONE_CHEST) as obj_item_bodypart_chest;
        if (organ_storage == null)
        {
            await carbon_owner.gib(); // IDK how you don't have a chest but you're not getting away that easily
            return;
        }

        DmList removable_organs = Dm.list();
        foreach (obj_item_organ bodypart_organ in Dm.each<obj_item_organ>(organ_storage.contents))
        {
            if (Dm.truthy(Dm.bitand(bodypart_organ.organ_flags, Dm.bitor(ORGAN_EXTERNAL, ORGAN_UNREMOVABLE))))
                continue;
            Dm.append(removable_organs, bodypart_organ);
        }

        if (removable_organs.len == 0)
            return; // This one is a little more possible but they're probably already in pretty bad shape by this point

        var removing_organ = pick(removable_organs) as obj_item_organ;

        if (Dm.truthy(await carbon_owner.vomit(vomit_flags: VOMIT_CATEGORY_BLOOD)))
            carbon_owner.visible_message(span_boldwarning(I18n.T(Tx.vomits_out, carbon_owner, carbon_owner.p_their(), removing_organ)));
        else
            carbon_owner.visible_message(span_boldwarning(I18n.T(Tx.s_rips_itself_out_of_chest, carbon_owner, removing_organ, carbon_owner.p_their())));

        await removing_organ.Remove(carbon_owner);

        turf land_turf = get_step(carbon_owner, carbon_owner.dir);
        if (Dm.truthy(await land_turf.is_blocked_turf(exclude_mobs: TRUE)))
            land_turf = carbon_owner.drop_location() as turf;

        await removing_organ.forceMove(land_turf);
        consequence_cooldown = world.time + 10 * SECONDS; // COOLDOWN_START, inline (rules 11.1 (a))
    }
}
