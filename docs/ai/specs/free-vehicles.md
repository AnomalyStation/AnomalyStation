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

1. **Ridden vehicles** (`obj_vehicle_ridden`; the golf cart, two tiles long, has a section of its own below). The rider stays on the turf and keeps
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

## The golf cart (DV1769)

tg's cart is two objects on two tiles, the cart and its bed. Driven freely they are the two ends of a rigid rod.

- **The step** (`TrailerMotion`, shared by the server and the prediction). The capsule is the front, `MotionState.Yaw` the cart's heading (from the
  bed to the front), the velocity runs along the heading. The front steers toward the wish; the sine of its angle to the rod is at most
  length / turning circle (and `MaxSteer`), so it never turns on the spot. A wish more than 120 degrees off the heading backs up: slower, and the
  bed turns toward the wish. A step is cut into pieces of 12 subunits; after each the rod, with its round ends, is pushed out of the solid tiles,
  the blocked faces and the standing capsules it touches, at its nearest point and shared between the ends as that point lies, and brought back to
  its length. When that does not settle, the step ends there.
- **The numbers** (`CartDrive`, the dev command `golfcart`, the developer panel's View tab) reach the driver's client in the motion parameters of
  the protocol as it is: `Radius`; `IntentTilesPerTick` with a delay of 0 is the rod's length (`MotionParams.TrailerLength`: a driver has no walk or
  run to toggle); `Feel.StrafeSlow` is 1 less the steering's largest sine, `Feel.BackSlow` 1 less the speed backward.
- **The server** (`LocomotionSeam.Carts.cs`). After the driver's step tg's bed is put on the tile under its end (`obj_golfcart_rear.follow_rod`),
  and both halves get the heading's quarter as their dir. The events of the bed's end (`BedPressing`, `BedContact`) are the bed's `Enter` and
  `Bump`. Everything tg moves itself stays tg's step of both halves, and the place slides after it. For everyone else the cart is five circles
  in a row and one at the point nearest to who asks, so that its side is flat (`TrailerMotion.GatherRod`).
- **People and creatures without a player** have no capsule: a walker meets them by tg's Move into their tile. The rod asks for them itself
  (`ICollisionView.GatherBodies`: a circle on the middle of the tile), or the bed would drive through them. A client knows no mob's density, so it
  takes standing people and monkeys; running into another dense creature is corrected.
- **Stairs**: the two ends may stand on two levels. `ICollisionView.StairShift` says where a flight joins them, on both sides alike.
  A railing behind the top stair on the lower floor does not count, as tg's stairs lift who leaves them over it.
- **The client**: both halves have continuous places, and the bed names the cart as its `Mount`, which pairs them wherever they stand. The driver's
  own client draws both from its prediction. `RiderPose.MountId` says which half a rider sits on.
- **Off** (`golfcart off`): `RidesFree` is false for the cart, so its tiles are solid and tg's `relaymove` steps it; the places are still sent and
  follow the tiles.

Not covered: the cart in zero gravity moves as any weightless capsule and does not steer; the bed of a cart that stands still does not fall when the
floor under it goes.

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
