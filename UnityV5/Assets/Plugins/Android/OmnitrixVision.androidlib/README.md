# Native MediaPipe bridge

This Android Library Project is compiled into the Unity Android app. It receives downscaled RGBA CPU camera frames from AR Foundation, runs MediaPipe Tasks Vision Hand Landmarker in LIVE_STREAM mode, and returns the 21 normalized landmarks to C#.

The Gradle task downloads the official hand_landmarker.task asset into this module during the first Android build. The model is then packaged inside the app; runtime camera processing does not call a web service.

Dependency version is pinned to MediaPipe Tasks Vision 1.2.2. The model source is the official Google MediaPipe model storage URL. The library requires Android API 28 or newer.

This plugin must be built on Android. In Unity Editor and non-Android targets the bridge explicitly reports unavailable; it does not simulate hand tracking.
