#include "SynesthesiaManager.h"

#include "Camera/PlayerCameraManager.h"
#include "Components/MeshComponent.h"
#include "Components/SceneComponent.h"
#include "Engine/Texture2D.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "Kismet/GameplayStatics.h"
#include "Materials/Material.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Materials/MaterialInterface.h"

ASynesthesiaManager::ASynesthesiaManager()
{
	PrimaryActorTick.bCanEverTick = true;
	RootComponent = CreateDefaultSubobject<USceneComponent>(TEXT("Root"));
}

void ASynesthesiaManager::BeginPlay()
{
	Super::BeginPlay();

	Pulses.SetNum(MaxPulses);
	Texels.SetNumZeroed(TexWidth);

	if (USynesthesiaSubsystem* Bus = GetWorld()->GetSubsystem<USynesthesiaSubsystem>())
	{
		Bus->OnSound.AddDynamic(this, &ASynesthesiaManager::HandleSound);
	}

	if (!SurfaceMaterial)
	{
		UE_LOG(LogTemp, Warning, TEXT("SynesthesiaManager: SurfaceMaterial is not set, so nothing will be drawn."));
		return;
	}

	// A tiny float texture that carries the waves to the material every frame.
	PulseTexture = UTexture2D::CreateTransient(TexWidth, 1, PF_A32B32G32R32F);
	if (!PulseTexture)
	{
		UE_LOG(LogTemp, Error, TEXT("SynesthesiaManager: could not create the pulse texture."));
		return;
	}
	PulseTexture->Filter = TF_Nearest;
	PulseTexture->SRGB = false;
	PulseTexture->AddressX = TA_Clamp;
	PulseTexture->AddressY = TA_Clamp;
	PulseTexture->NeverStream = true;
	PulseTexture->UpdateResource();

	// One shared material instance for the whole level, so the data is effectively global.
	SharedMID = UMaterialInstanceDynamic::Create(SurfaceMaterial, this);
	SharedMID->SetTextureParameterValue(PulseTextureParameter, PulseTexture);

	if (bAutoApplyToAllMeshes)
	{
		for (TActorIterator<AActor> It(GetWorld()); It; ++It)
		{
			ApplyToActor(*It);
		}
	}
}

void ASynesthesiaManager::EndPlay(const EEndPlayReason::Type EndPlayReason)
{
	if (UWorld* World = GetWorld())
	{
		if (USynesthesiaSubsystem* Bus = World->GetSubsystem<USynesthesiaSubsystem>())
		{
			Bus->OnSound.RemoveDynamic(this, &ASynesthesiaManager::HandleSound);
		}
	}

	Super::EndPlay(EndPlayReason);
}

void ASynesthesiaManager::ApplyToActor(AActor* Actor)
{
	if (!Actor || !SharedMID || !SurfaceMaterial)
	{
		return;
	}

	const UMaterial* BaseMaterial = SurfaceMaterial->GetBaseMaterial();

	TArray<UMeshComponent*> Meshes;
	Actor->GetComponents<UMeshComponent>(Meshes);

	for (UMeshComponent* Mesh : Meshes)
	{
		const int32 NumMaterials = Mesh->GetNumMaterials();
		for (int32 Index = 0; Index < NumMaterials; ++Index)
		{
			UMaterialInterface* Current = Mesh->GetMaterial(Index);
			if (Current && Current != SharedMID && Current->GetBaseMaterial() == BaseMaterial)
			{
				Mesh->SetMaterial(Index, SharedMID);
			}
		}
	}
}

