#include "SynesthesiaSubsystem.h"

#include "Engine/Engine.h"
#include "Engine/World.h"

void USynesthesiaSubsystem::EmitSound(FVector Location, float Loudness, float PitchHz, ESynesthesiaSource Source)
{
	FSynesthesiaSound Sound;
	Sound.Location = Location;
	Sound.Loudness = FMath::Clamp(Loudness, 0.f, 1.f);
	Sound.PitchHz = PitchHz;
	Sound.Source = Source;

	OnSound.Broadcast(Sound);
}

void USynesthesiaSubsystem::EmitSoundAt(const UObject* WorldContextObject, FVector Location, float Loudness, float PitchHz, ESynesthesiaSource Source)
{
	const UWorld* World = GEngine ? GEngine->GetWorldFromContextObject(WorldContextObject, EGetWorldErrorMode::ReturnNull) : nullptr;
	if (!World)
	{
		return;
	}

	if (USynesthesiaSubsystem* Bus = World->GetSubsystem<USynesthesiaSubsystem>())
	{
		Bus->EmitSound(Location, Loudness, PitchHz, Source);
	}
}
