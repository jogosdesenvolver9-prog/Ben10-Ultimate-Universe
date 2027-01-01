using System;
using UnityEngine;
using OmnitrixV5.Aliens;

namespace OmnitrixV5.Core
{
    public enum OmnitrixState
    {
        Booting, Ready, Selecting, Transforming, Transformed, Reverting, Recharging, Error
    }

    public sealed class OmnitrixStateMachine : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float transformationDuration = 1.5f;
        [SerializeField, Min(0f)] private float rechargeDuration = 6f;

        public OmnitrixState State { get; private set; } = OmnitrixState.Booting;
        public AlienDefinition SelectedAlien { get; private set; }
        public float RechargeRemaining { get; private set; }
        public event Action<OmnitrixState, OmnitrixState> StateChanged;

        private float _transitionTimer;
        private bool _masterControl;

        public void SetMasterControl(bool enabled) => _masterControl = enabled;

        public void SetReady()
        {
            if (State == OmnitrixState.Booting || State == OmnitrixState.Error)
                ChangeState(OmnitrixState.Ready);
        }

        public bool OpenSelection()
        {
            if (State == OmnitrixState.Transforming || State == OmnitrixState.Transformed || State == OmnitrixState.Reverting)
                return false;
            if (State == OmnitrixState.Recharging && !_masterControl) return false;
            ChangeState(OmnitrixState.Selecting);
            return true;
        }

        public bool SelectAlien(AlienDefinition alien)
        {
            if (alien == null || !alien.IsPlayable) return false;
            if (State == OmnitrixState.Transforming || State == OmnitrixState.Transformed || State == OmnitrixState.Reverting) return false;
            if (State == OmnitrixState.Recharging && !_masterControl) return false;
            SelectedAlien = alien;
            ChangeState(OmnitrixState.Selecting);
            return true;
        }

        public void CloseSelection()
        {
            if (State == OmnitrixState.Selecting) ChangeState(OmnitrixState.Ready);
        }

        public bool BeginTransform()
        {
            if (SelectedAlien == null || !SelectedAlien.IsPlayable) return false;
            if (State == OmnitrixState.Transforming || State == OmnitrixState.Transformed || State == OmnitrixState.Reverting) return false;
            if (State == OmnitrixState.Recharging && !_masterControl) return false;
            _transitionTimer = transformationDuration;
            ChangeState(OmnitrixState.Transforming);
            return true;
        }

        public bool BeginRevert()
        {
            if (State != OmnitrixState.Transformed) return false;
            ChangeState(OmnitrixState.Reverting);
            return true;
        }

        public void CompleteRevert()
        {
            if (State != OmnitrixState.Reverting) return;
            if (_masterControl)
            {
                RechargeRemaining = 0f;
                ChangeState(OmnitrixState.Ready);
            }
            else
            {
                RechargeRemaining = rechargeDuration;
                ChangeState(OmnitrixState.Recharging);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (State == OmnitrixState.Transforming)
            {
                _transitionTimer -= dt;
                if (_transitionTimer <= 0f) ChangeState(OmnitrixState.Transformed);
            }
            else if (State == OmnitrixState.Recharging)
            {
                RechargeRemaining = Mathf.Max(0f, RechargeRemaining - dt);
                if (RechargeRemaining <= 0f) ChangeState(OmnitrixState.Ready);
            }
        }

        public void SetError() => ChangeState(OmnitrixState.Error);

        private void ChangeState(OmnitrixState next)
        {
            if (State == next) return;
            OmnitrixState previous = State;
            State = next;
            StateChanged?.Invoke(next, previous);
        }
    }
}
