# Lying bodies: the axis card (DV1721)

How a lying mob is drawn, picked, hit and seen from, and the plan to get there. The pose math and its tuning are in
`src/Core/Motion/LyingPose.cs` and `LyingTuning.cs` (tests: `tests/Anomaly.Core.Tests/Motion/LyingPoseTests.cs`).

## What the owner asked for (2026-12-19)

The owner chose this from interactive sketches (three rounds).

1. A lying body is a card laid along the body's own axis on the floor. It rolls about that axis toward the viewer: flat seen from above,
   upright seen level from the side. It never turns with the camera, so it does not crawl sideways as the old upright billboard did,
   and it is never paper-flat as the old human-only flat quad was. Every lying mob uses it, not only humans.
2. Seen along the body (from the head or the feet) its far end is raised a little.
3. It floats a little over the floor (`lift`) with a soft shadow under it.
4. The picture is chosen by the roll. Seen from above, a body face down (crawling, or on its belly on a bed) shows its back (tg NORTH),
   and one face up (resting, dead, or on its back on a bed) shows its front (tg SOUTH). Past the side switch, a humanoid shows its side
   frame (tg EAST or WEST, chest toward the floor or up) and stands fully upright (perpendicular to the floor). Snapping upright applies
   only to creatures with a real side view: humans and their species, androids and the like.
5. Roll limits per kind: humanoids 90 degrees, xenomorphs about 30 (their lying picture is a big curl), other creatures in between. All
   of these can be tuned.
6. The crawl does not distort the sprite. The whole card rolls, turns a little in its plane and rises once a step, in time with the
   distance crawled (like `WalkSway`), and it is still when the body is still. A crawling body is face down.
7. On a bed a body lies only on its back or its belly. From far away it rolls toward the viewer like any lying body. Within about two
   tiles it lies down into the bed's plane, and up close it shows its back or its front. The head end is raised at the pillow (the
   bed's tilt) so the head does not clip the pillow.
8. A debug tool tunes each bed type: the offset along the bed, the height on it and the tilt of the body.
9. The lying first-person eye is at the head, not mid-body. On a bed it is at the pillow.
10. Hits must stay right for a lying body on the floor and on a bed: shots, melee aim and surgery zones.
11. The old effects keep working on a lying body: tg's animate() chains (jitter or shake, the no-gravity float, flicks), the hit shove
    and the scale.
12. Every number lives in the dev menu, in a new **Config** tab with a **Lying creatures** category: the angles, the lift and shadow,
    the crawl, the beds, the eye. They persist.

## The pose (done: stage 1)

`LyingPose.Solve(LyingInput)` gives `LyingFrame`: the card's middle (`Centre`), its axis toward the head (`Axis`), its face's normal
toward the viewer (`Normal`), the roll and whether a humanoid shows its side (`Side`, with hysteresis through `WasSide`).
Coordinates are metres east, north and up. `Frame.Head(halfLength)` is the lying eye point. `LyingTuning` holds every number (plain
static fields, bound by the dev menu's sliders by reference) and reads and writes them as one text line (`ToText` and `Apply`; one
value by name with `TrySet`, which is also the dev command's form). The beds are keyed by the support model id (`station_bed`,
`emergency_stretcher`, `operating_table`, `morgue_tray`, and `table` for a table top).

## Mapping the card to tg's turned picture (client)

The composed raster of a lying carbon already carries tg's clockwise lying turn (`PostureBits.LyingAngle`: 90 puts the standing
picture's head at picture +X, 270 at -X). With `hp` the head's picture direction (+1 or -1):

