#include "Characters/BenCharacter.h"
#include "Characters/BenInputConfig.h"
#include "Omnitrix/OmnitrixComponent.h"
#include "Ben10Core.h"

#include "GameFramework/SpringArmComponent.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/PlayerController.h"
#include "Components/CapsuleComponent.h"
#include "Components/SkeletalMeshComponent.h"

#include "EnhancedInputComponent.h"
#include "EnhancedInputSubsystems.h"
#include "InputMappingContext.h"
#include "InputAction.h"
#include "InputActionValue.h"

ABenCharacter::ABenCharacter()
{
	PrimaryActorTick.bCanEverTick = true;

	GetCapsuleComponent()->InitCapsuleSize(42.f, 88.f);
	HumanCapsuleHalfHeight = 88.f;

	bUseControllerRotationPitch = false;
	bUseControllerRotationYaw = false;
	bUseControllerRotationRoll = false;

	UCharacterMovementComponent* Move = GetCharacterMovement();
	Move->bOrientRotationToMovement = true;
	Move->RotationRate = FRotator(0.f, 540.f, 0.f);
	Move->JumpZVelocity = 420.f;
	HumanJumpZ = 420.f;
	Move->AirControl = 0.35f;
	Move->MaxWalkSpeed = WalkSpeed;
	Move->BrakingDecelerationWalking = 2000.f;
	Move->GravityScale = 1.75f;
	Move->MaxAcceleration = 2400.f;
	Move->bCanWalkOffLedgesWhenCrouching = true;

	// The camera boom is the pivot; the camera component sits on its socket.
	CameraBoom = CreateDefaultSubobject<USpringArmComponent>(TEXT("CameraBoom"));
	CameraBoom->SetupAttachment(RootComponent);
	CameraBoom->TargetArmLength = 340.f;
	CameraBoom->SocketOffset = FVector(0.f, 0.f, 70.f);
	CameraBoom->bUsePawnControlRotation = true;
	CameraBoom->bDoCollisionTest = true;
	CameraBoom->bEnableCameraLag = true;
	CameraBoom->CameraLagSpeed = 12.f;

	// The camera lives under the boom so both perspectives share one rig.
	BenCamera = CreateDefaultSubobject<UBenCameraComponent>(TEXT("BenCamera"));
	BenCamera->SetupAttachment(CameraBoom, USpringArmComponent::SocketName);
	BenCamera->bUsePawnControlRotation = false;

	Omnitrix = CreateDefaultSubobject<UOmnitrixComponent>(TEXT("Omnitrix"));

	GetMesh()->SetRelativeLocation(FVector(0.f, 0.f, -88.f));
	GetMesh()->SetRelativeRotation(FRotator(0.f, -90.f, 0.f));
}

void ABenCharacter::BeginPlay()
{
	Super::BeginPlay();

	HumanWalkSpeed = WalkSpeed;
	HumanRunSpeed = RunSpeed;
	HumanJumpZ = GetCharacterMovement()->JumpZVelocity;
	HumanCapsuleHalfHeight = GetCapsuleComponent()->GetScaledCapsuleHalfHeight();
	LastYaw = GetActorRotation().Yaw;

	if (LandedDelegate.IsBound())
	{
		LandedDelegate.RemoveDynamic(this, &ABenCharacter::HandleLanded);
	}
	LandedDelegate.AddDynamic(this, &ABenCharacter::HandleLanded);

	ApplySpeedForState();

	UE_LOG(LogBen10, Log,
		TEXT("[Stage1] Ben spawned. Walk=%.0f Run=%.0f Sprint=%.0f JumpZ=%.0f"),
		WalkSpeed, RunSpeed, SprintSpeed, GetCharacterMovement()->JumpZVelocity);
}

void ABenCharacter::PawnClientRestart()
{
	Super::PawnClientRestart();
	BindMappingContexts();
}

