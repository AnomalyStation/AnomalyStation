// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/heretic_monsters.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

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
                to_chat(master.current, span_warning(I18n.T("The essence of [], your servant, fades from your mind.", owner)));
            if (owner.current != null)
            {
                to_chat(owner.current, span_deconversion_message(I18n.T("Your mind begins to fill with haze - your master is no longer[], you are free!", master != null ? Dm.text(" []", master) : "")));
                owner.current.visible_message(span_deconversion_message(I18n.T("[] looks like [] been freed from the chains of the Mansus!", owner.current, owner.current.p_theyve())), ignored_mobs: owner.current);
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
        master_obj.explanation_text = I18n.T("Assist your master.");
        master_obj.completed = TRUE;

        objectives.Add(master_obj);
        await owner.announce_objectives();
        to_chat(owner, span_boldnotice(I18n.T("You are a [] to this plane through the Gates of the Mansus.", ishuman(owner.current) ? I18n.T("shambling corpse returned") : I18n.T("horrible creation brought"))));
        to_chat(owner, span_notice(I18n.T("Your master is []. Assist them to all ends.", master)));
    }
}
