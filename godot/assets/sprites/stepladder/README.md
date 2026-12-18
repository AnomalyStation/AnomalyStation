# Folded stepladder

Both sheets use the state `stepladder_folded`. Each DMI has a matching PNG and frame index JSON. Use nearest sampling and preserve alpha.

| File stem | Frame | Purpose |
| --- | --- | --- |
| stepladder | 32 × 32 | Inventory and folded item |
| stepladder_inhand | 32 × 32 | South, north, east, west from left to right |

## Item hookup

1. Register these two custom sheets with the icon resolver. The files live outside the generated TG tree. If the resolver only reads that tree, add a reproducible copy step for both PNG/JSON pairs under `icons/obj/custom/` after TG extraction. Keep the sources here. The logical paths below assume that mapping.
2. Set `icon` to `icons/obj/custom/stepladder.dmi`. Set both `icon_state` and `inhand_icon_state` to `stepladder_folded`. Use `icons/obj/custom/stepladder_inhand.dmi` for both `lefthand_file` and `righthand_file`. The item is drawn once across both hands. The component owns the offhand placeholder.
3. In the folded item's Initialize after base.Initialize, use the existing component as in `src/Core/Tg/game/objects/items/kirby_plants/kirbyplants.cs`.

```csharp
Waiting.NoSleep(AddComponent(typeof(datum_component_two_handed),
    Dm.named("require_twohands", TRUE)));
```

4. Use `godot/assets/models/structures/multilevel/stepladder.glb` for deployment. Start at the folded pose and play `unfold` once. Play `fold` before returning the item. Each clip lasts one second. Allow climbing from either side only when fully open. The platform is 2 m above the floor.

## Acceptance checks

Check pickup with one hand occupied, pickup with either hand active and both free, dropping, and deployment. Verify that only one ladder is drawn from all four directions and that both hands are released after a drop or deployment. Test the first-person held view separately.