void ABenCharacter::BindMappingContexts()
{
	const APlayerController* PC = Cast<APlayerController>(GetController());
	if (!PC) { return; }

	if (UEnhancedInputLocalPlayerSubsystem* Subsystem =
		ULocalPlayer::GetSubsystem<UEnhancedInputLocalPlayerSubsystem>(PC->GetLocalPlayer()))
	{
		if (InputConfig && InputConfig->GameplayContext)
		{
			Subsystem->AddMappingContext(InputConfig->GameplayContext, InputConfig->GameplayContextPriority);
		}

		// Android: the touch context is additive, never a replacement, so a
		// gamepad paired to a tablet keeps working alongside the on-screen sticks.
		if (TouchMappingContext && PLATFORM_ANDROID)
		{
			Subsystem->AddMappingContext(TouchMappingContext, InputConfig ? InputConfig->GameplayContextPriority + 1 : 1);
		}
	}
}

void ABenCharacter::SetupPlayerInputComponent(UInputComponent* PlayerInputComponent)
{
	Super::SetupPlayerInputComponent(PlayerInputComponent);

	UEnhancedInputComponent* EIC = Cast<UEnhancedInputComponent>(PlayerInputComponent);
	if (!EIC)
	{
		UE_LOG(LogBen10, Error, TEXT("[Stage1] EnhancedInputComponent missing. Check DefaultInput.ini DefaultPlayerInputClass."));
		return;
	}
	if (!InputConfig)
	{
		UE_LOG(LogBen10, Error, TEXT("[Stage1] ABenCharacter::InputConfig is unset on %s."), *GetName());
		return;
	}

	if (InputConfig->MoveAction)
	{
		EIC->BindAction(InputConfig->MoveAction, ETriggerEvent::Triggered, this, &ABenCharacter::Input_Move);
	}
	if (InputConfig->LookAction)
	{
		EIC->BindAction(InputConfig->LookAction, ETriggerEvent::Triggered, this, &ABenCharacter::Input_Look);
	}
	if (InputConfig->JumpAction)
	{
		EIC->BindAction(InputConfig->JumpAction, ETriggerEvent::Triggered, this, &ABenCharacter::Input_JumpStarted);
		EIC->BindAction(InputConfig->JumpAction, ETriggerEvent::Completed, this, &ABenCharacter::Input_JumpStopped);
	}
	if (InputConfig->SprintAction)
	{
		EIC->BindAction(InputConfig->SprintAction, ETriggerEvent::Started, this, &ABenCharacter::Input_SprintStarted);
		EIC->BindAction(InputConfig->SprintAction, ETriggerEvent::Completed, this, &ABenCharacter::Input_SprintStopped);
	}
	if (InputConfig->WalkAction)
	{
		EIC->BindAction(InputConfig->WalkAction, ETriggerEvent::Started, this, &ABenCharacter::Input_WalkToggle);
	}
	if (InputConfig->CrouchAction)
	{
		EIC->BindAction(InputConfig->CrouchAction, ETriggerEvent::Started, this, &ABenCharacter::Input_CrouchToggle);
	}
	if (InputConfig->TogglePerspectiveAction)
	{
		EIC->BindAction(InputConfig->TogglePerspectiveAction, ETriggerEvent::Started, this, &ABenCharacter::Input_TogglePerspective);
	}
	if (InputConfig->InteractAction)
	{
		EIC->BindAction(InputConfig->InteractAction, ETriggerEvent::Started, this, &ABenCharacter::Input_Interact);
	}
	if (InputConfig->OmnitrixAction)
	{
		EIC->BindAction(InputConfig->OmnitrixAction, ETriggerEvent::Started, this, &ABenCharacter::Input_Omnitrix);
	}

	BindMappingContexts();
}

// ------------------------------------------------------------------ Movement

void ABenCharacter::Input_Move(const FInputActionValue& Value)
{
	const FVector2D Axis = Value.Get<FVector2D>();
	if (Axis.IsNearlyZero()) { return; }

	FRotator Basis = GetControlRotation();
	if (!bOrientMovementToCamera)
	{
		Basis = GetActorRotation();
	}
	Basis.Pitch = 0.f;
	Basis.Roll = 0.f;

	const FVector Forward = FRotationMatrix(Basis).GetUnitAxis(EAxis::X);
	const FVector Right = FRotationMatrix(Basis).GetUnitAxis(EAxis::Y);

	AddMovementInput(Forward, Axis.Y);
	AddMovementInput(Right, Axis.X);
}