void ASynesthesiaManager::HandleSound(const FSynesthesiaSound& Sound)
{
	if (Pulses.Num() == 0)
	{
		return; // BeginPlay has not run yet
	}

	// Use a free slot if there is one, otherwise steal the wave that is closest to dying.
	int32 Slot = 0;
	float FurthestAlong = -1.f;
	for (int32 Index = 0; Index < Pulses.Num(); ++Index)
	{
		if (!Pulses[Index].bAlive)
		{
			Slot = Index;
			break;
		}

		const float Progress = Pulses[Index].Age / Pulses[Index].Life;
		if (Progress > FurthestAlong)
		{
			FurthestAlong = Progress;
			Slot = Index;
		}
	}

	// Pitch on a log scale (that is how we hear it): 0 = lowest, 1 = highest.
	const float Pitch01 = SynesthesiaMath::InvLerp(
		FMath::Loge(LowPitchHz), FMath::Loge(HighPitchHz), FMath::Loge(FMath::Max(Sound.PitchHz, 1.f)));

	const float Radius = FMath::Max(MinRadiusCm, Sound.Loudness * CmPerLoudness);

	FSynPulse& Pulse = Pulses[Slot];
	Pulse.bAlive = true;
	Pulse.Origin = Sound.Location;
	Pulse.Age = 0.f;
	Pulse.Life = Radius / FMath::Max(WaveSpeedCmPerSec, 1.f);
	Pulse.MaxRadius = Radius;
	Pulse.Pitch01 = Pitch01;
	Pulse.Intensity = FMath::Lerp(QuietIntensity, LoudIntensity, Sound.Loudness);
}

void ASynesthesiaManager::Tick(float DeltaSeconds)
{
	Super::Tick(DeltaSeconds);

	// Optional self-test: a random sound a few meters in front of you every N seconds.
	if (DebugPulseInterval > 0.f)
	{
		DebugTimer += DeltaSeconds;
		if (DebugTimer >= DebugPulseInterval)
		{
			DebugTimer = 0.f;
			if (const APlayerCameraManager* Camera = UGameplayStatics::GetPlayerCameraManager(this, 0))
			{
				FSynesthesiaSound Test;
				Test.Location = Camera->GetCameraLocation() + Camera->GetCameraRotation().Vector() * 300.0;
				Test.Loudness = FMath::FRandRange(0.4f, 1.f);
				Test.PitchHz = FMath::Exp(FMath::FRandRange(FMath::Loge(60.f), FMath::Loge(2500.f)));
				HandleSound(Test);
			}
		}
	}

	if (!PulseTexture)
	{
		return;
	}

	FMemory::Memzero(Texels.GetData(), static_cast<SIZE_T>(Texels.Num()) * sizeof(FLinearColor));

	int32 Count = 0;
	for (FSynPulse& Pulse : Pulses)
	{
		if (!Pulse.bAlive)
		{
			continue;
		}

		Pulse.Age += DeltaSeconds;
		if (Pulse.Age >= Pulse.Life)
		{
			Pulse.bAlive = false;
			continue;
		}

		const float Radius = Pulse.Age * WaveSpeedCmPerSec;
		Texels[1 + Count * 2] = FLinearColor(
			static_cast<float>(Pulse.Origin.X), static_cast<float>(Pulse.Origin.Y), static_cast<float>(Pulse.Origin.Z), Radius);
		Texels[2 + Count * 2] = FLinearColor(Pulse.Pitch01, Pulse.MaxRadius, Pulse.Intensity, 0.f);
		++Count;
	}
	Texels[0] = FLinearColor(static_cast<float>(Count), 0.f, 0.f, 0.f);

	// Nothing alive now and nothing alive last time: skip the (comparatively costly) upload.
	if (Count == 0 && LastUploadedCount == 0)
	{
		return;
	}
	LastUploadedCount = Count;

	UploadTexels();
}

void ASynesthesiaManager::UploadTexels()
{
	FTexturePlatformData* PlatformData = PulseTexture->GetPlatformData();
	if (!PlatformData || PlatformData->Mips.Num() == 0)
	{
		return;
	}

	FTexture2DMipMap& Mip = PlatformData->Mips[0];
	void* Dest = Mip.BulkData.Lock(LOCK_READ_WRITE);
	FMemory::Memcpy(Dest, Texels.GetData(), static_cast<SIZE_T>(Texels.Num()) * sizeof(FLinearColor));
	Mip.BulkData.Unlock();

	PulseTexture->UpdateResource();
}
