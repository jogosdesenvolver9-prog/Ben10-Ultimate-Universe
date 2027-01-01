# OMNITRIX AR — Mobile Web Experience

An installable, camera-based mobile web experience in the existing BEN 10 fan-project repository. The Unreal Engine project remains untouched; this experience lives in its own folder.

## What is implemented

- Live camera preview using the browser's camera permission flow (front and rear camera selection).
- Local MediaPipe Tasks Vision inference: Hand Landmarker for 21 hand points and optional Pose Landmarker Lite for elbow/wrist context.
- A filtered wrist estimate attached to the detected hand and forearm direction, with automatic short-term loss hold and reacquisition.
- Procedural Three.js 3D watch geometry with five distinct shells, metal materials, emissive core, rotating selector, pulse effect and mechanical details.
- Ten original procedural alien meshes with distinct materials and silhouette features. The catalogue only contains these ten implemented models.
- A separate 3D alien preview that can be rotated by dragging; it does not pause camera tracking.
- Gesture interactions: pinch opens the alien catalogue; holding a closed fist initiates transformation. On-screen touch controls remain available.
- Transformation state machine, transformation/revert flow, normal recharge timer and Master Control override.
- Configurable secret-code table, one-time redemption, profile persistence, synthetic interface audio and manual wrist placement fallback.
- PWA manifest and app-shell service worker. Camera and inference stay on the device; no video or image is uploaded by this app.

## Run locally

Requirements: Node.js 22.12+ and npm.

```bash
cd OmnitrixAR
npm install
npm test
npm run dev
```

Open the Vite HTTPS/local development URL on a supported browser. Camera access requires a secure context (HTTPS or localhost). Allow camera permission, place one hand in frame, and wait for the green wrist-lock status.

## Build

```bash
npm install
npm test
npm run build
```

The production web bundle is generated in `dist/`. The GitHub Actions workflow runs these same tests and build steps on pushes to the AR feature branch and uploads `dist/` as a workflow artifact.

## Install on Android

Deploy the contents of `dist/` to an HTTPS static host (for example, GitHub Pages after enabling Pages for the repository). Open the HTTPS URL in Chrome on Android and use the browser's **Install app** / **Add to Home screen** action. This is a PWA, not a native APK or AAB.

## Controls

- **Pinch thumb + index:** open the alien catalogue; pinch again while that catalogue is open to transform.
- **Closed fist (hold):** trigger transformation.
- **Transform button:** transform / revert.
- **Devices:** swap the 3D Omnitrix shell while the camera loop continues.
- **Aliens:** filter, search, select and rotate a 3D preview.
- **Secret Codes:** redeem `MASTER-10` for Master Control or `OMNI-PRIME` for Prime Energy feedback.
- **Manual pin:** if camera tracking is unavailable, enable manual placement and drag the 3D watch to the wrist location in the camera view.

## Technical boundaries — read before treating this as a native AR app

- The wrist is estimated from MediaPipe hand landmarks; optional pose landmarks add elbow direction. This is camera-space compositing over a live preview, not an ARCore world-locked object with depth/occlusion or a native Unreal AR session.
- Hand/Pose inference models and the MediaPipe WebAssembly runtime are downloaded from Google's model/CDN endpoints on first use. An internet connection is needed to initialize inference unless the browser already has those resources cached.
- The model is a procedural original design, not a scan of a physical watch. The ten creature meshes are original stylized fan-project geometry, not official production models.
- Camera performance, detection quality, mirroring, lighting and fit vary by Android device. The project uses one hand and a lightweight pose model to reduce load. Manual placement is provided as a fallback, not represented as automatic tracking.
- No APK build is produced by this workflow. It validates and packages the PWA bundle only.

## Intellectual property

Unofficial fan-made technical experience. BEN 10, its characters and marks belong to their respective rights holders. This repository does not include official character art, models, audio, logos or other unlicensed franchise assets. Use only assets you own or are licensed to distribute.

## Versions and upstream references

- MediaPipe Tasks Vision Web setup: https://developers.google.com/edge/mediapipe/solutions/setup_web
- MediaPipe Hand Landmarker: https://developers.google.com/edge/mediapipe/solutions/vision/hand_landmarker
- Three.js: https://threejs.org/
- Vite: https://vite.dev/
