# Stage 1 - Validation plan

This project has **not** been compiled or run by the tool that authored it: the
authoring environment has no Unreal Engine, no C++ toolchain and no GPU. Every
check below must be executed on a machine with UE 5.4 installed. Nothing in
this document claims a result that was not reproduced on real hardware.

## 0. Pre-flight
- [ ] `Ben10UltimateUniverse.uproject` associated with UE 5.4 and opens.
- [ ] The editor offers to rebuild `Ben10Core`; the build finishes with 0 errors.
- [ ] `Config/DefaultEngine.ini` generated the project settings without warnings
      about unknown keys.

## 1. Character locomotion
- [ ] Spawn in `L_OpenWorld`. Ben is possessed by the player.
- [ ] Walk (260) and run (520) both reach their target speed within 0.3 s.
- [ ] Sprint (760) only engages while holding sprint **and** moving forward.
- [ ] Jump apex is reached in air; `GetLocomotionState()` reports `Jumping`
      going up and `Falling` coming down.
- [ ] Landing sets `bLandingRecovery` for 0.22 s; a jump pressed inside that
      window is ignored, one after it jumps normally.
- [ ] No frame shows a speed snap between walk -> run -> sprint at the same input.
- [ ] `GetLeanAmount()` stays inside [-1, 1] through a full 360 degree turn.

## 2. Camera
- [ ] Third person: arm length 340, socket offset Z 70.
- [ ] Backing into a wall pulls the camera in (probe size 12) and it returns
      smoothly on stepping away.
- [ ] `TogglePerspective` blends to first person over ~0.3 s at blend speed 9.
- [ ] During the blend, **movement, jumping and animation continue unaffected**
      and no camera pop occurs at the end.
- [ ] First person disables spring-arm collision so the head cam never jams.
- [ ] `SetCombatStance(true)` shortens the arm to 260 and raises FOV by 6.

## 3. Input
- [ ] Windows: WASD + mouse + gamepad both drive the character.
- [ ] `DefaultInput.ini` sets the Enhanced Input classes; no legacy axis fires.
- [ ] Android: `TouchMappingContext` is added additively; a gamepad paired to
      the device still works alongside the touch sticks.
- [ ] Remapping any action is possible from a data asset edit alone.

## 4. Omnitrix state machine
- [ ] `Idle` on spawn.
- [ ] `OpenSelection` -> `Selecting`; `CloseSelection` -> `Idle`.
- [ ] `CycleSelection(+1)` wraps 0 -> N-1 -> 0.
- [ ] `RequestTransform` on an empty roster logs a warning and returns false.
- [ ] With a valid alien: `Transforming` for `TransformDuration`, then
      `Transformed`, and the capsule half-height, mesh offset, walk/run speed and
      jump velocity take the alien's values.
- [ ] `RevertToHuman` restores the captured human baseline **exactly**.
- [ ] A transform request while `Recharging` is refused.

## 5. Performance baseline (record, do not promise)
- [ ] PC target: 60 fps at 1080p on a mid-range GPU with Lumen + VSM on.
- [ ] Android target: measure on at least two real devices - one Arm64 mid-range
      and one flagship. Report frame time and thermal throttling over 10 minutes.
- [ ] Record the numbers in `Docs/PERF_BASELINE.md`. Do not publish a figure
      that was not measured on a named device.

## 6. Known gaps at the end of Stage 1
- No skeletal mesh, animation Blueprint or blend space assets ship yet - the
  character is a capsule + camera rig until Stage 3 assets exist.
- Interaction is a log line; the `IInteractable` interface lands in Stage 4.
- No HUD widget is bound; the Omnitrix state is readable but not yet drawn.
- Android performance is unmeasured.
