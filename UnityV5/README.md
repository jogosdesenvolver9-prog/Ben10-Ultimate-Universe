# BEN 10 — ULTIMATE OMNITRIX AR
## V5.0.0 · Native Unity / Android / AR Foundation

This folder is the native Unity application. It does not use HTML, CSS, JavaScript, a WebView, or the previous PWA as its game runtime. The existing Unreal Engine project and the earlier web experiment remain separate.

### Pinned engine and packages

- Unity Editor: 6000.3.28f1 (Unity 6.3 LTS line)
- Universal Render Pipeline: 17.3.0
- AR Foundation: 6.3.5
- ARCore XR Plugin: 6.3.5
- XR Plug-in Management: 4.5.0
- Input System: 1.20.2
- MediaPipe Tasks Vision Android: 1.5.0
- Android target API: 36 (Android 16), ARM64, IL2CPP

AR Foundation and ARCore 6.3.5 are released for Unity Editor 6000.3. A supported, Google-certified ARCore Android device and Google Play Services for AR are required for world-tracked camera AR.

### Native features in the codebase

- Native Unity C# runtime with AR Foundation session, AR camera background, ARCore loader configuration and Android camera permission / availability / install checks.
- Android Java MediaPipe Tasks Vision bridge running the hand-landmarker model in LIVE_STREAM mode and returning 21 hand landmarks. The Gradle library task downloads the official model during build so it is packaged in the app; the main application does not call a browser or web service to perform inference.
- Wrist pose estimation from hand landmarks, approximate depth from apparent palm width, smoothing, short tracking-loss hold, and tap-to-place manual fallback.
- Omnitrix state machine with selection, transform, revert, cooldown and Master Control.
- Data-driven device profiles and alien ScriptableObjects. Devices and aliens are blocked until their actual model / animation assets have been reviewed and marked production-ready.
- Per-alien transformation clips, introduction clips, audio, VFX and ability definitions. Ability execution only works when an actual animation + particle effect is assigned.
- Editor menu to configure URP, Android ARCore XR loader, Android settings, data assets and generate the AR scene.
- Build-time audit to stop builds with missing scene, Android architecture, IL2CPP or ARCore-loader configuration.
- EditMode NUnit tests for pure gesture/math helpers.
- Mobile Economy / Balanced / Quality graphics profiles and original synthesized UI feedback tones.

### Asset provenance / honest readiness

The user supplied Omnitrix Ben10.blend (Blender 4.02) in this chat. The binary is deliberately not committed to the public GitHub repository. After downloading this branch, copy the supplied file into:

Assets/Art/Source/Omnitrix Ben10.blend

The source mesh has not been visually inspected, exported or validated in the current environment. Use Tools/export_omnitrix.py with Blender 4.0+ to export it to Assets/Art/Models/Omnitrix_Ben10.fbx, then review scale, origin, geometry, normals, UVs, material links and silhouette in Unity. The bootstrap imports it as a prefab source, but a developer must complete the visual review and mark the corresponding device profile ProductionReady before it is shown on the wrist.

The ten Classic aliens are catalogue metadata seeds. There are zero production-ready alien models in this repository at this point. No generic mesh is passed off as Heatblast, Four Arms, XLR8 or another franchise character. Alien Force, Ultimatrix and Omniverse device profiles remain unavailable until their own generation-specific meshes are supplied and approved. No official Ben 10 character art, audio or models are included.

Use only models, textures, animation clips and sounds that you own or have permission to distribute. The supplied Blender file is a user-provided source, not proof of a license to redistribute it publicly; keep it out of the public GitHub repository.

### Build prerequisites

Install through Unity Hub:

1. Unity Editor 6000.3.28f1.
2. Android Build Support, including Android SDK & NDK Tools (API 36) and OpenJDK.
3. A valid Unity Editor license.
4. Google Play Services for AR on a supported Android test device.

Open the UnityV5 folder as the Unity project. Wait for Package Manager to resolve packages. Run the Editor menu item:

Omnitrix V5 → Initialize Project and Generate AR Scene

This generates Assets/Scenes/OmnitrixAR.unity, the URP renderer and ARCore/XR settings. Review the imported FBX and assigned ScriptableObjects before packaging.

### Generate the native APK

On Windows PowerShell, set UNITY_EDITOR_PATH to the full path of Unity.exe, for example:

$env:UNITY_EDITOR_PATH = "C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe"
.\Build-Android.ps1

Expected output:

Build/Android/BEN10_ULTIMATE_OMNITRIX_V5.0.apk

The script checks Unity's exit code, expected output path and APK size. This repository handoff has not run Unity Editor, Android Gradle packaging or a physical-device test in the current environment. Therefore no APK or Android runtime pass is claimed here.

### Current limitations to test / finish

- Hand position uses 21 hand landmarks and palm-width depth estimation. It is not a full skeletal arm tracker; there is no elbow/forearm pose model in this native pipeline yet.
- The model is composited into the AR camera coordinate view with an estimated depth, not a calibrated body-worn AR anchor. Visual shadows and environment-depth occlusion need device-side shader/material validation.
- The current tracking path uses the ARCore world-facing camera. A simultaneous front-camera mode is not implemented.
- Manual mode places the device at a tapped screen point; it does not keep following the wrist after placement.
- The UI uses native UGUI controls built from code. It is functional scaffolding, not a final art-directed franchise recreation.
- Generated sounds are original synthesized feedback tones. Character-specific voice lines and series audio are not included.
- Alien-specific rigging, animation, VFX and ability clips must be imported individually; catalogue entries stay locked until all required assets are assigned.
- Secret code rewards are stored locally with PlayerPrefs. This is suitable for a local fan-game unlock, not for a secure online economy.
- Device camera performance, plugin packaging, MediaPipe model ABI, ARCore availability, and APK install/launch have to be verified on target Android hardware.

### Static audit

Run with Python 3:

python CI/validate_unity_project.py

The GitHub workflow checks project structure and pinned source configuration. It does not compile Unity or create the APK.
