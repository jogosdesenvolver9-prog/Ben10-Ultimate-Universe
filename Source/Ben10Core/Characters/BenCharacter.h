#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Character.h"
#include "InputActionValue.h"
#include "Characters/BenCameraComponent.h"
#include "BenCharacter.generated.h"

class USpringArmComponent;
class UBenInputConfig;
class UInputMappingContext;
class UInputAction;
class UAnimMontage;
class UOmnitrixComponent;

UENUM(BlueprintType)
enum class EBenLocomotionState : uint8
{
	Idle		UMETA(DisplayName = "Idle"),
	Walking		UMETA(DisplayName = "Walking"),
	Running		UMETA(DisplayName = "Running"),
	Sprinting	UMETA(DisplayName = "Sprinting"),
	Jumping		UMETA(DisplayName = "Jumping"),
	Falling		UMETA(DisplayName = "Falling"),
	Landing		UMETA(DisplayName = "Landing"),
	Crouching	UMETA(DisplayName = "Crouching")
};

DECLARE_DYNAMIC_MULTICAST_DELEGATE_TwoParams(FBenLocomotionChanged, EBenLocomotionState, NewState, EBenLocomotionState, OldState);

/**
 * Playable Ben Tennyson.
 *
 * Stage 1 scope: locomotion (walk / run / sprint / jump / fall / land / crouch),
 * direction-aware movement (camera-relative or movement-facing), a switchable
 * camera rig, interaction hooks and the animation contract the Animation
 * Blueprint reads (ground speed, direction, state, lean).
 *
 * All tuning lives in UPROPERTY so a designer retunes in the Blueprint child
 * (BP_Ben) without a recompile.
 */
UCLASS(Config = Game)
class BEN10CORE_API ABenCharacter : public ACharacter
{
	GENERATED_BODY()

public:
	ABenCharacter();

	virtual void Tick(float DeltaSeconds) override;
	virtual void BeginPlay() override;
	virtual void SetupPlayerInputComponent(UInputComponent* PlayerInputComponent) override;
	virtual void PawnClientRestart() override;

	// ---------------------------------------------------------- Locomotion API
	UFUNCTION(BlueprintCallable, Category = "Ben10|Locomotion")
	void SetMovementModeIntent(EBenLocomotionState NewIntent);

	UFUNCTION(BlueprintPure, Category = "Ben10|Locomotion")
	EBenLocomotionState GetLocomotionState() const { return LocomotionState; }

	/** Signed speed in cm/s. Blueprint-friendly mirror of a blend space axis. */
	UFUNCTION(BlueprintPure, Category = "Ben10|Locomotion")
	float GetGroundSpeed() const;

	/** Direction of travel relative to the actor facing, -180..180. */
	UFUNCTION(BlueprintPure, Category = "Ben10|Locomotion")
	float GetDirectionDegrees() const;

	/** Smoothed lateral lean for the locomotion blend space / additive layer. */
	UFUNCTION(BlueprintPure, Category = "Ben10|Locomotion")
	float GetLeanAmount() const { return LeanAmount; }

	UFUNCTION(BlueprintPure, Category = "Ben10|Locomotion")
	bool IsSprinting() const { return bWantsToSprint; }

	// ------------------------------------------------------------- Interaction
	UFUNCTION(BlueprintCallable, Category = "Ben10|Interaction")
	void TryInteract();

	UFUNCTION(BlueprintCallable, Category = "Ben10|Interaction")
	void SetInteractableInRange(AActor* Interactable);

	// --------------------------------------------------------------- Transform
	/** Called by UOmnitrixComponent after a successful transform. */
	UFUNCTION(BlueprintCallable, Category = "Ben10|Omnitrix")
	void ApplyAlienProfile(FName AlienId, float NewWalkSpeed, float NewRunSpeed, float NewJumpZ, FVector NewCapsuleHalfHeight);

	UFUNCTION(BlueprintCallable, Category = "Ben10|Omnitrix")
	void RestoreHumanProfile();

	// ------------------------------------------------------------------ State
	UPROPERTY(BlueprintAssignable, Category = "Ben10|Locomotion")
	FBenLocomotionChanged OnLocomotionStateChanged;

	// ------------------------------------------------------------- Components
	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "Ben10|Components")
	TObjectPtr<USpringArmComponent> CameraBoom = nullptr;

	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "Ben10|Components")
	TObjectPtr<UBenCameraComponent> BenCamera = nullptr;

	UPROPERTY(VisibleAnywhere, BlueprintReadOnly, Category = "Ben10|Components")
	TObjectPtr<UOmnitrixComponent> Omnitrix = nullptr;

	// ------------------------------------------------------------------ Config
	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Ben10|Config")
	TObjectPtr<UBenInputConfig> InputConfig = nullptr;

	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Ben10|Config")
	TObjectPtr<UInputMappingContext> TouchMappingContext = nullptr;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Ben10|Config", meta = (ClampMin = "100.0"))
	float WalkSpeed = 260.f;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Ben10|Config", meta = (ClampMin = "100.0"))
	float RunSpeed = 520.f;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Ben10|Config", meta = (ClampMin = "100.0"))
	float SprintSpeed = 760.f;

	/** Camera-relative movement (true) vs actor-facing movement (false). */
	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Ben10|Config")
	bool bOrientMovementToCamera = true;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Ben10|Config")
	bool bRotateCharacterToMovement = true;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Ben10|Config")
	float RotationInterpSpeed = 12.f;

	UPROPERTY(EditAnywhere, BlueprintReadWrite, Category = "Ben10|Config")
	float DetectionRadius = 220.f;

	// -------------------------------------------------------------- Animation
	/** Reserved for Stage 3. Left null so Stage 1 runs without any asset. */
	UPROPERTY(EditDefaultsOnly, BlueprintReadOnly, Category = "Ben10|Animation")
	TObjectPtr<UAnimMontage> LandMontage = nullptr;

protected:
	// Input handlers
	void Input_Move(const FInputActionValue& Value);
	void Input_Look(const FInputActionValue& Value);
	void Input_JumpStarted();
	void Input_JumpStopped();
	void Input_SprintStarted();
	void Input_SprintStopped();
	void Input_WalkToggle();
	void Input_CrouchToggle();
	void Input_TogglePerspective();
	void Input_Interact();
	void Input_Omnitrix();

	UFUNCTION()
	void HandleLanded(const FHitResult& Hit);

	/** Adds the gameplay mapping context and the touch context on Android. */
	void BindMappingContexts();

	void UpdateLocomotionState();
	void UpdateLean(float DeltaSeconds);
	void ApplySpeedForState();

	UFUNCTION(BlueprintImplementableEvent, Category = "Ben10|Animation")
	void BP_OnLocomotionStateChanged(EBenLocomotionState NewState, EBenLocomotionState OldState);

private:
	EBenLocomotionState LocomotionState = EBenLocomotionState::Idle;
	bool bWantsToSprint = false;
	bool bWantsToWalk = false;
	bool bLandingRecovery = false;
	float LandingRecoveryTime = 0.22f;
	float LandingTimer = 0.f;
	float LeanAmount = 0.f;
	float LastYaw = 0.f;

	// Human baseline captured on spawn so RestoreHumanProfile() is lossless.
	float HumanWalkSpeed = 260.f;
	float HumanRunSpeed = 520.f;
	float HumanJumpZ = 420.f;
	float HumanCapsuleHalfHeight = 88.f;

	UPROPERTY(Transient)
	TObjectPtr<AActor> InteractableInRange = nullptr;
};
