# Free driving of ridden vehicles

Status: in progress (2026-12-19). The owner's choice: a vehicle drives freely, off the tile grid, like a walking player; it faces the way it
moves (tg's `step()` turns it), and its rider faces the same way. Speed is tg's, with the walker's speed ramp (D314). Ridden mobs
(`riding_mob`: borgs, goliaths, piggyback) are out of scope.

## What tg does

The rider's key goes `client/Move` -> `mob.buckled.relaymove` -> `obj_vehicle.relaymove` -> `relaydrive` -> `COMSIG_RIDDEN_DRIVER_MOVE`
-> `datum_component_riding_vehicle.driver_move` (cooldown, key, incapacitated, legs, arms, the subtype's own: the hand wheelchair's
speed from usable hands, the motorized one's from its parts, the secway's potato) -> `handle_ride` (turf_check of the next tile,
Process_Spacemove, `step`, the cooldown, `update_parent_layer_and_offsets`). `step` sets the vehicle's dir; `vehicle_turned`
(COMSIG_ATOM_DIR_CHANGE) and `vehicle_moved` turn the riders (`handle_vehicle_offsets` -> `rider.setDir`). `atom_movable.Move` moves the
buckled mobs along.

## The port (DV to come, beside DV358)

Two families, by where the driver sits:

1. **Ridden vehicles** (`obj_vehicle_ridden`, but the golf cart: two tiles, kept on tg's steps for now). The rider stays on the turf and keeps
   being the client's own entity, so the client cannot take the vehicle for its body (one own-entity id; DV358's swap would draw the own
   rider in the own face). Instead **the driver's own capsule drives**:
   - Every ridden vehicle has a `RideCapsule` in the seam (`LocomotionSeam.Rides.cs`, registered at Initialize like `RegisterMech`): its
     continuous position and yaw. While a driver capsule sits on it, its position is the driver's; otherwise it follows tg's loc changes
     (a pull, a crash's step back, a grind) as `FollowMech` does.
   - The driver's capsule step: the gate is tg's `relaymove` chain with the step left out (`obj_vehicle_ridden.capsule_ride_gate`, a flag
     read by `handle_ride`), run when the riding component's cooldown is over; its answer holds in between. Speed is the component's
     `vehicle_move_delay`, radius `MotionMath.VehicleRadius`.
   - A crossing is the vehicle's `Move` (PASSMOB, update_dir FALSE) after `turf_check` (the lava boat), then
     `update_parent_layer_and_offsets`; tg's Move carries the riders. A press is the same Move into the blocked tile (Bump: doors by the
     occupants' access, the skateboard's crash, the motorized chair's ram). A contact with a capsule is the vehicle's `Bump` of that mob.
   - Facing: after the step, the travel direction with MotionFacing's hysteresis sets the vehicle's dir (`setDir`), which turns the
     riders through `vehicle_turned`. A buckled rider never turns by the view (`CanFace`), and its wire yaw is its dir (DV126), so rider
     and vehicle switch frames together.
   - Collisions: a ridden vehicle no longer makes its tile solid (`IsSolid`, like an exosuit); it is a capsule obstacle of
     `VehicleRadius`, and a mob buckled to it is no obstacle (the vehicle stands for it, as DV892's mount does). The driver's step ignores
     its own vehicle.
   - Passengers' capsules sit at the vehicle's position.
   - Replication: the vehicle is sent with a continuous position (the replicator's capsule entities). The own client draws its own
     mount at its own predicted position (not the rider at the mount's lagging one).
2. **Sealed cars** (the clown car): occupants sit inside, as in an exosuit; DV358's `MechCapsule` generalised to them (stage 3).

## Stages

1. Done: the rider's own view sees the vehicle from behind the eye (EntityLayer `UnderEye`), commit b8b61fc9.
2. Done: ridden vehicles drive freely (server seam, replication, client prediction and drawing; DV1719, D465), with
   `RideGameplayTests` (a rider drives a hand wheelchair at an angle, chair and rider face its way, no misprediction; a parked chair
   stops a walker at the two radii). Notes: a driver steps by its view yaw (the walk feel's slower sides are the view's, as its client
   predicts); `capsule_move_delay` on the riding component gives driver_move's speed before the first gate (the hand and motorized chairs).
   Walking into a ridden vehicle is tg's living/Bump of it (PushAM pushes it), once a move delay.
   Per-vehicle checks, in `RideGameplayTests`: the janicart drives only with its key, the motorized chair spends its cell and stays
   put without one, a running skateboard crashes into a wall and throws its rider, the speedbike leaves its trail, the lava boat beaches
   one tile onto the shore and no further (tg's turf_check lets it off lava once). The drive's preview also reads driver_move's legs and
   arms refusals and the secway's banana. Not checked: the skateboard's grind (needs a table run), the emagged motorized chair's ram.
3. Next, after the merge into main: sealed cars (the clown car) on DV358's capsule; a dev command that seats the player in a vehicle,
   for a scripted screenshot of a drive at an angle (the dev command files are edited in main meanwhile).

Work happens in the worktree `../AnomalyStation-vehicles` (branch `free-vehicles`): another session edits the locomotion files in the main
checkout. Its `godot/assets/tg` is a native symlink: remove it with `cmd //c rmdir` before `git worktree remove`.
