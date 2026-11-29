# Synesthesia VR Horror Prototype

A drop-in file set for a fresh Unity project: a VR horror prototype in which sound is the only thing that reveals the world, and a blind monster hunts by the same sounds the player sees. This repository contains the seven source files only (six C# scripts and one shader). It is not a complete Unity project; the setup guide below assembles it into one.

All code lives in the `SynesthesiaVR` namespace.

## Core loop

The core loop is in place: every noise in the game becomes color, and the monster hunts by those same noises. Anything that makes noise calls `SoundBus.Emit(...)` (in SoundBus.cs). SynesthesiaPulseManager turns each noise into an expanding wave that SoundSurface.shader paints onto the world. Pitch sets the color, ring thickness and ripple fineness, so a low rumble is thick violet or crimson bands and a shriek is thin icy filigree. Loudness sets how far the wave reaches. MonsterHearing listens to the same events, so the player sees exactly what the monster hears. Physically crouching, whispering into the Quest mic, and throwing an ImpactSound object to distract it all work from this one system.

## Files

| File | What it does |
| --- | --- |
| `SoundBus.cs` | The hub. Defines the `SoundEvent` struct (position, loudness 0..1, pitch in Hz, source) and the `SoundSource` enum, and exposes the static `SoundBus.Emit(...)` method plus the `SoundBus.OnSound` event that every listener subscribes to. |
| `SynesthesiaPulseManager.cs` | Turns each `SoundEvent` into an expanding color wave: maps pitch (log scale) to color via a gradient, ring width, and ripple frequency, and loudness to travel distance and intensity. Feeds up to 12 simultaneous pulses to the shader as global arrays every frame. Put exactly one in the scene. |
| `SoundSurface.shader` | URP unlit shader (`SynesthesiaVR/SoundSurface`). Surfaces stay near black until a wave sweeps over them; renders the wave front, a rippled afterglow trail, and a rim boost so silhouettes read in the dark. |
| `MonsterHearing.cs` | The blind predator. Requires a `NavMeshAgent` on the same object and a baked NavMesh. Wanders until a `SoundBus` event arrives loud enough at its position, investigates the loudest noise, then stands still and listens. Its own footsteps and growls are emitted through the same bus (tagged `SoundSource.Monster`, which it ignores) so the player can see it coming. Fires the `onCaughtPlayer` UnityEvent when it gets within catch distance of the player. |
| `PlayerFootsteps.cs` | Makes the player audible: emits a footstep per stride, louder with speed, quieter when the player physically crouches (head height against a floor reference). Needs only the head transform, so it works with any VR rig. |
| `MicVoiceEmitter.cs` | Turns the player's real voice into in-game sound: samples the microphone, applies an RMS noise gate, estimates pitch from the zero-crossing rate, and emits a `Voice` event at the head. On Android (Quest) it requests microphone permission first. Headphones are recommended so game audio does not feed back into the mic. |
| `ImpactSound.cs` | Put on any rigidbody object: collisions above a minimum speed emit an `Impact` event whose loudness scales with impact speed. Each object has its own pitch (its "note", and therefore its color), so throwable objects work as distractions. |

## Setup guide

1. Create a Unity project from the Universal 3D (URP) template and switch the platform to Android.
2. In XR Plug-in Management, enable OpenXR on the Android tab with Meta Quest Support and the Oculus Touch Controller Profile, then run Project Validation and Fix All.
3. Install XR Interaction Toolkit (its Starter Assets include an XR Origin) and AI Navigation.
4. Drop the files in this repository into the project's `Assets` folder. (Unity generates the `.meta` files on first import.)
5. Make a material from `SynesthesiaVR/SoundSurface` and put it on all level geometry.
6. Delete the directional light and set Environment Lighting intensity to 0, so only sound reveals anything. Give your hand models a dim unlit material so you can find them.
7. On an empty GameObject, add `SynesthesiaPulseManager`, `PlayerFootsteps` (Main Camera as head, XR Origin as floor reference), and `MicVoiceEmitter`.
8. Bake a NavMesh, then put `MonsterHearing` and a `NavMeshAgent` on a capsule with the same material. Hook `onCaughtPlayer` to your game-over.
9. For a throwable, make a cube with a `Rigidbody`, `XRGrabInteractable`, and `ImpactSound`.

## Verification status

- The six C# scripts pass a syntax and cross-reference compile check (compiled with the .NET SDK against the Unity API surface they use, on both the desktop/editor and `UNITY_ANDROID` code paths): 0 errors. Cross-checks confirm the wiring described above: the manager and the monster both subscribe to the same `SoundBus` event, the shader's pulse count matches the manager's (12), and the shader global names match the manager's property IDs.
- The shader was reviewed but not compiled; shader compilation requires the Unity Editor with URP installed.
- The file set has not yet been imported into a live Unity project or run in an editor. A Unity 6000.0.64f1 editor is present in the test environment, but it has no active license entitlement, so the import test is pending a Unity sign-in.

## License

Apache-2.0. See `LICENSE`.
