#include "Core/Ben10GameMode.h"
#include "Characters/BenCharacter.h"
#include "Ben10Core.h"

ABen10GameMode::ABen10GameMode()
{
	DefaultPawnClass = ABenCharacter::StaticClass();
	bStartPlayersAsSpectators = false;
}

void ABen10GameMode::BeginPlay()
{
	Super::BeginPlay();
	UE_LOG(LogBen10, Log, TEXT("[Stage1] Ben10GameMode online. Pawn=%s"),
		*GetNameSafe(DefaultPawnClass));
}
