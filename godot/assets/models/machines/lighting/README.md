# Station lighting

Each fixture family has seven appearances. The files cover on, off, empty, burned, broken, emergency and nightshift states. The three families share the original TG lighting and lighting_overlay atlases with nearest sampling. Each GLB has an editable BLEND with packed images.

## Mounts and inserts

- The wall tube is 0.675 m wide. Its octagonal tube fits into two sockets on a backing rail.
- The wall bulb sits in a recessed socket on a 0.16875 m wide bracket.
- The walkable floor fixture is 0.3375 m across the flats and 0.16 m deep. The rim sits at floor level. Its reflector, compact bulb and protective lens sit below the rim.
- Wall roots lie on the rear mounting plane. Blender -Y faces forward, equivalent to Godot +Z. The floor root is at the centre of the opening.
- Lamp_Insert retains the original mating transform, including the legacy floor pivot below the shallower casing. The floor bulb has a local offset and a simplified profile. Keep the fixture-specific mesh when changing floor states.
- The six replacement assets cover intact, burned and broken wall bulbs and tubes. Broken tubes have two separate pieces of glass. Remove the emission overlay with the lamp. The floor lens is absent in the empty state.

## Light states

TG defines fixture and overlay states in code/modules/power/lighting/light.dm. Each *_on.glb includes a two-second optional flicker clip. It switches Emission_Overlay visibility using stepped scale keys at the eight original TG frame intervals and restores the lit pose at the end. Play it only for flickering. The clip does not animate an engine light. Emergency and nightshift use separate static models.

## Verification

The 27 models were reviewed in Blender. Checks covered mesh closure and winding, contact, coplanar overlap, UV opacity, atlas bytes, sampling and exported clip timing. The emission surfaces can be open. See model_info.json for fixture parts, triangle counts and transforms. The earlier batch builders predate this revision and would restore the old geometry. Use the current BLEND sources for edits.

Game integration and runtime playback were not tested.
