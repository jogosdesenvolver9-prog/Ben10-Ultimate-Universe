#pragma once

#include "CoreMinimal.h"
#include "Engine/DataAsset.h"
#include "OmnitrixAlienData.generated.h"

class USkeletalMesh;
class UAnimInstance;
class UNiagaraSystem;

/**
 * One alien's complete data record.
 *
 * This is the extension point that satisfies "add new aliens without rewriting
 * the core systems": a new alien is a new asset, not a new branch in C++.
 * Stage 3 fills the mesh / anim fields; Stage 2 only reads the scalar tuning.
 */
UCLASS(BlueprintType)
class BEN10CORE_API UOmnitrixAlienData : public UPrimaryDataAsset
{
	GENERATED_BODY()

public:
	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Identity")
	FName AlienId = NAME_None;

	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Identity")
	FText DisplayName;

	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Identity")
	FText Species;

	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Identity")
	TSoftObjectPtr<UTexture2D> Icon;

	// -------------------------------------------------------- Locomotion tuning
	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Locomotion")
	float WalkSpeed = 260.f;

	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Locomotion")
	float RunSpeed = 520.f;

	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Locomotion")
	float JumpZVelocity = 420.f;

	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Locomotion")
	FVector CapsuleSize = FVector(42.f, 42.f, 88.f);

	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Locomotion")
	float GravityScale = 1.75f;

	// ------------------------------------------------------------------ Assets
	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Assets")
	TSoftObjectPtr<USkeletalMesh> SkeletalMesh;

	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Assets")
	TSubclassOf<UAnimInstance> AnimBlueprintClass;

	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Assets")
	TSoftObjectPtr<UNiagaraSystem> TransformFX;

	// ----------------------------------------------------------------- Attributes
	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Stats", meta = (ClampMin = "0.0"))
	float MaxHealth = 100.f;

	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Stats", meta = (ClampMin = "0.0"))
	float AttackPower = 10.f;

	/** Per-alien Omnitrix recharge, in seconds. */
	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Stats", meta = (ClampMin = "0.0"))
	float RechargeTime = 12.f;
};
