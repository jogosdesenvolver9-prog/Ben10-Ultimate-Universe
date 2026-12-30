#pragma once

#include "CoreMinimal.h"
#include "Camera/CameraComponent.h"
#include "BenCameraComponent.generated.h"

class USpringArmComponent;

UENUM(BlueprintType)
enum class EBenCameraMode : uint8
{
	ThirdPerson	UMETA(DisplayName = "Third Person"),
	FirstPerson	UMETA(DisplayName = "First Person")
};

DECLARE_DYNAMIC_MULTICAST_DELEGATE_TwoParams(FBenCameraModeChanged, EBenCameraMode, NewMode, EBenCameraMode, OldMode);

/**
 * Camera rig for Ben. Owns no state that the character needs at tick time,
 * so a perspective swap never interrupts movement, animation or the Omnitrix.
 *
 * Third person: spring-arm rig with collision-aware pull-in.
f	 * First person: the same camera, driven from the head socket with the arm
 * collapsed, so the blend is a property change rather than a respawn.
 */
UCLASS(ClassGroup = (Ben10), meta = (BlueprintSpawnableComponent))
class BEN10CORE_API UBenCameraComponent : public UCameraComponent
{
	GENERATED_BODY()

public:
	UBenCameraComponent();

	/** Blend the rig to a new perspective. Safe to call mid-sprint, mid-air, mid-transform. */
	UFUNCTION(BlueprintCallable, Category = "Ben10|Camera")
	void SetCameraMode(EBenCameraMode NewMode, bool bInstant = false);

	UFUNCTION(BlueprintCallable, Category = "Ben10|Camera")
	void ToggleCameraMode() { SetCameraMode(CurrentMode == EBenCameraMode::ThirdPerson ? EBenCameraMode::FirstPerson : EBenCameraMode::ThirdPerson); }

	UFUNCTION(BlueprintPure, Category = "Ben10|Camera")
	EBenCameraMode GetCameraMode() const { return CurrentMode; }

	UFUNCTION(BlueprintPure, Category = "Ben10|Camera")
	bool IsFirstPerson() const { return CurrentMode == EBenCameraMode::FirstPerson; }

	/** Combat stance shortens the arm and shifts the shoulder offset. */
	UFUNCTION(BlueprintCallable, Category = "Ben10|Camera")
	void SetCombatStance(bool bInCombat);

	UFUNCTION(BlueprintPure, Category = "Ben10|Camera")
	float GetDefaultArmLength() const { return ThirdPersonArmLength; }

	UPROPERTY(BlueprintAssignable, Category = "Ben10|Camera")
	FBenCameraModeChanged OnCameraModeChanged;

protected:
	virtual void BeginPlay() override;
	virtual void TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction) override;

	/** Resolves the spring arm on the owning actor once, at BeginPlay. */
	void CacheSpringArm();

	// ---- Third person tuning -------------------------------------------
	UPROPERTY(EditDefaultsOnly, BlueprintReadWrite, Category = "Ben10|Camera|ThirdPerson")
	float ThirdPersonArmLength = 340.f;

	UPROPERTY(EditDefaultsOnly, BlueprintReadWrite, Category = "Ben10|Camera|ThirdPerson")
	float ThirdPersonSocketOffsetZ = 70.f;

	UPROPERTY(EditDefaultsOnly, BlueprintReadWrite, Category = "Ben10|Camera|ThirdPerson")
	float ThirdPersonProbeSize = 12.f;

	// ---- First person tuning -------------------------------------------
	UPROPERTY(EditDefaultsOnly, BlueprintReadWrite, Category = "Ben10|Camera|FirstPerson")
	float FirstPersonSocketOffsetZ = 8.f;

	UPROPERTY(EditDefaultsOnly, BlueprintReadWrite, Category = "Ben10|Camera|FirstPerson")
	float FirstPersonArmLength = 0.f;

	// ---- Blend ----------------------------------------------------------
	UPROPERTY(EditDefaultsOnly, BlueprintReadWrite, Category = "Ben10|Camera|Blend")
	float BlendSpeed = 9.f;

	/** Vertical FOV target for each perspective. */
	UPROPERTY(EditDefaultsOnly, BlueprintReadWrite, Category = "Ben10|Camera|Blend")
	float ThirdPersonFOV = 90.f;

	UPROPERTY(EditDefaultsOnly, BlueprintReadWrite, Category = "Ben10|Camera|Blend")
	float FirstPersonFOV = 100.f;

	// ---- Combat ---------------------------------------------------------
	UPROPERTY(EditDefaultsOnly, BlueprintReadWrite, Category = "Ben10|Camera|Combat")
	float CombatArmLength = 260.f;

	UPROPERTY(EditDefaultsOnly, BlueprintReadWrite, Category = "Ben10|Camera|Combat")
	float CombatSocketOffsetX = 60.f;

	UPROPERTY(EditDefaultsOnly, BlueprintReadWrite, Category = "Ben10|Camera|Combat")
	float CombatFOVBoost = 6.f;

private:
	UPROPERTY(Transient)
	TObjectPtr<USpringArmComponent> CachedSpringArm = nullptr;

	EBenCameraMode CurrentMode = EBenCameraMode::ThirdPerson;
	EBenCameraMode PendingMode = EBenCameraMode::ThirdPerson;

	bool bBlending = false;
	bool bInstantSwap = false;
	bool bInCombat = false;

	/** Mirrors of the desired rig values; the spring arm lerps toward these. */
	float TargetArmLength = 340.f;
	float TargetSocketOffsetZ = 70.f;
	float TargetFOV = 90.f;
};
