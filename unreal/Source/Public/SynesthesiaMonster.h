// Synesthesia VR (Unreal) - a blind predator.
// It reacts ONLY to the sounds on the bus - the same ones the player sees as color.
// Stand still and it loses you; panic and it finds you.
//
// Needs a NavMeshBoundsVolume in the level. Make a Blueprint from this class and give it a mesh.

#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Character.h"
#include "SynesthesiaSubsystem.h"
#include "SynesthesiaMonster.generated.h"

class AAIController;

DECLARE_DYNAMIC_MULTICAST_DELEGATE(FSynMonsterCaughtPlayerSignature);

enum class ESynMonsterState : uint8
{
	Wander,
	Investigate,
	Listen
};

UCLASS()
class ASynesthesiaMonster : public ACharacter
{
	GENERATED_BODY()

public:
	ASynesthesiaMonster();

	/** How far a loudness-1 sound carries (cm). */
	UPROPERTY(EditAnywhere, Category = "Hearing", meta = (ClampMin = "1"))
	float HearingRangeCm = 1600.f;

	/** Sounds that arrive quieter than this are ignored. */
	UPROPERTY(EditAnywhere, Category = "Hearing", meta = (ClampMin = "0", ClampMax = "1"))
	float HearThreshold = 0.1f;

	/** Stands perfectly still, ears open, after reaching a noise (seconds). */
	UPROPERTY(EditAnywhere, Category = "Hearing")
	float ListenTime = 3.5f;

	UPROPERTY(EditAnywhere, Category = "Movement")
	float WanderSpeed = 120.f;

	UPROPERTY(EditAnywhere, Category = "Movement")
	float InvestigateSpeed = 320.f;

	UPROPERTY(EditAnywhere, Category = "Movement")
	float WanderRadiusCm = 1200.f;

	/** Its own noise is how you see it coming. */
	UPROPERTY(EditAnywhere, Category = "Own Noise")
	float StrideLengthCm = 140.f;

	UPROPERTY(EditAnywhere, Category = "Own Noise")
	float StepLoudness = 0.5f;

	UPROPERTY(EditAnywhere, Category = "Own Noise")
	float StepPitchHz = 70.f;

	UPROPERTY(EditAnywhere, Category = "Own Noise")
	float GrowlLoudness = 0.8f;

	UPROPERTY(EditAnywhere, Category = "Own Noise")
	float GrowlPitchHz = 55.f;

	UPROPERTY(EditAnywhere, Category = "Own Noise")
	float GrowlIntervalMin = 8.f;

	UPROPERTY(EditAnywhere, Category = "Own Noise")
	float GrowlIntervalMax = 16.f;

	/** Horizontal distance (cm) at which it catches you. */
	UPROPERTY(EditAnywhere, Category = "Catch")
	float CatchDistanceCm = 100.f;

	/** Hook your fade-out / level reload up here. */
	UPROPERTY(BlueprintAssignable, Category = "Synesthesia")
	FSynMonsterCaughtPlayerSignature OnCaughtPlayer;

protected:
	virtual void BeginPlay() override;
	virtual void EndPlay(const EEndPlayReason::Type EndPlayReason) override;
	virtual void Tick(float DeltaSeconds) override;

private:
	UFUNCTION()
	void HandleSound(const FSynesthesiaSound& Sound);

	AAIController* GetAI() const;
	bool HasArrived() const;
	void StartWander();
	void EmitOwnNoise();
	void CheckForPlayer();

	ESynMonsterState State = ESynMonsterState::Wander;
	float HeardScore = 0.f;
	float ListenTimer = 0.f;
	float Travelled = 0.f;
	double NextGrowlTime = 0.0;
	FVector LastPos = FVector::ZeroVector;
	bool bCaught = false;
};