- picture right in the world `Rw = Axis * hp`
- picture up `Uw = Normal x Rw`, so that `Rw x Uw = Normal` faces the viewer (the shaders' `back = cross(right, up)`)
- a side frame's face, turned: EAST's face is picture -Y at 90 and +Y at 270, WEST's the opposite. Choose EAST or WEST so that
  `Uw * faceY` points up for a body face up and down for one face down.
- top frames: SOUTH for face up, NORTH for face down (as the prone code does today: `EntityLayer.cs`, the `prone` branch).
- other mobs (dead basic mobs turned by DV1082, xenos): keep their present frame choice (`BillboardMath.ChooseLyingDir`) and the same
  card, axis along picture X, capped by `MaxRollOther` or `MaxRollXeno`.
- the kinds: `PlayerSpritePose.IsHuman` is Humanoid, `/mob/living/carbon/alien` is Xeno, anything else is Other.
- the body's half sizes come from `PlayerSpritePose.Centre(body, rect, out halfSize)` (picture X is along the turned body: `Length`).
- the head direction: `PlayerSpritePose.Yaw`'s `head` term (the support model's yaw on a bed, `-facing` on the floor).

## Progress

- Done (commits "Add the lying body's card pose and its tuning", "Draw every lying body as a card along its axis, rolled toward the eye"):
  stage 1; stage 2 without the shadow; stage 3 (`EntityLayer.SolveCard`, the `prone` branch now covers every lying mob on the floor or
  a bed's top; `CrawlSway`); stage 4's core (`PickShape.LieRight`/`LieUp`, `Billboard.TryPick`, `SetPickGeometry`); stage 6
  (`EntityLayer.OwnLyingHead`, `GameScene._lyingEyeShift`); stage 7 (`GameScene.DevConfig.cs`, `DevMenuOptions.LyingTuning`).
  Checked in game (showroom, scripted): a knocked-down human seen from the head end shows its back with the feet end raised; seen
  from the side it stands upright on its side frame, backpack up, face toward the floor.
- Changed after play-testing: on the floor the card is flat (its far end raised 4 degrees near, 10 from afar) or, past
  `FloorSideFromMetres` and the side switch, upright on its side with neither end raised, nothing in between (`LyingTuning.FloorSnap`;
  beds keep the roll toward the eye). A crawling body's head turns smoothly the way it moves (`LyingFacing.Moved`/`Ease`) and it lies on
  its back crawling away from its look. A body on a bed or table lies face up and cannot be turned over; its own player sees it, still,
  in the bed's plane. The shadow is drawn (`EntityLayer.PlaceLyingShadow`). The third-person centre sits past the head
  (`OrbitHeadShare`, eased in `GameScene`).
- Changed after the second play-test: on the floor the side frame shows only seen from the side (`FloorSideBearingDegrees` off the
  axis), from past `FloorSideFromMetres` and from no higher than `FloorSideMaxElevationDegrees`. The crawl sway and the head's turn run
  only while the body crawls: the own one while its move keys are held (`EntityLayer.OwnMoving`), another one slower than a crawl and
  not limp or thrown; crawling, the head rises `CrawlHeadRaiseDegrees`. A jolt (`LyingJolt`) lifts the side a hit came from (the
  nearest lunging attacker) or, once, the trailing side of a body thrown off; a pulled or drifting body only slides. A buckled body keeps
  its last bed for `HeldSupportSeconds` so it does not drop under a pushed bed. The shipped tuning is the owner's play-tested one (rolls
  15 degrees, flattening from 6 m, low pillows). Tried and dropped: no side frame at all, the far side always lifted toward the eye.
- Left: a pulled conscious body still sways as crawling (no wire flag says it is pulled); stage 4's other consumers (`WorldPickAdapter.BoxOf`,
  `AnatomicalFocus.PictureOffset`, `TargetFocus`, `CameraFeed`, `PlayerSpritePose.ReflectionPlane`, `FlashlightBeam.ProneSurface`,
  still on the flat yaw); stage 5's `lyingtune` dev command (the server's shots and blows test the card: `ShotGeometry.Cross`,
  `Reach.PointOf`); stage 8's bed shots and the hit gameplay test.

## The stages

