// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/moon_ringleader.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/moon_ringleader.dm:1
public partial class datum_action_cooldown_spell_aoe_moon_ringleader : datum_action_cooldown_spell_aoe
{
    // tg: code/modules/antagonists/heretic/magic/moon_ringleader.dm:21
    public override async DmTask<object> cast(atom caster_atom = null)
    {
        var caster = (mob_living)caster_atom;
        Dm.@new(moon_effect, get_turf(caster));
        caster.add_ally(Dm.text("ringleader([])", REF(caster)));
        return await base.cast(caster);
    }

    // tg: code/modules/antagonists/heretic/magic/moon_ringleader.dm:26
    public override DmList get_things_to_cast_on(atom center = null)
    {
        DmList stuff = Dm.list();
        DmList o_range = orange_through_floors(aoe_radius, center);
        Dm.remove(o_range, owner);
        Dm.remove(o_range, center);
        foreach (mob_living_carbon nearby_mob in Dm.each<mob_living_carbon>(o_range))
        {
            if (Dm.eq(nearby_mob.stat, DEAD))
                continue;
            if (IS_HERETIC_OR_MONSTER(nearby_mob))
                continue;
            if (issilicon(nearby_mob))
                continue;
            if (Dm.truthy(nearby_mob.can_block_magic(antimagic_flags)))
                continue;

            Dm.append(stuff, nearby_mob);
        }

        return stuff;
    }

    // tg: code/modules/antagonists/heretic/magic/moon_ringleader.dm:42
    public override async DmTask cast_on_thing_in_aoe(atom victim_atom = null, atom caster_atom = null)
    {
        var victim = (mob_living_carbon)victim_atom;
        var caster = (mob_living)caster_atom;
        var shove_clone = Dm.@new<mob_living_basic_illusion_shover>(pick(RANGE_TURFS(2, victim)));
        await shove_clone.full_setup(
            caster,
            target_mob: victim,
            life: 30 * SECONDS,
            hp: caster.health,
            damage: 1,
            replicate: 0);
        await shove_clone.AddElement(typeof(datum_element_relay_attackers));
        RegisterSignal(shove_clone, COMSIG_ATOM_WAS_ATTACKED, nameof(on_attacked));
    }

    /// Used by Ringleaders Rise, illusions created by this spell will explode when they are interacted with
    // tg: code/modules/antagonists/heretic/magic/moon_ringleader.dm:58
    [SignalHandler]
    public virtual void on_attacked(mob victim_mob = null, atom attacker = null)
    {
        if (attacker is mob_living living_attacker)
        {
            if (IS_HERETIC_OR_MONSTER(living_attacker)) // Heretics cant smack these guys to trigger their effects
                return;
        }
        playsound(victim_mob, Dm.resource("sound/items/party_horn.ogg"), 30);
        Dm.@new<obj_effect_decal_cleanable_confetti>(get_turf(victim_mob));

        foreach (mob_living mob in Dm.each<mob_living>(range_through_floors(3, victim_mob)))
        {
            if (IS_HERETIC_OR_MONSTER(mob))
                continue;
            if (Dm.truthy(mob.can_block_magic(antimagic_flags)))
                continue;

            //If our moon heretic has their level 3 passive, we channel the amulet effect
            var fake_clone = (mob_living_basic_illusion)victim_mob;
            var living_owner = fake_clone.parent_mob_ref?.resolve() as mob_living;
            if (living_owner == null)
                continue;
            var our_passive = living_owner.has_status_effect(typeof(datum_status_effect_heretic_passive_moon)) as datum_status_effect_heretic_passive_moon;
            // We channel the amulet before the "spell effects" so that people don't get converted after 1 clone goes off
            if (our_passive?.amulet != null)
                Waiting.NoSleep(our_passive.amulet.channel_amulet(living_owner, mob));

            Waiting.NoSleep(mob.AdjustStun(1 * SECONDS));
            Waiting.NoSleep(mob.AdjustKnockdown(1 * SECONDS));
            Waiting.NoSleep(mob.adjust_organ_loss(ORGAN_SLOT_BRAIN, 50, 150));
            if (mob.mob_mood != null)
                Waiting.NoSleep(mob.mob_mood.adjust_sanity(-50));
        }

        qdel(victim_mob);
    }
}

// tg: code/modules/antagonists/heretic/magic/moon_ringleader.dm:92
public partial class obj_effect_temp_visual_moon_ringleader_ringleader : obj_effect_temp_visual_moon_ringleader
{
    // tg: code/modules/antagonists/heretic/magic/moon_ringleader.dm:94
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        transform = Dm.matrix(transform).Scale(10);
        return dot;
    }
}
