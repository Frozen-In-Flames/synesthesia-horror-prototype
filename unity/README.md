# Unity part

The six C# scripts and the `SoundSurface.shader` in this directory are a drop-in file set for a fresh Unity project (URP template, Android, OpenXR). They are not a complete Unity project on their own.

The full description, file-by-file notes, and the assembly/setup guide are in the [root README](../README.md#unity-part).

Since v0.2.0, the complete editor project in [`project/`](project/) also contains a playable demo built around this file set (a demo scene builder under `Assets/Editor/`, demo game code under `Assets/Demo/`, and Unity Test Framework tests under `Assets/Tests/`). The seven files in this directory are unchanged; the demo is built on their public APIs. See the "Playable demo and automated tests" section of the root README, including its verification notes: the v0.2.0 demo code is statically compile-verified, and its in-editor run is still unproven.