1. **Done:** the pose math and the tuning, with tests.
2. **Shaders and Billboard.** Generalize the flat card: the four `picture_billboard*.gdshader`s, `see_mobs.gdshader`,
   `target_picture.gdshader` and `world_maptext.gdshader` take `instance uniform vec3 lie_right, lie_up`. When `lie_flat` is on and
   `lie_up` is not zero, they use those as the card's right and up (`back = cross(right, up)`) instead of `flat_yaw`'s. `Billboard`
   gets a `LieBasis` that sets them on the picture, the through-walls copy, the reflection and the texts. `Unshifted` uses the flat
   rect for it. A shadow decal sits under the body (`ShadowOpacity`, `ShadowScale`).
3. **EntityLayer.** Every lying mob that is not carried (`e.Mount == null`) and not a visual uses the card: the frame choice above, the
   node placed so the body's centre (`BodyCentre`) lands on `Frame.Centre`, `FacesEye` off. A `CrawlSway` sibling of `WalkSway` steps
   with the distance crawled (`CrawlStepMetres`) and feeds `CrawlPhase` and `CrawlAmount`. Keep `WasSide` per entry. The animate()
   offsets (`ApplyAnimation`: pixel offsets into `At`, the affine through the animate material, whose pivot for a lying body is the
   picture centre) and the hit shove stay added on top.
4. **Picking.** `PickShape`'s Flat kind (`Shared/Play/PickShapes.cs`: `HitFlat`, `HitSpriteVolume`) and its consumers take the basis
   too: `Render/WorldPickAdapter.cs` (`BoxOf`), `Shared/Play/AnatomicalFocus.cs` (`PictureOffset`), `Render/TargetFocus.cs`,
   `CameraFeed.cs`, `PlayerSpritePose.ReflectionPlane`, `FlashlightBeam.ProneSurface`, the prone orbit (`ProneOrbitAnchor`,
   `OrbitFraming`). The zone under a hit is still read from the picture's own pixel (`BodyZoneAim.ZoneAtPixel` undoes tg's turn), so
   only the placement changes. Rework the tests in `tests/Anomaly.Server.Tests/Client/Interaction/WorldPickerTests.cs` (the prone
   ones).
5. **The server's shots.** `src/Core/Tg/Infrastructure/ShotGeometry.cs` (`Cross`) tests a lying body as an upright card of the turned
   picture facing the shooter. Make it test the card `LyingPose` gives for the shooter's eye (the shot's start), so the shooter hits
   what they see. It needs the body's lying axis (the yaw it fell with: record it in Core when the body lies down, as the client's
   `LyingFacing` keeps it), the support (a bed's model and yaw) and the same `LyingTuning`. A dev command `lyingtune NAME VALUE` sets
   the server's tuning, and the Config tab sends it when a slider is let go (as the footstride sliders do). Mirror tests in
   `tests/Anomaly.Server.Tests/Client/Play/ShotGeometryMirrorTests.cs`; `tests/Anomaly.Core.Tests/M7x/ShotGeometryTests.cs`.
6. **The lying eye.** `GameScene.cs` (the own pose to `_rig.UpdateRig`): first person lying puts the eye at `Frame.Head` for the own
   body (publish the own frame from EntityLayer even while the own body is hidden), at `CameraLayer.LyingEye` height over the
   support.
7. **The Config tab.** `GameScene.Dev.cs` `DrawMenu` gets a `Config` tab (a new partial `GameScene.DevConfig.cs`), with a
   `Lying creatures` collapsing header: every `LyingTuning` field as a slider, the beds as one block per model (along, height, tilt)
   with the model under the crosshair or the own bed preselected, a reset button. Persist through `DevMenuOptions` as one property
   holding `LyingTuning.ToText()` (Apply in `ApplyDevOptions`, copy in `SyncDevOptions`).
8. **Checks.** Scripted screenshots (`--screenshot-after`) on `metastation_tall`: a body on the floor from the side, the head end and
   above, one on a bed far and near, a crawl. A gameplay test that shoots and stabs a body lying on the floor and one on a bed, and
   checks the zone. Add the changelog line.
