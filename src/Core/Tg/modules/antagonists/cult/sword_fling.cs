// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/sword_fling.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_cult_sword_fling;

namespace Anomaly.Core.Tg;

// The whole file. The var block is generated.

/// The spell the soul sealed in a haunted blade casts to hurl the blade at a target.
// tg: code/modules/antagonists/cult/sword_fling.dm:1
public partial class datum_action_cooldown_spell_pointed_sword_fling : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/antagonists/cult/sword_fling.dm:19
    [DmParams("Target", "to_fling")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        flinged_sword = Dm.arg<obj_item_melee_cultblade_haunted>(__extra, 1);
    }

    // tg: code/modules/antagonists/cult/sword_fling.dm:23
    public override object Destroy(float? force = null)
    {
        flinged_sword = null;
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/cult/sword_fling.dm:27
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (Dm.truthy(flinged_sword.bound))
            return FALSE;
        return await base.IsAvailable(feedback);
    }

    // tg: code/modules/antagonists/cult/sword_fling.dm:32
    public override async DmTask<object> is_valid_target(atom cast_on = null)
    {
        await DmTask.CompletedTask;
        return isatom(cast_on) ? TRUE : FALSE;
    }

    // tg: code/modules/antagonists/cult/sword_fling.dm:35
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        var sword_loc = flinged_sword.loc;
        if (ismob(sword_loc))
        {
            var loccer = (mob)sword_loc;
            float resist_chance = 20;
            string fail_text = Dm.text("You struggle, but [] keeps [] grip on you!", loccer, loccer.p_their());
            System.Type particle_to_spawn = null;
            if (Dm.truthy(IS_CULTIST_OR_CULTIST_MOB(loccer)))
            {
                resist_chance = 5; // your mastahs
                fail_text = Dm.text("You struggle, but []'s grip is unnaturally hard to resist!", loccer);
                particle_to_spawn = typeof(obj_effect_temp_visual_cult_sparks);
            }
            if (IS_HERETIC_OR_MONSTER(loccer) || IS_LUNATIC(loccer))
            {
                resist_chance = 10;
                fail_text = Dm.text("You struggle, but [] deftly handles the grip movement.", loccer);
                particle_to_spawn = typeof(obj_effect_temp_visual_eldritch_sparks);
            }
            if (Dm.truthy(loccer.mind?.holy_role)) // IS_PRIEST()
            {
                resist_chance = 6;
                fail_text = Dm.text("You struggle, but []'s holy grip holds tight against your thrashing.", loccer);
                particle_to_spawn = typeof(obj_effect_temp_visual_blessed);
            }
            if (Dm.truthy(IS_WIZARD(loccer)))
            {
                resist_chance = 3; // magic master
                fail_text = Dm.text("You struggle, but []'s handle on magic easily neutralizes your movement.", loccer);
                particle_to_spawn = typeof(obj_effect_particle_effect_sparks_electricity);
            }

            // tg spawns the particle unconditionally, so a holder with no group would be a runtime there; here it gets no sparks
            if (particle_to_spawn != null)
                Dm.@new(particle_to_spawn, get_turf(loccer));
            loccer.shake_up_animation();
            playsound(loccer, "sound/items/weapons/thudswoosh.ogg", 50, TRUE, -1);

            if (Dm.truthy(prob(resist_chance)))
            {
                await flinged_sword.forceMove(get_turf(loccer));
                flinged_sword.visible_message(span_alert(I18n.T(Tx.yanks_itself_out_of_s_grip, flinged_sword, loccer)));
                // flung by later code
            }
            else
            {
                to_chat(owner, span_warning(fail_text));
                return dot;
            }
        }

        if (isitem(sword_loc))
        {
            await flinged_sword.forceMove(get_turf(sword_loc));
            flinged_sword.visible_message(span_alert(I18n.T(Tx.yanks_itself_out_of, flinged_sword, sword_loc)));
            // flung by later code
        }

        if (iscloset(sword_loc))
        {
            var sword_closet = (obj_structure_closet)sword_loc;
            if (!Dm.truthy(await sword_closet.open(owner as mob_living, Dm.truthy(prob(5)) ? TRUE : FALSE, TRUE)))
                await sword_closet.container_resist_act(owner as mob_living, FALSE);
            flinged_sword.visible_message(span_alert(I18n.T(Tx.yanks_itself_out_of, flinged_sword, sword_closet)));
        }

        // no general struct/machinery check. imagine if someone put the sword in a vendor

        if (isturf(sword_loc))
        {
            Dm.@new<obj_effect_temp_visual_sword_sparks>(sword_loc);
            await flinged_sword.throw_at(cast_on, cast_range, flinged_sword.throw_speed, owner);
            flinged_sword.visible_message(span_warning(I18n.T(Tx.lunges_at, flinged_sword, cast_on)));
            playsound(flinged_sword, "sound/items/haunted/ghostitemattack.ogg", 100, TRUE);
            flinged_sword.add_filter("cool_glow", 2, Dm.list(Dm.kv("type", "outline"), Dm.kv("color", COLOR_HERETIC_GREEN), Dm.kv("size", 0.7f)));
            _addtimer(Dm.@new<datum_callback>(flinged_sword, nameof(remove_filter), "cool_glow"), 0.7f * SECONDS, file: "code/modules/antagonists/cult/sword_fling.dm", line: 98);
        }
        return dot;
    }
}
