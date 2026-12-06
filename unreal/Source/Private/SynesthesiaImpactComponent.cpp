#include "SynesthesiaImpactComponent.h"

#include "Components/PrimitiveComponent.h"
#include "Engine/World.h"
#include "GameFramework/Actor.h"
#include "SynesthesiaSubsystem.h"

void USynesthesiaImpactComponent::BeginPlay()
{
	Super::BeginPlay();

	UPrimitiveComponent* Body = Cast<UPrimitiveComponent>(GetOwner()->GetRootComponent());
	if (!Body)
	{
		UE_LOG(LogTemp, Warning, TEXT("SynesthesiaImpact: the owner's root component must be a mesh or collision component."));
		return;
	}

	Body->SetNotifyRigidBodyCollision(true); // "Simulation Generates Hit Events"
	Body->OnComponentHit.AddDynamic(this, &USynesthesiaImpactComponent::HandleHit);
	BoundBody = Body;
}

void USynesthesiaImpactComponent::EndPlay(const EEndPlayReason::Type EndPlayReason)
{
	if (UPrimitiveComponent* Body = BoundBody.Get())
	{
		Body->OnComponentHit.RemoveDynamic(this, &USynesthesiaImpactComponent::HandleHit);
	}
	BoundBody.Reset();

	Super::EndPlay(EndPlayReason);
}

void USynesthesiaImpactComponent::HandleHit(UPrimitiveComponent* HitComponent, AActor* OtherActor, UPrimitiveComponent* OtherComponent, FVector NormalImpulse, const FHitResult& Hit)
{
	const double Now = GetWorld()->GetTimeSeconds();
	if (Now - LastEmitTime < Cooldown)
	{
		return;
	}

	// Impulse divided by mass = change in velocity along the contact normal (cm/s).
	const float Mass = FMath::Max(HitComponent ? HitComponent->GetMass() : 1.f, 0.01f);
	const float ImpactSpeed = static_cast<float>(NormalImpulse.Size()) / Mass;
	if (ImpactSpeed < MinImpactSpeedCmPerSec)
	{
		return;
	}

	LastEmitTime = Now;
	USynesthesiaSubsystem::EmitSoundAt(this, Hit.ImpactPoint, ImpactSpeed * LoudnessPerCmPerSec, PitchHz, ESynesthesiaSource::Impact);
}
