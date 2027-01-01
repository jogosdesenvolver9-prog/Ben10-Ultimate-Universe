#!/usr/bin/env python3
"""Static source audit for BEN 10 — ULTIMATE OMNITRIX AR V5.0.

This intentionally does not claim to compile C# or produce an Android APK.
Unity compilation requires the Unity Editor and Android Build Support.
"""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REPORT = ROOT / "CI" / "unity-v5-source-audit.json"

REQUIRED = [
    "ProjectSettings/ProjectVersion.txt",
    "Packages/manifest.json",
    "Assets/Scripts/Core/OmnitrixStateMachine.cs",
    "Assets/Scripts/Core/OmnitrixRules.cs",
    "Assets/Scripts/Core/SecretCodeService.cs",
    "Assets/Scripts/Core/OmnitrixAppController.cs",
    "Assets/Scripts/Ar/ArSessionBootstrap.cs",
    "Assets/Scripts/Ar/HandTrackingController.cs",
    "Assets/Scripts/Ar/AndroidMediaPipeBridge.cs",
    "Assets/Scripts/Ar/WristAnchorController.cs",
    "Assets/Scripts/Ar/ManualPlacementInput.cs",
    "Assets/Scripts/Devices/OmnitrixDeviceProfile.cs",
    "Assets/Scripts/Aliens/AlienDefinition.cs",
    "Assets/Scripts/Animation/TransformationDirector.cs",
    "Assets/Scripts/Audio/OmnitrixAudioBus.cs",
    "Assets/Scripts/UI/OmnitrixUIController.cs",
    "Assets/Editor/OmnitrixProjectBootstrap.cs",
    "Assets/Editor/AndroidBuild.cs",
    "Assets/Editor/ProjectAudit.cs",
    "Assets/Plugins/Android/OmnitrixVision.androidlib/build.gradle",
    "Assets/Plugins/Android/OmnitrixVision.androidlib/src/main/java/com/kaikodev/omnitrixvision/OmnitrixHandTracker.java",
    "Assets/Tests/EditMode/OmnitrixRulesTests.cs",
    "Tools/export_omnitrix.py",
]

def main() -> int:
    errors: list[str] = []
    warnings: list[str] = []

    for relative in REQUIRED:
        if not (ROOT / relative).is_file():
            errors.append(f"Missing required file: {relative}")

    project_version = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8")
    match = re.search(r"m_EditorVersion:\s*(\S+)", project_version)
    editor_version = match.group(1) if match else "unknown"
    if not editor_version.startswith("6000.3."):
        errors.append(f"Expected Unity 6000.3 LTS, found {editor_version}")

    manifest = json.loads((ROOT / "Packages/manifest.json").read_text(encoding="utf-8"))
    deps = manifest.get("dependencies", {})
    expected = {
        "com.unity.xr.arfoundation": "6.3.5",
        "com.unity.xr.arcore": "6.3.5",
        "com.unity.xr.management": "4.5.0",
        "com.unity.render-pipelines.universal": "17.3.0",
        "com.unity.inputsystem": "1.20.2",
    }
    for package, version in expected.items():
        if deps.get(package) != version:
            errors.append(f"{package}: expected {version}, found {deps.get(package)}")

    gradle = (ROOT / "Assets/Plugins/Android/OmnitrixVision.androidlib/build.gradle").read_text(encoding="utf-8")
    if "com.google.mediapipe:tasks-vision:1.5.0" not in gradle:
        errors.append("MediaPipe Tasks Vision dependency is not pinned to 1.5.0")
    if "downloadOmnitrixHandModel" not in gradle:
        errors.append("Gradle model packaging task is missing")
    if "compileSdkVersion 36" not in gradle or "targetSdkVersion 36" not in gradle:
        errors.append("Native MediaPipe library must compile and target API 36")

    bridge = (ROOT / "Assets/Plugins/Android/OmnitrixVision.androidlib/src/main/java/com/kaikodev/omnitrixvision/OmnitrixHandTracker.java").read_text(encoding="utf-8")
    for token in ("HandLandmarker", "RunningMode.LIVE_STREAM", "getLatestLandmarks", "landmarks()"):
        if token not in bridge:
            errors.append(f"Native hand tracking bridge missing API token: {token}")

    bootstrap = (ROOT / "Assets/Editor/OmnitrixProjectBootstrap.cs").read_text(encoding="utf-8")
    for token in ("ARSession", "ARCameraManager", "ARCameraBackground", "ARCoreLoader", "AndroidApiLevel36", 'bundleVersion = "5.0.0"'):
        if token not in bootstrap:
            errors.append(f"Unity AR/bootstrap configuration missing: {token}")

    web_files = [
        str(path.relative_to(ROOT))
        for path in ROOT.rglob("*")
        if path.is_file() and path.suffix.lower() in {".html", ".htm", ".css", ".js"}
    ]
    if web_files:
        errors.append("Web files found in Unity project: " + ", ".join(web_files))

    warnings.append("This audit does not compile Unity C#, resolve Android Gradle or execute on ARCore hardware.")
    warnings.append("The uploaded Blender model requires a visual review and FBX export by a developer with Blender.")
    warnings.append("Alien assets are metadata seeds until model, rig, animation, VFX and audio assets are approved.")
    warnings.append("No official franchise models, textures or sounds are bundled; use assets with distribution rights.")

    report = {
        "project": "BEN 10 — ULTIMATE OMNITRIX AR",
        "version": "5.0.0",
        "unityEditor": editor_version,
        "auditType": "static-source-audit",
        "result": "passed" if not errors else "failed",
        "errors": errors,
        "warnings": warnings,
        "requiredFilesChecked": len(REQUIRED),
        "webFilesFound": web_files,
    }
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2, ensure_ascii=False))
    return 0 if not errors else 1

if __name__ == "__main__":
    sys.exit(main())
