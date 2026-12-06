// Synesthesia VR (Unreal) - the shared sound bus.
// Anything that makes noise calls EmitSound / EmitSoundAt. Anything that cares about noise
// (the manager that draws it, the monster that hears it) binds to OnSound.

#pragma once

#include "CoreMinimal.h"
#include "Subsystems/WorldSubsystem.h"
#include "SynesthesiaSubsystem.generated.h"

UENUM(BlueprintType)
enum class ESynesthesiaSource : uint8
{
	Player,
	Voice,
	Footstep,
	Impact,
	Monster,
	Environment
};

/** One thing that made noise. */
USTRUCT(BlueprintType)
struct FSynesthesiaSound
{
	GENERATED_BODY()

	/** World position in cm. */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Synesthesia")
	FVector Location = FVector::ZeroVector;

	/** 0..1. Drives how far the wave travels and how far the monster can hear it. */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Synesthesia")
	float Loudness = 0.f;

	/** Rough dominant frequency. Decides color, ring thickness and ripple fineness. */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Synesthesia")
	float PitchHz = 200.f;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Synesthesia")
	ESynesthesiaSource Source = ESynesthesiaSource::Environment;
};

DECLARE_DYNAMIC_MULTICAST_DELEGATE_OneParam(FSynesthesiaSoundSignature, const FSynesthesiaSound&, Sound);

namespace SynesthesiaMath
{
	/** 0 when V <= A, 1 when V >= B. */
	FORCEINLINE float InvLerp(float A, float B, float V)
	{
		return FMath::Clamp((V - A) / FMath::Max(B - A, KINDA_SMALL_NUMBER), 0.f, 1.f);
	}
}

/** World-level sound bus. One per world, created automatically. */
UCLASS()
class USynesthesiaSubsystem : public UWorldSubsystem
{
	GENERATED_BODY()

public:
	/** Fired for every sound. Bind from C++ (AddDynamic) or Blueprint (Assign). */
	UPROPERTY(BlueprintAssignable, Category = "Synesthesia")
	FSynesthesiaSoundSignature OnSound;

	/** Emit a sound when you already hold the subsystem. */
	UFUNCTION(BlueprintCallable, Category = "Synesthesia")
	void EmitSound(FVector Location, float Loudness, float PitchHz, ESynesthesiaSource Source);

	/** Emit a sound from anywhere (Blueprints: "Emit Sound At"). */
	UFUNCTION(BlueprintCallable, Category = "Synesthesia", meta = (WorldContext = "WorldContextObject"))
	static void EmitSoundAt(const UObject* WorldContextObject, FVector Location, float Loudness, float PitchHz, ESynesthesiaSource Source = ESynesthesiaSource::Environment);
};
