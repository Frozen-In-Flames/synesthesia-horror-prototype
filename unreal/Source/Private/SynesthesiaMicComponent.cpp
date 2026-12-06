#include "SynesthesiaMicComponent.h"

#include "AudioCapture.h"
#include "Camera/CameraComponent.h"
#include "Engine/World.h"
#include "GameFramework/Actor.h"
#include "Generators/AudioGenerator.h"
#include "Misc/ScopeLock.h"
#include "SynesthesiaSubsystem.h"

#if PLATFORM_ANDROID
#include "AndroidPermissionFunctionLibrary.h"
#endif

namespace
{
	/** About 20 ms of audio at 48 kHz. */
	constexpr int32 WindowFrames = 1024;
}

/** State shared with the audio thread. It never touches UObjects. */
struct FSynMicShared
{
	// Touched only by the audio thread.
	double SumSquares = 0.0;
	int32 Crossings = 0;
	int32 Frames = 0;
	float Previous = 0.f;

	// Set once, before capture starts.
	int32 NumChannels = 1;
	int32 SampleRate = 48000;
	FAudioGeneratorHandle Handle;

	// Handed from the audio thread to the game thread.
	FCriticalSection Mutex;
	float PeakRms = 0.f;
	float PeakPitchHz = 0.f;
};

USynesthesiaMicComponent::USynesthesiaMicComponent()
{
	PrimaryComponentTick.bCanEverTick = true;
}

void USynesthesiaMicComponent::BeginPlay()
{
	Super::BeginPlay();

#if PLATFORM_ANDROID
	// Quest asks the player the first time. We poll in Tick until it is granted.
	if (!UAndroidPermissionFunctionLibrary::CheckPermission(TEXT("android.permission.RECORD_AUDIO")))
	{
		TArray<FString> Permissions;
		Permissions.Add(TEXT("android.permission.RECORD_AUDIO"));
		UAndroidPermissionFunctionLibrary::AcquirePermissions(Permissions);
		bWaitingForPermission = true;
		PermissionWaitTime = 0.f;
		return;
	}
#endif

	StartCapture();
}

void USynesthesiaMicComponent::EndPlay(const EEndPlayReason::Type EndPlayReason)
{
	StopCapture();
	Super::EndPlay(EndPlayReason);
}

void USynesthesiaMicComponent::StartCapture()
{
	UAudioCapture* NewCapture = NewObject<UAudioCapture>(this);
	if (!NewCapture || !NewCapture->OpenDefaultAudioStream())
	{
		UE_LOG(LogTemp, Warning, TEXT("SynesthesiaMic: could not open the microphone."));
		return;
	}

	Capture = NewCapture;
	Shared = MakeShared<FSynMicShared, ESPMode::ThreadSafe>();
	Shared->NumChannels = FMath::Max(1, Capture->GetNumChannels());
	Shared->SampleRate = FMath::Max(1, Capture->GetSampleRate());

	// The lambda runs on the audio thread, so it only touches the shared struct.
	TSharedPtr<FSynMicShared, ESPMode::ThreadSafe> State = Shared;
	Shared->Handle = Capture->AddGeneratorDelegate([State](const float* Audio, int32 NumSamples)
	{
		const int32 Channels = FMath::Max(1, State->NumChannels);
		const int32 FramesInBlock = NumSamples / Channels;

		for (int32 Frame = 0; Frame < FramesInBlock; ++Frame)
		{
			const float Sample = Audio[Frame * Channels]; // first channel only

			State->SumSquares += static_cast<double>(Sample) * Sample;
			if (State->Frames > 0 && ((Sample >= 0.f) != (State->Previous >= 0.f)))
			{
				++State->Crossings;
			}
			State->Previous = Sample;
			++State->Frames;

			if (State->Frames >= WindowFrames)
			{
				const float BlockRms = FMath::Sqrt(static_cast<float>(State->SumSquares / State->Frames));

				// Zero-crossing rate: hissy / shrill sounds cross zero more often. A cheap stand-in for pitch.
				const float BlockPitch = State->Crossings * 0.5f * static_cast<float>(State->SampleRate) / static_cast<float>(State->Frames);

				{
					FScopeLock Lock(&State->Mutex);
					if (BlockRms > State->PeakRms)
					{
						State->PeakRms = BlockRms;
						State->PeakPitchHz = BlockPitch;
					}
				}

				State->SumSquares = 0.0;
				State->Crossings = 0;
				State->Frames = 0;
			}
		}
	});

	Capture->StartCapturingAudio();
}

void USynesthesiaMicComponent::StopCapture()
{
	if (Capture)
	{
		Capture->StopCapturingAudio();
		if (Shared)
		{
			Capture->RemoveGeneratorDelegate(Shared->Handle);
		}
		Capture = nullptr;
	}
	Shared.Reset();
}

void USynesthesiaMicComponent::TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction)
{
	Super::TickComponent(DeltaTime, TickType, ThisTickFunction);

#if PLATFORM_ANDROID
	if (bWaitingForPermission)
	{
		PermissionWaitTime += DeltaTime;
		if (UAndroidPermissionFunctionLibrary::CheckPermission(TEXT("android.permission.RECORD_AUDIO")))
		{
			bWaitingForPermission = false;
			StartCapture();
		}
		else if (PermissionWaitTime > 30.f)
		{
			bWaitingForPermission = false;
			UE_LOG(LogTemp, Warning, TEXT("SynesthesiaMic: microphone permission was not granted."));
		}
		return;
	}
#endif

	if (!Shared)
	{
		return;
	}

	const double Now = GetWorld()->GetTimeSeconds();
	if (Now < NextEmitTime)
	{
		return; // leave the peak in place so a loud burst during the cooldown is not lost
	}

	float Rms = 0.f;
	float Pitch = 0.f;
	{
		FScopeLock Lock(&Shared->Mutex);
		Rms = Shared->PeakRms;
		Pitch = Shared->PeakPitchHz;
		Shared->PeakRms = 0.f;
		Shared->PeakPitchHz = 0.f;
	}

	if (Rms < NoiseGate)
	{
		return;
	}

	if (!HeadCamera)
	{
		HeadCamera = GetOwner()->FindComponentByClass<UCameraComponent>();
	}

	FVector Mouth = GetOwner()->GetActorLocation();
	if (HeadCamera)
	{
		Mouth = HeadCamera->GetComponentLocation() + HeadCamera->GetForwardVector() * 10.0 - FVector(0.0, 0.0, 10.0);
	}

	const float Loudness = FMath::Clamp((Rms - NoiseGate) * Sensitivity, 0.f, 1.f);
	USynesthesiaSubsystem::EmitSoundAt(this, Mouth, Loudness, Pitch, ESynesthesiaSource::Voice);
	NextEmitTime = Now + EmitInterval;
}
