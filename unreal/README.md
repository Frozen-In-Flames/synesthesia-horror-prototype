# Synesthesia VR - Unreal Engine 5 (C++)

Same design as the Unity starter: every noise becomes a colored wave painted onto the world, and the monster hunts using the very same noises. Written against UE 5.x APIs. It was not compiled in the editor while writing, so if the build complains, send the error back and it gets fixed.

## What's inside

| Piece | What it does |
|---|---|
| `SynesthesiaSubsystem` | The sound bus. Emit from C++ or from Blueprints ("Emit Sound At"). |
| `SynesthesiaManager` | Actor. Turns sounds into expanding waves and feeds them to the material. |
| `SynesthesiaFootstepsComponent` | On your VR pawn. Strides make noise; physically crouching makes you quieter. |
| `SynesthesiaMicComponent` | Optional. Your real voice makes noise. |
| `SynesthesiaImpactComponent` | On throwable physics objects. |
| `SynesthesiaMonster` | Character that only reacts to the same sounds. |
| `Material/SoundSurface_CustomNode.hlsl` | Code for the Custom node in the surface material. |

## 1. Add the code

1. Copy `Source/Public/*` and `Source/Private/*` into your game module (`Source/<YourProject>/Public` and `.../Private`). Blueprint-only project? Use Tools > New C++ Class once to turn it into a C++ project, close the editor, then copy the files.
2. In `<YourProject>.Build.cs`, add these modules:

```csharp
PublicDependencyModuleNames.AddRange(new string[] {
    "Core", "CoreUObject", "Engine", "InputCore",
    "AIModule", "NavigationSystem",
    "AudioMixer", "AudioCapture"          // only needed for the mic component
});

if (Target.Platform == UnrealTargetPlatform.Android)
{
    PrivateDependencyModuleNames.Add("AndroidPermission");   // mic permission prompt on Quest
}
```

3. Edit > Plugins: enable **Audio Capture** (mic only) and, for Android, **Android Runtime Permission** (search "permission").
4. Project Settings > Platforms > Android > Extra Permissions: add `android.permission.RECORD_AUDIO`.
5. Regenerate project files and build.

The mic is optional. To drop it, delete `SynesthesiaMicComponent.*` and remove the AudioMixer / AudioCapture / AndroidPermission lines.

## 2. Build the surface material (the one part that can't ship as code)

1. Content Browser > Add > Material. Name it `M_SoundSurface` and open it.
2. In Details: **Shading Model = Unlit**, **Blend Mode = Opaque**, and under Mobile tick **Use Full Precision** (world-space math falls apart at half precision on Quest).
3. Add four nodes:
   - **Texture Object Parameter** named `PulseData`. Pick any texture as its default; if the editor complains about the sampler type, set it to match that texture. The real texture is created at runtime.
   - **Absolute World Position**
   - **PixelNormalWS**
   - **CameraVector**
4. Add a **Custom** node. Set Output Type to `CMOT Float 3`. Add four inputs named exactly `PulseData`, `WorldPos`, `WorldNormal`, `ViewDir`. Paste the contents of `SoundSurface_CustomNode.hlsl` into Code, then connect:
   - Texture Object Parameter (Texture Object pin) -> `PulseData`
   - Absolute World Position -> `WorldPos`
   - PixelNormalWS -> `WorldNormal`
   - CameraVector -> `ViewDir`
5. Custom node output -> **Emissive Color**. Apply and save.
6. Put `M_SoundSurface` on your level meshes and on the monster's mesh. A Material Instance of it also works.

## 3. Set up the level

1. Drop a **SynesthesiaManager** actor into the level and set **Surface Material** to `M_SoundSurface`. To check the pipeline, set **Debug Pulse Interval** to 2 and press Play: colored waves should sweep the room every two seconds. Set it back to 0 afterwards.
2. Add a **NavMeshBoundsVolume** over the walkable area (press P in the viewport to see the nav mesh).
3. Make a Blueprint from `SynesthesiaMonster`. Give it a Skeletal Mesh, set that mesh's material to `M_SoundSurface`, and place it on the nav mesh. Wire **On Caught Player** to your game-over.
4. In your VR pawn Blueprint: Add Component > **Synesthesia Footsteps Component**, and **Synesthesia Mic Component** if you want voice. The footsteps component finds the pawn's Camera component on its own.
5. Throwables: a static mesh actor with Simulate Physics and Simulation Generates Hit Events on, plus **Synesthesia Impact Component** (the mesh must be the root). Make it grabbable the way your VR template does.
6. Fire your own sounds from Blueprints with **Emit Sound At** (door slams, radios, whatever you like).

## Tuning

- **Manager:** Wave Speed, Cm Per Loudness, Min Radius, Low / High Pitch Hz, intensities.
- **HLSL (top of the file):** palette, ring widths, ripple frequencies, afterglow, rim boost.
- **Footsteps:** Stride Length, Crouch Multiplier, Min / Run Speed.
- **Monster:** Hearing Range, Hear Threshold, Listen Time, speeds, its own step and growl noise.

## Notes and limits

- Waves currently pass through walls. Occlusion is a natural next step.
- The wave data reaches the GPU through a 25 x 1 float texture that is rewritten every frame (skipped while nothing is happening). `UpdateResource` is not free; if it ever shows up in a Quest profile, switch to `UpdateTextureRegions` or `UTexture2DDynamic`.
- The number of simultaneous waves is 12. To change it, edit `MaxPulses` in `SynesthesiaManager.h` and `MAX_PULSES` / `TEX_WIDTH` in the HLSL.
- Only meshes that exist at BeginPlay are switched to the shared material instance. Call **Apply To Actor** on the Manager for anything spawned later.
- Mic pitch is a cheap zero-crossing estimate, so it tracks how shrill a sound is rather than true pitch.
- The effect is one unlit material, so it avoids dynamic lights and post-processing, which is what you want on Quest.
