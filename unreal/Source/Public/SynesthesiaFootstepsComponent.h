// Synesthesia VR (Unreal) - makes the player audible.
// Add to your VR pawn. Each stride emits a sound: faster = louder, physically crouching = quieter.
// Works with any rig: it just tracks the pawn's Camera component (the VR template's VRCamera).

#pragma once

#include "CoreMinimal.h"
#include "Components/ActorComponent.h"
#include "SynesthesiaFootstepsComponent.generated.h"

class USceneComponent;

UCLASS(ClassGroup = (Synesthesia), meta = (BlueprintSpawnableComponent))
class USynesthesiaFootstepsComponent : public UActorComponent
{
	GENERATED_BODY()

public:
	USynesthesiaFootstepsComponent();

	/** Head to track. Leave empty to auto-use the first Camera component on the owner. */
	UPROPERTY(BlueprintReadWrite, Category = "Synesthesia")
	TObjectPtr<USceneComponent> Head;

	/** Head height above the floor when standing upright (cm). */
	UPROPERTY(EditAnywhere, Category = "Synesthesia", meta = (ClampMin = "50"))
	float StandingHeightCm = 160.f;

	/** Distance travelled per step (cm). */
	UPROPERTY(EditAnywhere, Category = "Stride", meta = (ClampMin = "10"))
	float StrideLengthCm = 75.f;

	/** Slower than this (cm/s) counts as head sway and stays silent. */
	UPROPERTY(EditAnywhere, Category = "Stride")
	float MinSpeedCmPerSec = 30.f;

	/** Speed (cm/s) that counts as running. */
	UPROPERTY(EditAnywhere, Category = "Stride")
	float RunSpeedCmPerSec = 300.f;

	UPROPERTY(EditAnywhere, Category = "Sound", meta = (ClampMin = "0", ClampMax = "1"))
	float SlowLoudness = 0.15f;

	UPROPERTY(EditAnywhere, Category = "Sound", meta = (ClampMin = "0", ClampMax = "1"))
	float RunLoudness = 0.8f;

	/** Loudness multiplier when fully crouched. */
	UPROPERTY(EditAnywhere, Category = "Sound", meta = (ClampMin = "0.1", ClampMax = "1"))
	float CrouchMultiplier = 0.35f;

	UPROPERTY(EditAnywhere, Category = "Sound")
	float PitchHz = 150.f;

	virtual void TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction) override;

private:
	FVector LastFlatPos = FVector::ZeroVector;
	float Travelled = 0.f;
	bool bHasLastPos = false;
};
