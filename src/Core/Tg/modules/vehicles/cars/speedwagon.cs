// Translated from tgstation (snapshot 1d99bd7f): code/modules/vehicles/cars/speedwagon.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_vehicles_cars_speedwagon;

namespace Anomaly.Core.Tg;

// The whole file: the BM Speedwagon, a big 3x3 car only admins spawn, which knocks over what it drives into and everything dense
// within two tiles of it as it moves. The var block is generated.

// tg: code/modules/vehicles/cars/speedwagon.dm:3
public partial class obj_vehicle_sealed_car_speedwagon : obj_vehicle_sealed_car
{
    // tg: code/modules/vehicles/cars/speedwagon.dm:18
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        DmList dot = await base.update_overlays(__extra) as DmList;
        var cover_overlay = mutable_appearance(icon, "speedwagon_cover", ABOVE_MOB_LAYER, this, appearance_flags: KEEP_APART) as mutable_appearance;
        cover_overlay = color_atom_overlay(cover_overlay) as mutable_appearance;
        Dm.append(ref dot, cover_overlay);
        return dot;
    }

    // tg: code/modules/vehicles/cars/speedwagon.dm:24
    public override async DmTask<object> Bump(atom bumped = null)
    {
        object dot = await base.Bump(bumped);
        if (!Dm.truthy(bumped.density) || occupant_amount() == 0)
            return dot;

        if (Dm.truthy(crash_all))
        {
            if (ismovable(bumped))
            {
                atom_movable flying_debris = (atom_movable)bumped;
                Waiting.Detach(flying_debris.throw_at(get_edge_target_turf(bumped, Dm.num(dir)) as atom, 4, 3));
            }
            visible_message(span_danger(I18n.T(Tx.crashes_into, this, bumped)));
            playsound(this, Dm.resource("sound/effects/bang.ogg"), 50, TRUE);
        }
        if (!ishuman(bumped))
            return dot;
        mob_living_carbon_human rammed = (mob_living_carbon_human)bumped;
        await rammed.Paralyze(100);
        await rammed.adjust_stamina_loss(30);
        await rammed.apply_damage(rand(20, 35), BRUTE);
        if (!Dm.truthy(crash_all))
        {
            Waiting.Detach(rammed.throw_at(get_edge_target_turf(bumped, Dm.num(dir)) as atom, 4, 3));
            visible_message(span_danger(I18n.T(Tx.crashes_into, this, rammed)));
            playsound(this, Dm.resource("sound/effects/bang.ogg"), 50, TRUE);
        }
        return dot;
    }

    // tg: code/modules/vehicles/cars/speedwagon.dm:44
    public override async DmTask<object> Moved(atom old_loc = null, object movement_dir = null, object forced = null, DmList old_locs = null, float? momentum_change = null)
    {
        object dot = await base.Moved(old_loc, movement_dir, forced, old_locs, momentum_change);
        if (occupant_amount() == 0)
            return dot;
        foreach (atom future_statistic in Dm.each<atom>(range(2, this)))
        {
            if (future_statistic == this)
                continue;
            if (!Dm.truthy(LAZYACCESS(occupants, future_statistic)))
                await Bump(future_statistic);
        }
        return dot;
    }
}
