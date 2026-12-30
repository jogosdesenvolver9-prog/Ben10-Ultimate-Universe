#include "Characters/BenCameraComponent.h"
#include "GameFramework/SpringArmComponent.h"
#include "GameFramework/Pawn.h"
#include "Camera/CameraComponent.h"
#include "Ben10Core.h"

UBenCameraComponent::UBenCameraComponent()
{
	PrimaryComponentTick.bCanEverTick = true;
	PrimaryComponentTick.TickGroup = TG_PrePhysics;
	bUsePawnControlRotation = false;
}

void UBenCameraComponent::CacheSpringArm()
{
	if (const APawn* Pawn = Cast<APawn>(GetOwner()))
	{
		CachedSpringArm = Pawn->FindComponentByClass<USpringArmComponent>();
	}

	if (!CachedSpringArm)
	{
		UE_LOG(LogBen10, Warning,
			TEXT("[Stage1] UBenCameraComponent on %s found no USpringArmComponent; perspective blend will be skipped."),
			*GetNameSafe(GetOwner()));
	}
}

void UBenCameraComponent::BeginPlay()
{
	Super::BeginPlay();
	CacheSpringArm();

	TargetArmLength = ThirdPersonArmLength;
	TargetSocketOffsetZ = ThirdPersonSocketOffsetZ;
	TargetFOV = ThirdPersonFOV;
	SetFieldOfView(TargetFOV);

	if (CachedSpringArm)
	{
		CachedSpringArm->TargetArmLength = TargetArmLength;
		CachedSpringArm->SocketOffset.Z = TargetSocketOffsetZ;
		CachedSpringArm->bDoCollisionTest = true;
		CachedSpringArm->ProbeSize = ThirdPersonProbeSize;
		CachedSpringArm->bUsePawnControlRotation = true;
		CachedSpringArm->bInheritPitch = true;
		CachedSpringArm->bInheritYaw = true;
		CachedSpringArm->bInheritRoll = false;
		CachedSpringArm->bEnableCameraLag = true;
		CachedSpringArm->CameraLagSpeed = 12.f;
	}

	CurrentMode = PendingMode;
}

void UBenCameraComponent::SetCameraMode(EBenCameraMode NewMode, bool bInstant)
{
	if (NewMode == PendingMode && !bInstant)
	{
		return;
	}

	const EBenCameraMode OldMode = CurrentMode;
	PendingMode = NewMode;
	bInstantSwap = bInstant;
	bBlending = !bInstant;

	if (NewMode == EBenCameraMode::FirstPerson)
	{
		TargetArmLength = FirstPersonArmLength;
		TargetSocketOffsetZ = FirstPersonSocketOffsetZ;
		TargetFOV = FirstPersonFOV;
		// A first-person head cam must not be pushed off the head by a wall.
		if (CachedSpringArm) { CachedSpringArm->bDoCollisionTest = false; }
	}
	else
	{
		TargetArmLength = bInCombat ? CombatArmLength : ThirdPersonArmLength;
		TargetSocketOffsetZ = ThirdPersonSocketOffsetZ;
		TargetFOV = ThirdPersonFOV + (bInCombat ? CombatFOVBoost : 0.f);
		if (CachedSpringArm) { CachedSpringArm->bDoCollisionTest = true; }
	}

	if (bInstant && CachedSpringArm)
	{
		CachedSpringArm->TargetArmLength = TargetArmLength;
		CachedSpringArm->SocketOffset.Z = TargetSocketOffsetZ;
		SetFieldOfView(TargetFOV);
		bBlending = false;
	}

	if (OldMode != NewMode)
	{
		CurrentMode = NewMode;
		OnCameraModeChanged.Broadcast(NewMode, OldMode);
		UE_LOG(LogBen10, Log, TEXT("[Stage1] Camera mode -> %s"),
			NewMode == EBenCameraMode::FirstPerson ? TEXT("FirstPerson") : TEXT("ThirdPerson"));
	}
}

void UBenCameraComponent::SetCombatStance(bool bInCombatNew)
{
	if (bInCombat == bInCombatNew) { return; }
	bInCombat = bInCombatNew;

	if (PendingMode == EBenCameraMode::ThirdPerson)
	{
		TargetArmLength = bInCombat ? CombatArmLength : ThirdPersonArmLength;
		TargetFOV = ThirdPersonFOV + (bInCombat ? CombatFOVBoost : 0.f);
		if (CachedSpringArm)
		{
			CachedSpringArm->SocketOffset.X = bInCombat ? CombatSocketOffsetX : 0.f;
		}
	}
}

void UBenCameraComponent::TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction)
{
	Super::TickComponent(DeltaTime, TickType, ThisTickFunction);

	if (!CachedSpringArm)
	{
		return;
	}

	const float Alpha = bInstantSwap ? 1.f : FMath::Clamp(DeltaTime * BlendSpeed, 0.f, 1.f);
	CachedSpringArm->TargetArmLength = FMath::FInterpTo(CachedSpringArm->TargetArmLength, TargetArmLength, DeltaTime, BlendSpeed);
	CachedSpringArm->SocketOffset.Z = FMath::FInterpTo(CachedSpringArm->SocketOffset.Z, TargetSocketOffsetZ, DeltaTime, BlendSpeed);

	const float NewFOV = FMath::FInterpTo(GetFieldOfView(), TargetFOV, DeltaTime, BlendSpeed);
	SetFieldOfView(NewFOV);

	if (bBlending && FMath::IsNearlyEqual(CachedSpringArm->TargetArmLength, TargetArmLength, 0.5f)
		&& FMath::IsNearlyEqual(GetFieldOfView(), TargetFOV, 0.25f))
	{
		bBlending = false;
		bInstantSwap = false;
	}
}
