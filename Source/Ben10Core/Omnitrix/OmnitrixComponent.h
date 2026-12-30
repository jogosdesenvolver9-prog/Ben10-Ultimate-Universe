#pragma once

#include "CoreMinimal.h"
#include "Components/ActorComponent.h"
#include "OmnitrixComponent.generated.h"

class UOmnitrixAlienData;
class UNiagaraSystem;

UENUM(BlueprintType)
enum class EOmnitrixState : uint8
{
	Idle		UMETA(DisplayName = "Idle"),
	Selecting	UMETA(DisplayName = "Selecting"),
	Transforming UMETA(DisplayName = "Transforming"),
	Transformed	UMETA(DisplayName = "Transformed"),
	TimedOut	UMETA(DisplayName = "TimedOut"),
	Recharging	UMETA(DisplayName = "Recharging")
};

DECLARE_DYNAMIC_MULTICAST_DELEGATE_TwoParams(FBenOmnitrixStateChanged, EOmnitrixState, NewState, EOmnitrixState, OldState);

/**
 * Omnitrix core. Stage 1 delivers the real state machine, the selection index
 * and the transform gate; the holographic UI and the alien meshes are Stage 2
 * and Stage 3 consumers of this, not replacements for it.
 */
UCLASS(ClassGroup = (Ben10), meta = (BlueprintSpawnableComponent))
class BEN10CORE_API UOmnitrixComponent : public UActorComponent
{
	GENERATED_BODY()

public:
	UOmnitrixComponent();

	virtual void BeginPlay() override;
	virtual void TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction) override;

	/** Opens the selection wheel (Stage 2 UI binds to this). */
	UFUNCTION(BlueprintCallable, Category = "Ben10|Omnitrix")
	void OpenSelection();

	UFUNCTION(BlueprintCallable, Category = "Ben10|Omnitrix")
	void CloseSelection();

	UFUNCTION(BlueprintCallable, Category = "Ben10|Omnitrix")
	void CycleSelection(int32 Direction);

	/** Commits the selected alien. Refused while recharging or already transformed. */
	UFUNCTION(BlueprintCallable, Category = "Ben10|Omnitrix")
	bool RequestTransform();

	UFUNCTION(BlueprintCallable, Category = "Ben10|Omnitrix")
	bool RevertToHuman();

	UFUNCTION(BlueprintPure, Category = "Ben10|Omnitrix")
	EOmnitrixState GetState() const { return State; }

	UFUNCTION(BlueprintPure, Category = "Ben10|Omnitrix")
	UOmnitrixAlienData* GetSelectedAlien() const;

	UFUNCTION(BlueprintPure, Category = "Ben10|Omnitrix")
	float GetRechargeProgress() const;

	UFUNCTION(BlueprintPure, Category = "Ben10|Omnitrix")
	int32 GetSelectedIndex() const { return SelectedIndex; }

	UPROPERTY(BlueprintAssignable, Category = "Ben10|Omnitrix")
	FBenOmnitrixStateChanged OnStateChanged;

	/** The playable roster. One asset per alien; order defines the wheel order. */
	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Ben10|Omnitrix")
	TArray<TObjectPtr<UOmnitrixAlienData>> Roster;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Ben10|Omnitrix")
	float TransformDuration = 0.9f;

protected:
	void SetState(EOmnitrixState NewState);

	UFUNCTION(BlueprintImplementableEvent, Category = "Ben10|Omnitrix")
	void BP_OnTransformStarted(UOmnitrixAlienData* Alien);

	UFUNCTION(BlueprintImplementableEvent, Category = "Ben10|Omnitrix")
	void BP_OnReverted();

private:
	EOmnitrixState State = EOmnitrixState::Idle;
	int32 SelectedIndex = 0;
	float StateTimer = 0.f;
	float RechargeRemaining = 0.f;
};
