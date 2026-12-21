// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blob/blobstrains/debris_devourer.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the debris devourer strain, which swallows loose items into the core and throws them at whoever it fights. The
// var block is generated (D111).

// Accumulates junk liberally
// tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:6
public partial class datum_blobstrain_debris_devourer : datum_blobstrain
{
    // tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:1  #define DEBRIS_DENSITY (length(overmind.blob_core.contents) / (length(overmind.blobs_legit) * 0.25)) // items per blob
    private float DEBRIS_DENSITY => length(overmind.blob_core.contents) / (length(overmind.blobs_legit) * 0.25f);
    // tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:2
    private const int SPORE_TRASH_COUNT = 3;
    // tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:3
    private const int FREE_MINION_DEBRIS_CHANCE = 80;

    // tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:16
    [DmParams("L", "nearby_blobs")]
    public override async DmTask attack_living(mob_living L = null, DmList nearby_blobs = null)
    {
        send_message(L);
        foreach (obj_structure_blob blob in Dm.each<obj_structure_blob>(nearby_blobs))
            await debris_attack(L, blob);
    }

    // tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:21
    [DmParams("spore", "death_cloud_size")]
    public override async DmTask on_sporedeath(mob_living spore = null, object death_cloud_size = null)
    {
        DmList trash_source = overmind != null ? overmind.blob_core.contents : spore.contents;

        float trashsplosion_count = overmind != null ? SPORE_TRASH_COUNT : length(spore.contents);

        for (float i = 1, i__end = trashsplosion_count; i <= i__end; i++)
        {
            obj_item trash_shrapnel = pick(trash_source) as obj_item;
            if (trash_shrapnel != null && !QDELETED(trash_shrapnel))
            {
                await trash_shrapnel.forceMove(get_turf(spore) as atom);
                await trash_shrapnel.throw_at(get_edge_target_turf(spore, pick(GLOB.alldirs)) as atom, 6, 5, spore, TRUE, FALSE, null, 3);
            }
        }
        playsound(spore, Dm.resource("sound/effects/pop_expl.ogg"), vol: 100, vary: TRUE);
    }

    // tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:33
    [DmParams("B", "newB", "T", "O")]
    public override async DmTask<object> expand_reaction(obj_structure_blob B = null, obj_structure_blob newB = null, turf T = null, mob_eye_blob O = null, float? coefficient = null) //when the blob expands, do this
    {
        foreach (obj_item I in Dm.each<obj_item>(T.contents))
            await I.forceMove(overmind.blob_core);
        return null;
    }

    // tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:37
    public virtual async DmTask debris_attack(atom attacking = null, atom source = null)
    {
        if (!prob(overmind != null ? 40 * DEBRIS_DENSITY : FREE_MINION_DEBRIS_CHANCE)) // Pretend the items are spread through the blob and its mobs and not in the core.
            return;

        DmList trash_collection = overmind != null ? overmind.blob_core.contents : source.contents;

        if (!Dm.truthy(length(trash_collection)))
            return;

        obj_item trash_weapon = pick(trash_collection) as obj_item;

        if (QDELETED(trash_weapon))
            return;

        await trash_weapon.forceMove(get_turf(source) as atom);
        await trash_weapon.throw_at(attacking, 6, 5, overmind != null ? overmind : source, TRUE, FALSE, null, 3);
    }

    // tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:54
    [SignalHandler]
    public override void blobbernaut_attack(mob_living blobbernaut = null, atom victim = null)
    {
        base.blobbernaut_attack(blobbernaut, victim);
        Waiting.NoSleep(debris_attack(victim, blobbernaut));
    }

    // tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:58
    [DmParams("B", "damage", "damage_type", "damage_flag", "coefficient")]
    public override async DmTask<object> damage_reaction(obj_structure_blob B = null, object damage = null, object damage_type = null, object damage_flag = null, float? coefficient = null) //when the blob takes damage, do this
    {
        coefficient ??= 1;
        return round(max((coefficient.Value * Dm.num(damage)) - min(coefficient.Value * DEBRIS_DENSITY, 10), 0)); // reduce damage taken by items per blob, up to 10
    }

    // tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:61
    [DmParams("user")]
    public override object examine(mob user = null)
    {
        object dot = base.examine(user);
        if (isobserver(user))
            Dm.append(ref dot, span_notice(I18n.T("Absorbed debris is currently reducing incoming damage by []", round(max(min(DEBRIS_DENSITY, 10), 0)))));
        else
        {
            float reduction = round(max(min(DEBRIS_DENSITY, 10), 0));
            if (reduction == 0)
                Dm.append(ref dot, span_notice(I18n.T("There is not currently enough absorbed debris to reduce damage.")));
            else if (Dm.in_to(reduction, 1, 3))
                Dm.append(ref dot, span_notice(I18n.T("Absorbed debris is currently reducing incoming damage by a very low amount."))); // these roughly correspond with force description strings
            else if (Dm.in_to(reduction, 4, 7))
                Dm.append(ref dot, span_notice(I18n.T("Absorbed debris is currently reducing incoming damage by a low amount.")));
            else if (Dm.in_to(reduction, 8, 10))
                Dm.append(ref dot, span_notice(I18n.T("Absorbed debris is currently reducing incoming damage by a medium amount.")));
        }
        return dot;
    }

    // tg: code/modules/antagonists/blob/blobstrains/debris_devourer.dm:76
    [DmParams("minion", "interacted_atom", "adjacent", "modifiers")]
    public override async DmTask<object> on_blobmob_atom_interacted(mob_living minion = null, atom interacted_atom = null, object adjacent = null, object modifiers = null)
    {
        await base.on_blobmob_atom_interacted(minion, interacted_atom, adjacent, modifiers);
        if (!isitem(interacted_atom) || !Dm.truthy(adjacent))
            return null;

        if (length(minion.contents) >= Dm.num(minion.mob_size) * 5)
        {
            to_chat(minion, span_warning(I18n.T("You feel too full to eat more trash.")));
            return null;
        }

        playsound(minion, Dm.resource("sound/items/eatfood.ogg"), 60, TRUE);
        obj_item tasty_trash = (obj_item)interacted_atom;
        await minion.do_attack_animation(tasty_trash);
        await tasty_trash.forceMove(overmind != null ? overmind.blob_core : minion);
        return COMPONENT_HOSTILE_NO_ATTACK;
    }
}
