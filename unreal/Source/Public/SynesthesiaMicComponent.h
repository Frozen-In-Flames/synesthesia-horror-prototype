// Synesthesia VR (Unreal) - your real voice becomes sound in the game.
// A whisper is a faint ripple; a scream lights up the room - and the monster hears it.
//
// OPTIONAL. Needs the "Audio Capture" plugin. On Quest (Android) it asks for microphone
// permission the first time. Headphones recommended, otherwise the game's own audio can
// feed back into the mic.

#pragma once

#include "CoreMinimal.h"
#include "Components/ActorComponent.h"
#include "SynesthesiaMicComponent.generated.h"

class UAudioCapture;
class UCameraComponent;
struct FSynMicShared;

UCLASS(ClassGroup = (Synesthesia), meta = (BlueprintSpawnableComponent))
class USynesthesiaMicComponent : public UActorComponent
{
	GENERATED_BODY()

public:
	USynesthesiaMicComponent();

	/** Input level (RMS) below this counts as silence. */
	UPROPERTY(EditAnywhere, Category = "Synesthesia", meta = (ClampMin = "0"))
	float NoiseGate = 0.01f;

	/** Raise this if your mic is quiet. */
	UPROPERTY(EditAnywhere, Category = "Synesthesia", meta = (ClampMin = "0"))
	float Sensitivity = 12.f;

	/** Seconds between waves while you keep making noise. */
	UPROPERTY(EditAnywhere, Category = "Synesthesia", meta = (ClampMin = "0.02"))
	float EmitInterval = 0.2f;

protected:
	virtual void BeginPlay() override;
	virtual void EndPlay(const EEndPlayReason::Type EndPlayReason) override;
	virtual void TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction) override;

private:
	void StartCapture();
	void StopCapture();

	UPROPERTY(Transient)
	TObjectPtr<UAudioCapture> Capture;

	UPROPERTY(Transient)
	TObjectPtr<UCameraComponent> HeadCamera;

	/** Data shared with the audio thread (defined in the .cpp). */
	TSharedPtr<FSynMicShared, ESPMode::ThreadSafe> Shared;

	bool bWaitingForPermission = false;
	float PermissionWaitTime = 0.f;
	double NextEmitTime = 0.0;
};
