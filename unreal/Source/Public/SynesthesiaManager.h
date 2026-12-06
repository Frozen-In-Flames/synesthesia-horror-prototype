// Synesthesia VR (Unreal) - the chromesthesia engine.
//
// Turns every sound on the bus into an expanding wave of color. The waves reach the material
// through a tiny float texture (25 x 1 RGBA32F) that is rewritten every frame:
//   texel 0            : x = number of live waves
//   texel 1 + 2*i      : xyz = wave origin (cm), w = current radius (cm)
//   texel 2 + 2*i      : x = pitch 0..1, y = max radius (cm), z = intensity
// SoundSurface_CustomNode.hlsl reads it back. Place ONE of these actor in the level.

#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "SynesthesiaSubsystem.h"
#include "SynesthesiaManager.generated.h"

class UMaterialInstanceDynamic;
class UMaterialInterface;
class UTexture2D;

/** One expanding wave (CPU side only). */
struct FSynPulse
{
	bool bAlive = false;
	FVector Origin = FVector::ZeroVector;
	float Age = 0.f;
	float Life = 1.f;
	float MaxRadius = 1.f;
	float Pitch01 = 0.f;
	float Intensity = 1.f;
};

UCLASS()
class ASynesthesiaManager : public AActor
{
	GENERATED_BODY()

public:
	ASynesthesiaManager();

	/** Number of simultaneous waves. MUST match MAX_PULSES / TEX_WIDTH in the material's Custom node. */
	static constexpr int32 MaxPulses = 12;
	static constexpr int32 TexWidth = 1 + 2 * MaxPulses;

	/** Your M_SoundSurface material (the one with the Custom node). Every mesh using it is switched to one shared instance at BeginPlay. */
	UPROPERTY(EditAnywhere, Category = "Synesthesia")
	TObjectPtr<UMaterialInterface> SurfaceMaterial;

	/** Name of the Texture Object Parameter inside that material. */
	UPROPERTY(EditAnywhere, Category = "Synesthesia")
	FName PulseTextureParameter = TEXT("PulseData");

	/** Switch every mesh in the level that uses SurfaceMaterial to the shared instance. Turn off if you call ApplyToActor yourself. */
	UPROPERTY(EditAnywhere, Category = "Synesthesia")
	bool bAutoApplyToAllMeshes = true;

	/** Slower than real sound so you can watch it travel. */
	UPROPERTY(EditAnywhere, Category = "Wave", meta = (ClampMin = "1"))
	float WaveSpeedCmPerSec = 700.f;

	/** How far a loudness-1 sound reaches. */
	UPROPERTY(EditAnywhere, Category = "Wave", meta = (ClampMin = "1"))
	float CmPerLoudness = 1400.f;

	/** Even a whisper reveals this much. */
	UPROPERTY(EditAnywhere, Category = "Wave", meta = (ClampMin = "1"))
	float MinRadiusCm = 150.f;

	/** Pitches at or below this map to the start of the palette (violet). */
	UPROPERTY(EditAnywhere, Category = "Pitch", meta = (ClampMin = "1"))
	float LowPitchHz = 80.f;

	/** Pitches at or above this map to the end of the palette (icy white-blue). */
	UPROPERTY(EditAnywhere, Category = "Pitch", meta = (ClampMin = "2"))
	float HighPitchHz = 2500.f;

	UPROPERTY(EditAnywhere, Category = "Intensity")
	float QuietIntensity = 0.5f;

	UPROPERTY(EditAnywhere, Category = "Intensity")
	float LoudIntensity = 1.4f;

	/** > 0: emit a random test sound in front of the player every N seconds. Handy for checking the material. */
	UPROPERTY(EditAnywhere, Category = "Debug", meta = (ClampMin = "0"))
	float DebugPulseInterval = 0.f;

	/** Switch all SurfaceMaterial slots on this actor's meshes to the shared instance. Call for actors spawned after BeginPlay. */
	UFUNCTION(BlueprintCallable, Category = "Synesthesia")
	void ApplyToActor(AActor* Actor);

protected:
	virtual void BeginPlay() override;
	virtual void EndPlay(const EEndPlayReason::Type EndPlayReason) override;
	virtual void Tick(float DeltaSeconds) override;

private:
	UFUNCTION()
	void HandleSound(const FSynesthesiaSound& Sound);

	void UploadTexels();

	TArray<FSynPulse> Pulses;
	TArray<FLinearColor> Texels;
	int32 LastUploadedCount = -1;
	float DebugTimer = 0.f;

	UPROPERTY(Transient)
	TObjectPtr<UTexture2D> PulseTexture;

	UPROPERTY(Transient)
	TObjectPtr<UMaterialInstanceDynamic> SharedMID;
};
