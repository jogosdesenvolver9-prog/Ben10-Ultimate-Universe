# Architecture

## Layering

```
Config/            project + platform settings (Win64, Android)
Source/Ben10Core/  all Stage 1 runtime code, one module
  Core/            game mode, session-level policy
  Characters/      pawn, camera rig, input config
  Omnitrix/        transformation state machine + alien data schema
Content/           all assets (empty structure until Stage 3)
```

One module (`Ben10Core`) is deliberate: a second module costs a linker boundary
and buys nothing until the alien and world systems are big enough to be worth
separating. The split points are marked by the existing subfolders.

## Extension points

- **New alien** -> add a `UOmnitrixAlienData` asset and append it to
  `UOmnitrixComponent::Roster`. No C++ change, no engine rebuild.
- **New platform** -> add a mapping context to `UBenInputConfig` and a branch in
  `BindMappingContexts()`.
- **New camera behaviour** -> add a mode to `EBenCameraMode` and a target
  profile in `SetCameraMode()`.
- **Animation** -> the Animation Blueprint reads only `GetGroundSpeed()`,
  `GetDirectionDegrees()`, `GetLocomotionState()`, `IsSprinting()` and
  `GetLeanAmount()`, which is exactly a two-axis blend space plus a state
  machine. Nothing else couples gameplay to animation.

## Dependency direction

`Characters` depends on `Omnitrix` (the component owns the transform request),
never the reverse. `Omnitrix` talks back to the character only through the
narrow `ApplyAlienProfile` / `RestoreHumanProfile` interface, so aliens and
combat can grow without the Omnitrix knowing about them.

## Performance posture

- Lumen, virtual shadow maps and Nanite are **on for PC and overridden off for
  Android** in `DefaultEngine.ini`. They are a per-platform decision, not a
  blanket default; each is re-enabled on a device only after measurement.
- World Partition streaming settings are present; Stage 4 owns the actual
  cell layout.
- One character tick does state derivation and lean smoothing only - no
  scene queries, no allocation.
