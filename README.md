# Synesthesia Horror Prototype

A VR horror prototype in which sound is the only thing that reveals the world, and a blind monster hunts by the same sounds the player sees.

This repository is the whole project, kept as one repo with a separate part per game engine. The Unity part is in `unity/` now; Unreal and Godot parts will be added beside it in their own top-level directories as they are built.

## Core loop

The core loop is in place: every noise in the game becomes color, and the monster hunts by those same noises. Anything that makes noise calls `SoundBus.Emit(...)` (in SoundBus.cs). SynesthesiaPulseManager turns each noise into an expanding wave that SoundSurface.shader paints onto the world. Pitch sets the color, ring thickness and ripple fineness, so a low rumble is thick violet or crimson bands and a shriek is thin icy filigree. Loudness sets how far the wave reaches. MonsterHearing listens to the same events, so the player sees exactly what the monster hears. Physically crouching, whispering into the Quest mic, and throwing an ImpactSound object to distract it all work from this one system.

## Engine parts

| Part | Status |
| --- | --- |
| [`unity/`](unity/) | Included: drop-in file set (six C# scripts and one shader), below, plus a complete editor test project in [`unity/project/`](unity/project/) (see the test run). |
| Unreal | Not yet added. |
| Godot | Not yet added. |

## Unity part

The Unity part is a drop-in file set for a fresh Unity project, not a complete project. All code lives in the `SynesthesiaVR` namespace.

### Files

| File | What it does |
| --- | --- |
| `unity/SoundBus.cs` | The hub. Defines the `SoundEvent` struct (position, loudness 0..1, pitch in Hz, source) and the `SoundSource` enum, and exposes the static `SoundBus.Emit(...)` method plus the `SoundBus.OnSound` event that every listener subscribes to. |
| `unity/SynesthesiaPulseManager.cs` | Turns each `SoundEvent` into an expanding color wave: maps pitch (log scale) to color via a gradient, ring width, and ripple frequency, and loudness to travel distance and intensity. Feeds up to 12 simultaneous pulses to the shader as global arrays every frame. Put exactly one in the scene. |
| `unity/SoundSurface.shader` | URP unlit shader (`SynesthesiaVR/SoundSurface`). Surfaces stay near black until a wave sweeps over them; renders the wave front, a rippled afterglow trail, and a rim boost so silhouettes read in the dark. |
| `unity/MonsterHearing.cs` | The blind predator. Requires a `NavMeshAgent` on the same object and a baked NavMesh. Wanders until a `SoundBus` event arrives loud enough at its position, investigates the loudest noise, then stands still and listens. Its own footsteps and growls are emitted through the same bus (tagged `SoundSource.Monster`, which it ignores) so the player can see it coming. Fires the `onCaughtPlayer` UnityEvent when it gets within catch distance of the player. |
| `unity/PlayerFootsteps.cs` | Makes the player audible: emits a footstep per stride, louder with speed, quieter when the player physically crouches (head height against a floor reference). Needs only the head transform, so it works with any VR rig. |
| `unity/MicVoiceEmitter.cs` | Turns the player's real voice into in-game sound: samples the microphone, applies an RMS noise gate, estimates pitch from the zero-crossing rate, and emits a `Voice` event at the head. On Android (Quest) it requests microphone permission first. Headphones are recommended so game audio does not feed back into the mic. |
| `unity/ImpactSound.cs` | Put on any rigidbody object: collisions above a minimum speed emit an `Impact` event whose loudness scales with impact speed. Each object has its own pitch (its "note", and therefore its color), so throwable objects work as distractions. |

### Setup guide

1. Create a Unity project from the Universal 3D (URP) template and switch the platform to Android.
2. In XR Plug-in Management, enable OpenXR on the Android tab with Meta Quest Support and the Oculus Touch Controller Profile, then run Project Validation and Fix All.
3. Install XR Interaction Toolkit (its Starter Assets include an XR Origin) and AI Navigation.
4. Drop the files from `unity/` into the project's `Assets` folder. (Unity generates the `.meta` files on first import.)
5. Make a material from `SynesthesiaVR/SoundSurface` and put it on all level geometry.
6. Delete the directional light and set Environment Lighting intensity to 0, so only sound reveals anything. Give your hand models a dim unlit material so you can find them.
7. On an empty GameObject, add `SynesthesiaPulseManager`, `PlayerFootsteps` (Main Camera as head, XR Origin as floor reference), and `MicVoiceEmitter`.
8. Bake a NavMesh, then put `MonsterHearing` and a `NavMeshAgent` on a capsule with the same material. Hook `onCaughtPlayer` to your game-over.
9. For a throwable, make a cube with a `Rigidbody`, `XRGrabInteractable`, and `ImpactSound`.

### Verification status

- The six C# scripts compile in the real Unity Editor (Unity 6000.0.64f1, URP 17.0.4, XR Interaction Toolkit 3.0.3, OpenXR 1.14.3, AI Navigation 2.0.4): batchmode import and compile finished with exit 0 and 0 C# errors, and `SoundSurface.shader` imported with no shader errors. An earlier static check (the .NET SDK against the Unity API surface, on both the desktop/editor and `UNITY_ANDROID` code paths) also passed with 0 errors, and cross-checks confirm the wiring described above: the manager and the monster both subscribe to the same `SoundBus` event, the shader's pulse count matches the manager's (12), and the shader global names match the manager's property IDs.
- The file set was then run in the editor in a purpose-built test scene: the shader rendered expanding color waves on the room geometry, and `MonsterHearing` heard the same `SoundBus` events, investigated them, and caught the player, firing `onCaughtPlayer`. Details and video below.

### Editor test run (November 29, 2026)

The complete test project is in [`unity/project/`](unity/project/) (open it with Unity 6000.0.64f1; the scene is `Assets/Scenes/TestScene.unity`). It was assembled by `Assets/Editor/TestSceneBuilder.cs` and driven in Play mode by `Assets/TestHarness/PulseShowcase.cs` and `Assets/Editor/PlayAutomation.cs`. Those three files are test tooling, not game code.

The scene is an enclosed 16 x 12 m room with 3.5 m walls, a ceiling, three floor-to-ceiling pillars and two crates, every surface on a material from `SynesthesiaVR/SoundSurface`, with no lights and black ambient, matching the setup guide above. A NavMesh is baked over the floor. The monster is a capsule with a `NavMeshAgent` and `MonsterHearing`. A plain camera at 1.6 m stands in for the XR Origin and the player; `PlayerFootsteps` and `MicVoiceEmitter` are not used in this scene.

The showcase emits a scripted sequence through `SoundBus.Emit`: a 60 Hz rumble at loudness 1.0 in the far corner, six 150 Hz footsteps at 0.55 crossing the room, a 2400 Hz shriek at 0.28 beside the monster, and a 400 Hz impact at loudness 1.0 at the player's feet. The camera does not move. The monster investigated the sounds, and after the impact it closed the distance (about 5.1 m to 3.0 m in two seconds) and caught the player at 14.99 s, firing `onCaughtPlayer`.

**Video:** [synesthesia-shader-test-run.mp4](https://github.com/Frozen-In-Flames/synesthesia-horror-prototype/releases/download/v0.1.0/synesthesia-shader-test-run.mp4) (26 s, also attached to the v0.1.0 release, with screenshots). The video is a screen recording of the editor Play session, cropped to the Game view. The observed colors match the pitch mapping in `SynesthesiaPulseManager`: violet for the 60 Hz rumble, crimson for the 150 Hz footsteps, and orange with fine trailing ripples for the 400 Hz impact.

**Audio disclosure:** the test environment has no usable live audio capture, so the soundtrack was post-mixed. The showcase synthesizes each scripted sound in code, plays it in the scene at the same position and moment as its `SoundBus` event, and exports the clips; the video soundtrack is those same clips placed at the logged emit timestamps, with volume set by each event's loudness. The monster's own runtime footsteps and growls appear in the video as pulses but are not part of the audio mix.

**Still unproven:** play on a Quest headset (this test used a desktop editor, a plain camera instead of the XR rig, and a software renderer), and assembly by hand in a fresh project following the setup guide.

## License

Apache-2.0. See `LICENSE`.
