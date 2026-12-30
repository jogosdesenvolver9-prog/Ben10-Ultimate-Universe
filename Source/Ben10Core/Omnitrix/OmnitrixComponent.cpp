#include "Omnitrix/OmnitrixComponent.h"
#include "Omnitrix/OmnitrixAlienData.h"
#include "Characters/BenCharacter.h"
#include "Ben10Core.h"

UOmnitrixComponent::UOmnitrixComponent()
{
	PrimaryComponentTick.bCanEverTick = true;
}

void UOmnitrixComponent::BeginPlay()
{
	Super::BeginPlay();
	SetState(EOmnitrixState::Idle);
	UE_LOG(LogBen10, Log, TEXT("[Stage1] Omnitrix online. Roster=%d"), Roster.Num());
}

void UOmnitrixComponent::TickComponent(float DeltaTime, ELevelTick TickType, FActorComponentTickFunction* ThisTickFunction)
{
	Super::TickComponent(DeltaTime, TickType, ThisTickFunction);

	StateTimer += DeltaTime;

	switch (State)
	{
	case EOmnitrixState::Transforming:
		if (StateTimer >= TransformDuration)
		{
			SetState(EOmnitrixState::Transformed);
			if (UOmnitrixAlienData* Alien = GetSelectedAlien())
			{
				if (ABenCharacter* Ben = Cast<ABenCharacter>(GetOwner()))
				{
					Ben->ApplyAlienProfile(Alien->AlienId, Alien->WalkSpeed, Alien->RunSpeed,
						Alien->JumpZVelocity, Alien->CapsuleSize);
				}
			}
		}
		break;

	case EOmnitrixState::Recharging:
		RechargeRemaining = FMath::Max(0.f, RechargeRemaining - DeltaTime);
		if (RechargeRemaining <= 0.f)
		{
			SetState(EOmnitrixState::Idle);
		}
		break;

	default:
		break;
	}
}

void UOmnitrixComponent::SetState(EOmnitrixState NewState)
{
	if (State == NewState) { return; }
	const EOmnitrixState Old = State;
	State = NewState;
	StateTimer = 0.f;
	OnStateChanged.Broadcast(NewState, Old);
}

UOmnitrixAlienData* UOmnitrixComponent::GetSelectedAlien() const
{
	return Roster.IsValidIndex(SelectedIndex) ? Roster[SelectedIndex] : nullptr;
}

void UOmnitrixComponent::OpenSelection()
{
	if (State == EOmnitrixState::Recharging || State == EOmnitrixState::Transforming) { return; }
	SetState(EOmnitrixState::Selecting);
}

void UOmnitrixComponent::CloseSelection()
{
	if (State == EOmnitrixState::Selecting)
	{
		SetState(EOmnitrixState::Idle);
	}
}

void UOmnitrixComponent::CycleSelection(int32 Direction)
{
	if (Roster.Num() == 0) { return; }
	SelectedIndex = (SelectedIndex + Direction + Roster.Num()) % Roster.Num();
}

bool UOmnitrixComponent::RequestTransform()
{
	if (State == EOmnitrixState::Recharging || State == EOmnitrixState::Transforming
		|| State == EOmnitrixState::Transformed)
	{
		UE_LOG(LogBen10, Verbose, TEXT("[Stage1] Transform refused (state=%d)."), (int32)State);
		return false;
	}

	UOmnitrixAlienData* Alien = GetSelectedAlien();
	if (!Alien)
	{
		UE_LOG(LogBen10, Warning, TEXT("[Stage1] Transform refused: roster empty."));
		return false;
	}

	SetState(EOmnitrixState::Transforming);
	BP_OnTransformStarted(Alien);
	return true;
}

bool UOmnitrixComponent::RevertToHuman()
{
	if (State != EOmnitrixState::Transformed && State != EOmnitrixState::TimedOut)
	{
		return false;
	}

	if (ABenCharacter* Ben = Cast<ABenCharacter>(GetOwner()))
	{
		Ben->RestoreHumanProfile();
	}

	RechargeRemaining = GetSelectedAlien() ? GetSelectedAlien()->RechargeTime : 12.f;
	SetState(EOmnitrixState::Recharging);
	BP_OnReverted();
	return true;
}

float UOmnitrixComponent::GetRechargeProgress() const
{
	const float Total = GetSelectedAlien() ? GetSelectedAlien()->RechargeTime : 12.f;
	return Total > 0.f ? 1.f - FMath::Clamp(RechargeRemaining / Total, 0.f, 1.f) : 1.f;
}