void ABenCharacter::Input_Look(const FInputActionValue& Value)
{
	const FVector2D Axis = Value.Get<FVector2D>();
	AddControllerYawInput(Axis.X);
	AddControllerPitchInput(Axis.Y);
}

void ABenCharacter::Input_JumpStarted()
{
	if (bLandingRecovery) { return; }
	Jump();
}

void ABenCharacter::Input_JumpStopped()
{
	StopJumping();
}

void ABenCharacter::Input_SprintStarted()
{
	bWantsToSprint = true;
	bWantsToWalk = false;
	ApplySpeedForState();
}

void ABenCharacter::Input_SprintStopped()
{
	bWantsToSprint = false;
	ApplySpeedForState();
}

void ABenCharacter::Input_WalkToggle()
{
	bWantsToWalk = !bWantsToWalk;
	if (bWantsToWalk) { bWantsToSprint = false; }
	ApplySpeedForState();
}

void ABenCharacter::Input_CrouchToggle()
{
	ACharacter::Crouch(!bIsCrouched);
}

void ABenCharacter::Input_TogglePerspective()
{
	if (BenCamera)
	{
		BenCamera->ToggleCameraMode();
	}
}

void ABenCharacter::Input_Interact()
{
	TryInteract();
}

void ABenCharacter::Input_Omnitrix()
{
	if (Omnitrix)
	{
		Omnitrix->RequestTransform();
	}
}

void ABenCharacter::ApplySpeedForState()
{
	UCharacterMovementComponent* Move = GetCharacterMovement();
	if (!Move) { return; }

	float Target = RunSpeed;
	if (bWantsToWalk)      { Target = WalkSpeed; }
	else if (bWantsToSprint) { Target = SprintSpeed; }

	// Interpolating the cap instead of snapping it is what keeps the blend
	// space from jumping a whole speed band in one frame.
	Move->MaxWalkSpeed = Target;
}

// ------------------------------------------------------------------- Tick

void ABenCharacter::Tick(float DeltaSeconds)
{
	Super::Tick(DeltaSeconds);

	UpdateLocomotionState();
	UpdateLean(DeltaSeconds);

	// Telemetry for the Stage 1 validation pass; harmless in shipping builds.
	if (bRotateCharacterToMovement && !GetCharacterMovement()->bOrientRotationToMovement)
	{
		GetCharacterMovement()->bOrientRotationToMovement = true;
	}
}

void ABenCharacter::UpdateLocomotionState()
{
	if (LandingTimer > 0.f)
	{
		LandingTimer -= GetWorld()->GetDeltaSeconds();
		if (LandingTimer <= 0.f) { bLandingRecovery = false; }
	}

	const UCharacterMovementComponent* Move = GetCharacterMovement();
	const bool bInAir = Move->IsFalling();
	const float Speed = Move->Velocity.Size2D();

	EBenLocomotionState Next = EBenLocomotionState::Idle;
	if (bInAir)
	{
		Next = Move->Velocity.Z > 0.f ? EBenLocomotionState::Jumping : EBenLocomotionState::Falling;
	}
	else if (bIsCrouched)
	{
		Next = EBenLocomotionState::Crouching;
	}
	else if (Speed <= 8.f)
	{
		Next = EBenLocomotionState::Idle;
	}
	else if (bWantsToSprint && Speed > RunSpeed + 5.f)
	{
		Next = EBenLocomotionState::Sprinting;
	}
	else if (bWantsToWalk || Speed <= WalkSpeed + 5.f)
	{
		Next = EBenLocomotionState::Walking;
	}
	else
	{
		Next = EBenLocomotionState::Running;
	}

	if (Next != LocomotionState)
	{
		const EBenLocomotionState Old = LocomotionState;
		LocomotionState = Next;
		OnLocomotionStateChanged.Broadcast(Next, Old);
		BP_OnLocomotionStateChanged(Next, Old);
	}
}

