# BEN 10: ULTIMATE UNIVERSE

Open-world sci-fi action adventure for **Unreal Engine 5.4**, targeting **Windows PC** and **Android**.
Structured in six production stages; this repository currently contains **Stage 1 - Foundation**.

> Unofficial fan project. BEN 10 and related characters are trademarks of their respective owners.

## Current stage: 1 - Foundation

Implemented in real C++ (no mock-ups, no decorative buttons):

| System | Class | Status |
| --- | --- | --- |
| Game framework boot | `ABen10GameMode` | Implemented |
| Playable character | `ABenCharacter` | Implemented |
| Switchable camera rig | `UBenCameraComponent` | Implemented |
| Input abstraction (PC + Android) | `UBenInputConfig` | Implemented |
| Omnitrix state machine | `UOmnitrixComponent` | Implemented |
| Alien data schema | `UOmnitrixAlienData` | Implemented (schema + tuning) |
| Locomotion animation contract | `ABenCharacter` query API | Implemented (ABP consumes it) |
| Alien meshes / holowheel / city / combat | - | **Stage 2-6, not started** |

### What Stage 1 does

- Walk / run / sprint / jump / fall / land with a landing recovery lock, no
  robotic or interrupted transitions.
- Camera-relative movement with an actor-facing toggle.
- Third-person spring-arm rig with collision pull-in and combat stance, and a
  first-person head camera. `TogglePerspective` blends between them **without
  respawning, restarting gameplay or interrupting movement**.
- Enhanced Input on a data asset: one mapping context for PC, an additive touch
  context on Android, so a paired gamepad keeps working.
- Omnitrix state machine (`Idle -> Selecting -> Transforming -> Transformed ->
  Recharging -> Idle`) with a per-alien recharge timer and a lossless
  human/alien profile swap on the capsule, speeds and jump.

## Build

### Windows PC
```bat
:: 1. Right-click Ben10UltimateUniverse.uproject -> Generate Visual Studio project files
:: 2. Open Ben10UltimateUniverse.sln, set configuration Development Editor, Win64
:: 3. Build
:: 4. Launch the .uproject
```

### Android
```bat
:: In Unreal: Platforms > Android > Install SDK (ASTC + Vulkan)
:: Then: Platforms > Android > Package Project, or from the command line:
RunUAT.bat BuildCookRun -project=Ben10UltimateUniverse.uproject -platform=Android ^
  -cook -build -package -clientconfig=Development -archive -archivedirectory=Build/Android
```

Requires: Unreal Engine 5.4+, Visual Studio 2022 with "Game development with C++",
Android Studio + NDK r25b (installed via the engine's Android setup).

## Stage 1 acceptance checks

Run these after the first successful compile - see `Docs/STAGE1_VALIDATION.md`.

## Roadmap
- **Stage 2** Omnitrix holographic UI, selection wheel, transform VFX/audio.
- **Stage 3** Alien models, rigs, animation sets, ability and combat identity.
- **Stage 4** Open-city world, World Partition streaming, traffic, pedestrians, NPCs.
- **Stage 5** Enemies, quests, events, progression, story.
- **Stage 6** Polish, cinematics, audio, optimisation, device testing.
