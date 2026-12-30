#pragma once

#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "Ben10GameMode.generated.h"

class ABenCharacter;

/**
 * Stage 1 game mode. Owns the pawn class used for play and the HUD class,
 * so a packaged build boots straight into a playable Ben without editor setup.
 */
UCLASS(Config = Game)
class BEN10CORE_API ABen10GameMode : public AGameModeBase
{
	GENERATED_BODY()

public:
	ABen10GameMode();

protected:
	/** Applies the graphics tier selected in ABen10GameUserSettings on match start. */
	virtual void BeginPlay() override;
};
