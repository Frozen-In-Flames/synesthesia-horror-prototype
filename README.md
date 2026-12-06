# Synesthesia Horror Prototype

A VR horror prototype in which sound is the only thing that reveals the world, and a blind monster hunts by the same sounds the player sees.

This repository is the whole project, kept as one repo with a separate part per game engine. The Unity part is in `unity/` and the Unreal part is in `unreal/`; a Godot part will be added beside them in its own top-level directory when it is built.

## Core loop

The core loop is in place: every noise in the game becomes color, and the monster hunts by those same noises. Anything that makes noise calls `SoundBus.Emit(...)` (in SoundBus.cs). SynesthesiaPulseManager turns each noise into an expanding wave that SoundSurface.shader paints onto the world. Pitch sets the color, ring thickness and ripple fineness, so a low rumble is thick violet or crimson bands and a shriek is thin icy filigree. Loudness sets how far the wave reaches. MonsterHearing listens to the same events, so the player sees exactly what the monster hears. Physically crouching, whispering into the Quest mic, and throwing an ImpactSound object to distract it all work from this one system.

## Engine parts

| Part | Status |
| --- | --- |
| [`unity/`](unity/) | Included: drop-in file set (six C# scripts and one shader), below, plus a complete editor project in [`unity/project/`](unity/project/) with a playable demo scene builder and automated tests (see the test run and the v0.2.0 section). |
| [`unreal/`](unreal/) | Included (v0.3.0): drop-in C++ source set for Unreal Engine 5 (six classes, twelve source files) plus the HLSL body for the surface material's Custom node, below. Checked by full read against the Unity design; not yet compiled in an editor (see the Unreal verification status). |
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

### Playable demo and automated tests (v0.2.0)

v0.2.0 turns the file set into a playable game loop and adds the automated tests the v0.1.0 run was missing. Everything new lives in the editor project in `unity/project/`, under `Assets/Demo/`, `Assets/Editor/` and `Assets/Tests/`, in a separate `SynesthesiaDemo` namespace. Aries's seven files are untouched (see the verification notes below for their hashes), and everything new is built on their public APIs exactly as published: `SoundBus.Emit` and `SoundBus.OnSound`, the `SoundEvent` fields, `MonsterHearing.onCaughtPlayer`, and the serialized fields the original test scene already wired through `SerializedObject`.

**The demo loop.** `Assets/Editor/DemoSceneBuilder.cs` adds a menu item, **Synesthesia Demo > Build Demo Scene**, that deterministically builds `Assets/Scenes/DemoScene.unity` and registers it in Build Settings: the same dark 16 x 12 m room as the test scene, every surface on a `SoundSurface` material, with a door on the east wall. The player rig carries `PlayerFootsteps` and `MicVoiceEmitter`, plus two demo components: `DemoPlayerController` (desktop WASD and mouse look, Shift to run, hold Ctrl or C to crouch; crouching lowers the real head height, which is what `PlayerFootsteps` reads, so the quiet-crouch mechanic is the game's own) and `DemoThrower` (F picks up and throws the nearest `ImpactSound` object, the desktop stand-in for a grab interactable). Three throwables with different pitches (glass 1800 Hz, metal 900 Hz, wood 300 Hz) are placed around the room. `DemoGame` runs the loop:

- **Lose:** the monster catches you. `MonsterHearing.onCaughtPlayer` is wired to `DemoGame`, which shows the caught banner and the run's noise stats.
- **Win:** the quiet exit. Stand in the doorway zone and fill a 3 second hold timer without making a sound louder than 0.25. `DemoGame` watches every player-caused `SoundBus` event, and a loud one resets the timer to zero, which is the whole game in one rule, because the monster hunts the same sounds the timer fears.
- **Restart:** R reloads the scene from any state.

**The HUD.** `NoiseMeterHUD` (on a Canvas in the demo scene, all UI built in code) subscribes to the same bus and makes the synesthesia legible to a first-time player: a feed of the most recent sounds as chips colored by `NoisePalette`, which mirrors the pulse manager's pitch-to-color gradient so a chip has the same color as the wave that sound paints on the walls; a "your last noise" loudness bar that decays over two seconds; the exit progress bar while you stand in the doorway; and the objective line and end-of-game banners.

**Tests.** `Assets/Tests/` holds Unity Test Framework tests (the project now depends on `com.unity.test-framework` 1.6.0 and `com.unity.ugui` 2.0.0): five EditMode tests cover `SoundBus` publish/subscribe behavior (delivery, loudness clamping, unsubscribing, multiple subscribers, emitting with no listeners), and six PlayMode tests cover the hearing rules and the demo loop. The PlayMode hearing tests build a small arena at runtime with a baked NavMesh and assert the threshold math in `MonsterHearing`'s own defaults: a loudness-1 impact at the frozen player's feet ends in a catch (the November 29 manual proof, encoded as a test), a sound that arrives below the 0.1 threshold is ignored, and a full-loudness event tagged `Monster` is ignored. The two demo-scene PlayMode tests load `DemoScene` and assert the quiet exit completes with no loud sound, and that a repeated loud impact at the player's feet ends in `DemoGame`'s Caught state.

**Run it.** Open `unity/project/` in Unity 6000.0.64f1, run **Synesthesia Demo > Build Demo Scene** once, open `Assets/Scenes/DemoScene.unity` and press Play. Click the Game view to capture the mouse. On a Quest build the XR rig drives the head instead; disable `DemoPlayerController` and `DemoThrower` there (they are desktop input only) and keep everything else. Run the tests from the Test Runner window (Window > General > Test Runner) after building the demo scene, because the demo-scene PlayMode tests load it from Build Settings.

**Verification status for v0.2.0 (read this before trusting the demo).** The Unity editor binary (6000.0.64f1) is present on the build machine used for this release, but its Unity Personal license no longer validates there: the licensing client's log reports a legacy machine-binding mismatch, the machine identity changed since the v0.1.0 run, and reactivating the license is a Unity account sign-in that only the account holder can do. The editor was therefore never opened for v0.2.0, and the following are **UNPROVEN in this release**: building `DemoScene` with the builder, running any of the eleven tests, playing the demo loop, and (unchanged from v0.1.0) play on a Quest headset. What was verified instead is a static compile check: every C# source in the project (Aries's six scripts, the demo code, both scene builders, the automation and showcase tooling, and all eleven tests) was compiled with the Roslyn compiler bundled in the Unity install, against Unity 6000.0.64f1's own module assemblies and the project's compiled package assemblies (URP, AI Navigation, uGUI, Test Framework, NUnit). Five compilations, covering the desktop runtime path, the `UNITY_ANDROID` path (the Quest microphone permission code), the editor path, and both test assemblies, each finished with 0 errors. That proves the code type-checks against the real Unity API surface; it does not prove any of it runs, and the release notes say so again. Aries's seven files were md5-verified byte-identical to the v0.1.0 commit (1927b1e) before and after this work; their hashes are listed in the v0.2.0 release notes.

### Verification status

- The six C# scripts compile in the real Unity Editor (Unity 6000.0.64f1, URP 17.0.4, XR Interaction Toolkit 3.0.3, OpenXR 1.14.3, AI Navigation 2.0.4): batchmode import and compile finished with exit 0 and 0 C# errors, and `SoundSurface.shader` imported with no shader errors. An earlier static check (the .NET SDK against the Unity API surface, on both the desktop/editor and `UNITY_ANDROID` code paths) also passed with 0 errors, and cross-checks confirm the wiring described above: the manager and the monster both subscribe to the same `SoundBus` event, the shader's pulse count matches the manager's (12), and the shader global names match the manager's property IDs.
- The file set was then run in the editor in a purpose-built test scene: the shader rendered expanding color waves on the room geometry, and `MonsterHearing` heard the same `SoundBus` events, investigated them, and caught the player, firing `onCaughtPlayer`. Details and video below.

### Editor test run (November 29, 2026)

The complete test project is in [`unity/project/`](unity/project/) (open it with Unity 6000.0.64f1; the scene is `Assets/Scenes/TestScene.unity`). It was assembled by `Assets/Editor/TestSceneBuilder.cs` and driven in Play mode by `Assets/TestHarness/PulseShowcase.cs` and `Assets/Editor/PlayAutomation.cs`. Those three files are test tooling, not game code.

The scene is an enclosed 16 x 12 m room with 3.5 m walls, a ceiling, three floor-to-ceiling pillars and two crates, every surface on a material from `SynesthesiaVR/SoundSurface`, with no lights and black ambient, matching the setup guide above. A NavMesh is baked over the floor. The monster is a capsule with a `NavMeshAgent` and `MonsterHearing`. A plain camera at 1.6 m stands in for the XR Origin and the player; `PlayerFootsteps` and `MicVoiceEmitter` are not used in this scene.

The showcase emits a scripted sequence through `SoundBus.Emit`: a 60 Hz rumble at loudness 1.0 in the far corner, six 150 Hz footsteps at 0.55 crossing the room, a 2400 Hz shriek at 0.28 beside the monster, and a 400 Hz impact at loudness 1.0 at the player's feet. The camera does not move. The monster investigated the sounds, and after the impact it closed the distance (about 5.1 m to 3.0 m in two seconds) and caught the player at 14.99 s, firing `onCaughtPlayer`.

**Video:** [synesthesia-shader-test-run.mp4](https://github.com/Frozen-In-Flames/synesthesia-horror-prototype/releases/download/v0.1.0/synesthesia-shader-test-run.mp4) (26 s, also attached to the v0.1.0 release, with screenshots). The video is a screen recording of the editor Play session, cropped to the Game view. The observed colors match the pitch mapping in `SynesthesiaPulseManager`: violet for the 60 Hz rumble, crimson for the 150 Hz footsteps, and orange with fine trailing ripples for the 400 Hz impact.

**Screenshots from the same run** (frames of the editor Play session; the video and all three images are attached to both the v0.1.0 and v0.2.0 releases):

![Violet wave from the 60 Hz rumble at the far corner](https://github.com/Frozen-In-Flames/synesthesia-horror-prototype/releases/download/v0.1.0/screenshot-rumble-violet-wave.png)

*Violet wave: the 60 Hz rumble expanding across the floor and walls.*

![Orange wave with trailing ripples from the 400 Hz impact at the player's feet](https://github.com/Frozen-In-Flames/synesthesia-horror-prototype/releases/download/v0.1.0/screenshot-impact-orange-wave.png)

*Orange wave: the 400 Hz impact at the player's feet, with fine trailing ripples.*

![The monster investigating the sounds, lit crimson by the 150 Hz footsteps](https://github.com/Frozen-In-Flames/synesthesia-horror-prototype/releases/download/v0.1.0/screenshot-monster-investigating.png)

*The monster investigating, lit crimson by the 150 Hz footsteps crossing the room.*

**Audio disclosure:** the test environment has no usable live audio capture, so the soundtrack was post-mixed. The showcase synthesizes each scripted sound in code, plays it in the scene at the same position and moment as its `SoundBus` event, and exports the clips; the video soundtrack is those same clips placed at the logged emit timestamps, with volume set by each event's loudness. The monster's own runtime footsteps and growls appear in the video as pulses but are not part of the audio mix.

**Still unproven:** play on a Quest headset (this test used a desktop editor, a plain camera instead of the XR rig, and a software renderer), and assembly by hand in a fresh project following the setup guide.

## Unreal part (v0.3.0)

The Unreal part in [`unreal/`](unreal/) is the same design as the Unity part, written against Unreal Engine 5.x APIs in C++: every noise becomes a colored wave painted onto the world, and the monster hunts using the very same noises. It is a drop-in source set for a C++ project, not a plugin and not a complete project. The full setup guide (modules to add in `Build.cs`, how to build the `M_SoundSurface` material around the Custom node, and level setup) is in [`unreal/README.md`](unreal/README.md).

### Files

| File | What it does |
| --- | --- |
| `unreal/Source/Public/SynesthesiaSubsystem.h` and `Private/SynesthesiaSubsystem.cpp` | The sound bus, a world subsystem. Anything that makes noise calls `EmitSound` in C++ or the static `EmitSoundAt` from Blueprints ("Emit Sound At"); listeners bind to the `OnSound` delegate. Carries the `FSynesthesiaSound` struct (location, loudness 0..1, pitch in Hz, source) and the `ESynesthesiaSource` enum. |
| `unreal/Source/Public/SynesthesiaManager.h` and `Private/SynesthesiaManager.cpp` | The chromesthesia engine actor. Turns each bus sound into an expanding wave and feeds up to 12 simultaneous pulses to the material through a 25 x 1 RGBA32F texture rewritten each frame: pitch on a log scale (80 to 2500 Hz) sets color, ring width, and ripple fineness; loudness sets travel distance and intensity. Place exactly one in the level. |
| `unreal/Material/SoundSurface_CustomNode.hlsl` | The body of the Custom node in the `M_SoundSurface` material (Unlit, Opaque, full precision on mobile). Surfaces stay near black until a wave sweeps over them; renders the wave front, a rippled afterglow trail, and a rim boost so silhouettes read in the dark. Its `MAX_PULSES` (12) and `TEX_WIDTH` (25) constants match the manager. |
| `unreal/Source/Public/SynesthesiaMonster.h` and `Private/SynesthesiaMonster.cpp` | The blind predator, an `ACharacter` driven by an `AAIController` over a NavMesh. Wanders until a bus sound arrives loud enough at its position (default threshold 0.1 after distance falloff), investigates the loudest noise, then stands still and listens. Its own footsteps and growls are emitted through the same bus tagged `ESynesthesiaSource::Monster`, which it ignores, so the player can see it coming. Broadcasts `OnCaughtPlayer` when it gets within catch distance (default 100 cm) of the player camera. |
| `unreal/Source/Public/SynesthesiaFootstepsComponent.h` and `Private/SynesthesiaFootstepsComponent.cpp` | Makes the player audible: one footstep per stride, louder with speed, quieter when the player physically crouches (head height measured against a traced floor). Tracks the pawn's camera component, so it works with any VR rig, and stays silent on teleports or rig snaps. |
| `unreal/Source/Public/SynesthesiaMicComponent.h` and `Private/SynesthesiaMicComponent.cpp` | Optional. Turns the player's real voice into in-game sound: captures the microphone with the Audio Capture plugin, applies an RMS noise gate on the game thread from audio-thread peaks, estimates pitch from the zero-crossing rate, and emits a `Voice` sound at the head. On Android (Quest) it requests the `RECORD_AUDIO` permission first. Headphones are recommended so game audio does not feed back into the mic. |
| `unreal/Source/Public/SynesthesiaImpactComponent.h` and `Private/SynesthesiaImpactComponent.cpp` | Put on a physics-simulating mesh actor (the mesh must be the root): hits above a minimum impact speed emit an `Impact` sound whose loudness scales with impact speed (normal impulse divided by mass), with a cooldown so rolling objects do not spam. Each object has its own pitch (its "note", and therefore its color: cloth about 150, wood about 300, metal about 900, glass about 1800 Hz), so throwable objects work as distractions. |

### Unreal verification status

**Checked by full read (December 5, 2026).** Every file was read end to end and checked against the Unity part's design: the class set maps one to one onto the Unity file set, the manager and HLSL constants agree (12 pulses, 25 texels), the hearing threshold, catch distance, material pitches, and crouch, mic, and impact behavior match the Unity originals, and the files as received are byte-identical to the files in this release (checksums verified at import). The part's own README states its limits plainly: waves pass through walls, only meshes present at BeginPlay are switched to the shared material instance automatically, and mic pitch is a zero-crossing estimate.

**Still unproven:** compilation in an Unreal editor (the source was written without being compiled in the editor, and no Unreal Engine is available in the environment that assembled this release, so no build, editor test run, or Quest play of the Unreal part has happened yet), and assembly by hand in a fresh project following the setup guide. The first editor build is the test that settles both.

**Active constraint (December 6, 2026).** The first editor build is blocked by Epic's licensing gate, not by this source and not by the build setup. Unreal Engine licensing has one gate and Epic controls it; there is no alternative supplier when the entitlement pipeline fails. The build machine is ready and costs $0: a Windows 11 virtual machine in Microsoft Azure on trial credit, with Visual Studio Build Tools 2022 and Legendary 0.21.1 installed and verified, and Legendary authenticated to the author's Epic account. The entitlement is missing server-side: verified December 6, 2026, the account's library holds 63 plugins and assets and zero engine versions, the Unreal Engine EULA has never been presented to the account in the Launcher or on the web, and Epic's own EULA acceptance endpoint returned HTTP 403 to the account's authenticated token. Epic has the defect on its own record as issue UE-413749: Epic's Bug-Reporter account posted on November 12, 2026 in forum thread 2849561, "The status of UE-413749 changed to 'Needs Triage'. We are routing this to the appropriate team for investigation." A formal request to correct the account's entitlement record was filed with Epic's privacy team and Data Protection Officer on December 6, 2026. The Azure trial credit that funds the $0 machine expires December 22, 2026, so the delay consumes the window the proof depends on. The compile stays UNPROVEN until Epic restores the entitlement and the engine can be installed; the constraint and its owner are recorded here so the gap is attributed to the licensing defect that causes it. The full record, including the timeline, the obstacle log, and the antitrust analysis, is in [docs/THE-GATE-RECORD.md](docs/THE-GATE-RECORD.md).

## License

Apache-2.0. See `LICENSE`.
