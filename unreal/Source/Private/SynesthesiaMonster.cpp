#include "SynesthesiaMonster.h"

#include "AIController.h"
#include "Camera/PlayerCameraManager.h"
#include "Components/CapsuleComponent.h"
#include "Engine/World.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "Kismet/GameplayStatics.h"
#include "Navigation/PathFollowingComponent.h"
#include "NavigationSystem.h"

ASynesthesiaMonster::ASynesthesiaMonster()
{
	PrimaryActorTick.bCanEverTick = true;

	AIControllerClass = AAIController::StaticClass();
	AutoPossessAI = EAutoPossessAI::PlacedInWorldOrSpawned;

	bUseControllerRotationYaw = false;
	GetCharacterMovement()->bOrientRotationToMovement = true;
	GetCharacterMovement()->RotationRate = FRotator(0.f, 360.f, 0.f);
	GetCharacterMovement()->MaxWalkSpeed = WanderSpeed;
}

void ASynesthesiaMonster::BeginPlay()
{
	Super::BeginPlay();

	LastPos = GetActorLocation();
	NextGrowlTime = GetWorld()->GetTimeSeconds() + FMath::RandRange(GrowlIntervalMin, GrowlIntervalMax);

	if (USynesthesiaSubsystem* Bus = GetWorld()->GetSubsystem<USynesthesiaSubsystem>())
	{
		Bus->OnSound.AddDynamic(this, &ASynesthesiaMonster::HandleSound);
	}

	StartWander();
}

void ASynesthesiaMonster::EndPlay(const EEndPlayReason::Type EndPlayReason)
{
	if (UWorld* World = GetWorld())
	{
		if (USynesthesiaSubsystem* Bus = World->GetSubsystem<USynesthesiaSubsystem>())
		{
			Bus->OnSound.RemoveDynamic(this, &ASynesthesiaMonster::HandleSound);
		}
	}

	Super::EndPlay(EndPlayReason);
}

AAIController* ASynesthesiaMonster::GetAI() const
{
	return Cast<AAIController>(GetController());
}

void ASynesthesiaMonster::HandleSound(const FSynesthesiaSound& Sound)
{
	if (bCaught || Sound.Source == ESynesthesiaSource::Monster)
	{
		return; // it never hears itself
	}

	AAIController* AI = GetAI();
	UNavigationSystemV1* Nav = UNavigationSystemV1::GetCurrent(GetWorld());
	if (!AI || !Nav)
	{
		return;
	}

	const float Distance = static_cast<float>(FVector::Dist(GetActorLocation(), Sound.Location));
	const float Heard = Sound.Loudness * (1.f - Distance / HearingRangeCm);
	if (Heard < HearThreshold)
	{
		return;
	}

	// Don't let a faint tap pull it away from something much louder.
	if (State == ESynMonsterState::Investigate && Heard < HeardScore * 0.5f)
	{
		return;
	}

	FNavLocation Target;
	if (!Nav->ProjectPointToNavigation(Sound.Location, Target, FVector(300.0, 300.0, 500.0)))
	{
		return;
	}

	HeardScore = Heard;
	State = ESynMonsterState::Investigate;
	GetCharacterMovement()->MaxWalkSpeed = InvestigateSpeed;
	AI->MoveToLocation(Target.Location, 50.f);
}

void ASynesthesiaMonster::Tick(float DeltaSeconds)
{
	Super::Tick(DeltaSeconds);

	if (bCaught)
	{
		return;
	}

	switch (State)
	{
	case ESynMonsterState::Wander:
		if (HasArrived())
		{
			StartWander();
		}
		break;

	case ESynMonsterState::Investigate:
		if (HasArrived())
		{
			State = ESynMonsterState::Listen;
			ListenTimer = ListenTime;
			HeardScore = 0.f;
			if (AAIController* AI = GetAI())
			{
				AI->StopMovement(); // dead silent: no footsteps while it listens
			}
		}
		break;

	case ESynMonsterState::Listen:
		ListenTimer -= DeltaSeconds;
		if (ListenTimer <= 0.f)
		{
			StartWander();
		}
		break;
	}

	EmitOwnNoise();
	CheckForPlayer();
}

bool ASynesthesiaMonster::HasArrived() const
{
	const AAIController* AI = GetAI();
	return !AI || AI->GetMoveStatus() == EPathFollowingStatus::Idle;
}

void ASynesthesiaMonster::StartWander()
{
	State = ESynMonsterState::Wander;
	GetCharacterMovement()->MaxWalkSpeed = WanderSpeed;

	AAIController* AI = GetAI();
	UNavigationSystemV1* Nav = UNavigationSystemV1::GetCurrent(GetWorld());
	if (!AI || !Nav)
	{
		return;
	}

	FNavLocation Destination;
	if (Nav->GetRandomReachablePointInRadius(GetActorLocation(), WanderRadiusCm, Destination))
	{
		AI->MoveToLocation(Destination.Location, 50.f);
	}
}

void ASynesthesiaMonster::EmitOwnNoise()
{
	const FVector Pos = GetActorLocation();
	Travelled += static_cast<float>(FVector::Dist(Pos, LastPos));
	LastPos = Pos;

	if (Travelled >= StrideLengthCm)
	{
		Travelled = 0.f;

		const FVector Feet = Pos - FVector(0.0, 0.0, GetCapsuleComponent()->GetScaledCapsuleHalfHeight());
		const float Pace = SynesthesiaMath::InvLerp(WanderSpeed * 0.5f, InvestigateSpeed, static_cast<float>(GetVelocity().Size()));
		USynesthesiaSubsystem::EmitSoundAt(this, Feet, StepLoudness * FMath::Lerp(0.5f, 1.f, Pace), StepPitchHz, ESynesthesiaSource::Monster);
	}

	const double Now = GetWorld()->GetTimeSeconds();
	if (Now >= NextGrowlTime)
	{
		NextGrowlTime = Now + FMath::RandRange(GrowlIntervalMin, GrowlIntervalMax);
		USynesthesiaSubsystem::EmitSoundAt(this, Pos + FVector(0.0, 0.0, 150.0), GrowlLoudness, GrowlPitchHz, ESynesthesiaSource::Monster);
	}
}

void ASynesthesiaMonster::CheckForPlayer()
{
	const APlayerCameraManager* Camera = UGameplayStatics::GetPlayerCameraManager(this, 0);
	if (!Camera)
	{
		return;
	}

	FVector Offset = Camera->GetCameraLocation() - GetActorLocation();
	Offset.Z = 0.0; // head height should not count as distance
	if (Offset.SizeSquared() > FMath::Square(CatchDistanceCm))
	{
		return;
	}

	bCaught = true;
	if (AAIController* AI = GetAI())
	{
		AI->StopMovement();
	}
	OnCaughtPlayer.Broadcast();
}
