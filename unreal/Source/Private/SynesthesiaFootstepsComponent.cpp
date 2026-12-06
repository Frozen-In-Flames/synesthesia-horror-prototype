#include "SynesthesiaFootstepsComponent.h"

#include "Camera/CameraComponent.h"
#include "CollisionQueryParams.h"
#include "Components/SceneComponent.h"
#include "Engine/World.h"
#include "GameFramework/Actor.h"
#include "SynesthesiaSubsystem.h"

USynesthesiaFootstepsComponent::USynesthesiaFootstepsComponent()
{
	PrimaryComponentTick.bCanEverTick = true;
}

void USynesthesiaFootstepsComponent::TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction)
{
	Super::TickComponent(DeltaTime, TickType, ThisTickFunction);

	if (!Head)
	{
		Head = GetOwner()->FindComponentByClass<UCameraComponent>();
		if (!Head)
		{
			return;
		}
	}

	const FVector HeadPos = Head->GetComponentLocation();
	const FVector Flat(HeadPos.X, HeadPos.Y, 0.0);

	if (!bHasLastPos)
	{
		LastFlatPos = Flat;
		bHasLastPos = true;
		return;
	}

	const float Moved = static_cast<float>(FVector::Dist(Flat, LastFlatPos));
	LastFlatPos = Flat;

	if (Moved > 50.f)
	{
		return; // teleport or rig snap: stay silent
	}

	const float Speed = Moved / FMath::Max(DeltaTime, 0.0001f);
	if (Speed < MinSpeedCmPerSec)
	{
		return;
	}

	Travelled += Moved;
	if (Travelled < StrideLengthCm)
	{
		return;
	}
	Travelled = 0.f;

	// Find the floor under the head (works with stairs and with any rig).
	double FloorZ = HeadPos.Z - StandingHeightCm;
	FHitResult FloorHit;
	FCollisionQueryParams QueryParams(SCENE_QUERY_STAT(SynFootstepFloor), false, GetOwner());
	const FCollisionObjectQueryParams ObjectParams(ECC_WorldStatic);
	if (GetWorld()->LineTraceSingleByObjectType(FloorHit, HeadPos, HeadPos - FVector(0.0, 0.0, 300.0), ObjectParams, QueryParams))
	{
		FloorZ = FloorHit.ImpactPoint.Z;
	}

	// Physically crouching lowers the head, which makes the step quieter.
	const float HeadHeight = static_cast<float>(HeadPos.Z - FloorZ);
	const float Upright = SynesthesiaMath::InvLerp(StandingHeightCm * 0.55f, StandingHeightCm, HeadHeight);
	const float Pace = SynesthesiaMath::InvLerp(MinSpeedCmPerSec, RunSpeedCmPerSec, Speed);
	const float Loudness = FMath::Lerp(SlowLoudness, RunLoudness, Pace) * FMath::Lerp(CrouchMultiplier, 1.f, Upright);

	const FVector Feet(HeadPos.X, HeadPos.Y, FloorZ);
	USynesthesiaSubsystem::EmitSoundAt(this, Feet, Loudness, PitchHz * FMath::RandRange(0.9f, 1.15f), ESynesthesiaSource::Footstep);
}