void ABenCharacter::UpdateLean(float DeltaSeconds)
{
	const float CurrentYaw = GetActorRotation().Yaw;
	const float DeltaYaw = FMath::FindDeltaAngleDegrees(LastYaw, CurrentYaw);
	LastYaw = CurrentYaw;

	const float InstantLean = FMath::Clamp(DeltaYaw / FMath::Max(DeltaSeconds, 0.0001f) / 240.f, -1.f, 1.f);
	LeanAmount = FMath::FInterpTo(LeanAmount, InstantLean, DeltaSeconds, 6.f);
}

void ABenCharacter::HandleLanded(const FHitResult& Hit)
{
	bLandingRecovery = true;
	LandingTimer = LandingRecoveryTime;
}

// ------------------------------------------------------------- Query helpers

float ABenCharacter::GetGroundSpeed() const
{
	return GetCharacterMovement() ? GetCharacterMovement()->Velocity.Size2D() : 0.f;
}

float ABenCharacter::GetDirectionDegrees() const
{
	const FVector Vel = GetCharacterMovement() ? GetCharacterMovement()->Velocity : FVector::ZeroVector;
	if (Vel.SizeSquared2D() < 1.f) { return 0.f; }

	const FVector Local = GetActorTransform().InverseTransformVectorNoScale(Vel);
	return FMath::RadiansToDegrees(FMath::Atan2(Local.Y, Local.X));
}

void ABenCharacter::SetMovementModeIntent(EBenLocomotionState NewIntent)
{
	switch (NewIntent)
	{
	case EBenLocomotionState::Walking:  bWantsToWalk = true;  bWantsToSprint = false; break;
	case EBenLocomotionState::Sprinting: bWantsToSprint = true; bWantsToWalk = false; break;
	default: bWantsToSprint = false; bWantsToWalk = false; break;
	}
	ApplySpeedForState();
}

// -------------------------------------------------------------- Interaction

void ABenCharacter::SetInteractableInRange(AActor* Interactable)
{
	InteractableInRange = Interactable;
}

void ABenCharacter::TryInteract()
{
	if (!InteractableInRange)
	{
		UE_LOG(LogBen10, Verbose, TEXT("[Stage1] Interact pressed with nothing in range."));
		return;
	}

	UE_LOG(LogBen10, Log, TEXT("[Stage1] Interact -> %s"), *GetNameSafe(InteractableInRange));
	// Stage 4 replaces this with an IInteractable interface dispatch.
}

// --------------------------------------------------------------- Alien swap

void ABenCharacter::ApplyAlienProfile(FName AlienId, float NewWalkSpeed, float NewRunSpeed, float NewJumpZ, FVector NewCapsuleHalfHeight)
{
	WalkSpeed = NewWalkSpeed;
	RunSpeed = NewRunSpeed;

	UCharacterMovementComponent* Move = GetCharacterMovement();
	Move->JumpZVelocity = NewJumpZ;
	ApplySpeedForState();

	const float TargetHalfHeight = NewCapsuleHalfHeight.Z > 0.f ? NewCapsuleHalfHeight.Z : HumanCapsuleHalfHeight;
	GetCapsuleComponent()->SetCapsuleHalfHeight(TargetHalfHeight, true);
	GetMesh()->SetRelativeLocation(FVector(0.f, 0.f, -TargetHalfHeight));

	UE_LOG(LogBen10, Log, TEXT("[Stage1] Alien profile applied: %s"), *AlienId.ToString());
}

void ABenCharacter::RestoreHumanProfile()
{
	ApplyAlienProfile(TEXT("Ben"), HumanWalkSpeed, HumanRunSpeed, HumanJumpZ, FVector(42.f, 42.f, HumanCapsuleHalfHeight));
	GetCapsuleComponent()->SetCapsuleRadius(42.f, true);
}
