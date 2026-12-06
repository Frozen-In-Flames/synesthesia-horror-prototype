// Synesthesia VR (Unreal) - physical objects that make noise when they hit something.
// Add to a physics-simulating mesh actor (the mesh must be the root component).
// Grab it, throw it, pull the monster away from you.

#pragma once

#include "CoreMinimal.h"
#include "Components/ActorComponent.h"
#include "Engine/EngineTypes.h"
#include "SynesthesiaImpactComponent.generated.h"

class UPrimitiveComponent;

UCLASS(ClassGroup = (Synesthesia), meta = (BlueprintSpawnableComponent))
class USynesthesiaImpactComponent : public UActorComponent
{
	GENERATED_BODY()

public:
	/** The object's "note" - also its color. Cloth ~150, wood ~300, metal ~900, glass ~1800. */
	UPROPERTY(EditAnywhere, Category = "Synesthesia")
	float PitchHz = 400.f;

	/** Softer bumps (cm/s) stay silent. */
	UPROPERTY(EditAnywhere, Category = "Synesthesia")
	float MinImpactSpeedCmPerSec = 60.f;

	/** About 650 cm/s of impact speed gives full loudness. */
	UPROPERTY(EditAnywhere, Category = "Synesthesia")
	float LoudnessPerCmPerSec = 0.0015f;

	/** Stops rolling objects from spamming (seconds). */
	UPROPERTY(EditAnywhere, Category = "Synesthesia")
	float Cooldown = 0.12f;

protected:
	virtual void BeginPlay() override;
	virtual void EndPlay(const EEndPlayReason::Type EndPlayReason) override;

private:
	UFUNCTION()
	void HandleHit(UPrimitiveComponent* HitComponent, AActor* OtherActor, UPrimitiveComponent* OtherComponent, FVector NormalImpulse, const FHitResult& Hit);

	TWeakObjectPtr<UPrimitiveComponent> BoundBody;
	double LastEmitTime = -10.0;
};
