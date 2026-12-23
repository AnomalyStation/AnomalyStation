// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/heretic_monsters.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_heretic_monsters;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/heretic_monsters.dm:2
public partial class datum_antagonist_heretic_monster
{
    // tg: code/modules/antagonists/heretic/heretic_monsters.dm:15
    public override async DmTask on_removal()
    {
        if (!Dm.truthy(silent))
        {
            if (master?.current != null)
                to_chat(master.current, span_warning(I18n.T(Tx.the_essence_of_your_servant_fades_from, owner)));
            if (owner.current != null)
            {
                to_chat(owner.current, span_deconversion_message(I18n.T(Tx.your_mind_begins_to_fill_with_haze, master != null ? Dm.text(" []", master) : "")));
                owner.current.visible_message(span_deconversion_message(I18n.T(Tx.looks_like_been_freed_from_the_chains, owner.current, owner.current.p_theyve())), ignored_mobs: owner.current);
            }
        }

        master = null;
        await base.on_removal();
    }

    // tg: code/modules/antagonists/heretic/heretic_monsters.dm:26
    public override async DmTask<object> apply_innate_effects(mob_living mob_override = null)
    {
        object result = await base.apply_innate_effects(mob_override);
        mob_living target = mob_override ?? owner.current as mob_living;
        ADD_TRAIT(target, TRAIT_HERETIC_SUMMON, REF(this));
        return result;
    }

    // tg: code/modules/antagonists/heretic/heretic_monsters.dm:31
    public override async DmTask remove_innate_effects(mob_living mob_override = null)
    {
        mob_living target = mob_override ?? owner.current as mob_living;
        REMOVE_TRAIT(target, TRAIT_HERETIC_SUMMON, REF(this));
        await base.remove_innate_effects(mob_override);
    }

    /// Set our master var to a new mind.
    // tg: code/modules/antagonists/heretic/heretic_monsters.dm:39
    public virtual async DmTask set_owner(datum_mind master)
    {
        this.master = master;
        await owner.enslave_mind_to_creator(master.current as mob_living);

        var master_obj = Dm.@new<datum_objective>();
        master_obj.owner = owner;
        master_obj.explanation_text = I18n.T(Tx.assist_your_master);
        master_obj.completed = TRUE;

        objectives.Add(master_obj);
        await owner.announce_objectives();
        to_chat(owner, span_boldnotice(I18n.T(Tx.you_are_a_to_this_plane_through, ishuman(owner.current) ? I18n.T(Tx.shambling_corpse_returned) : I18n.T(Tx.horrible_creation_brought))));
        to_chat(owner, span_notice(I18n.T(Tx.your_master_is_assist_them_to_all, master)));
    }
}
