using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using OmnitrixV5.Aliens;
using OmnitrixV5.Ar;
using OmnitrixV5.Audio;
using OmnitrixV5.Devices;
using OmnitrixV5.UI;

namespace OmnitrixV5.Core
{
    public sealed class OmnitrixAppController : MonoBehaviour
    {
        [SerializeField] private OmnitrixStateMachine stateMachine;
        [SerializeField] private AlienCatalogService alienCatalog;
        [SerializeField] private OmnitrixDeviceManager deviceManager;
        [SerializeField] private SecretCodeService codeService;
        [SerializeField] private HandTrackingController handTracker;
        [SerializeField] private WristAnchorController wristAnchor;
        [SerializeField] private TransformationDirector transformationDirector;
        [SerializeField] private OmnitrixUIController ui;
        [SerializeField] private OmnitrixAudioBus audioBus;
        [SerializeField] private MobileQualityController qualityController;

        private readonly Dictionary<string, float> _abilityReadyTimes = new Dictionary<string, float>();
        private float _fistStartedAt = -1f;
        private bool _fistTriggered;
        private bool _pinchWasActive;

        private void Awake()
        {
            if (stateMachine == null) stateMachine = FindFirstObjectByType<OmnitrixStateMachine>();
            if (alienCatalog == null) alienCatalog = FindFirstObjectByType<AlienCatalogService>();
            if (deviceManager == null) deviceManager = FindFirstObjectByType<OmnitrixDeviceManager>();
            if (codeService == null) codeService = FindFirstObjectByType<SecretCodeService>();
            if (handTracker == null) handTracker = FindFirstObjectByType<HandTrackingController>();
            if (wristAnchor == null) wristAnchor = FindFirstObjectByType<WristAnchorController>();
            if (transformationDirector == null) transformationDirector = FindFirstObjectByType<TransformationDirector>();
            if (ui == null) ui = FindFirstObjectByType<OmnitrixUIController>();
            if (audioBus == null) audioBus = FindFirstObjectByType<OmnitrixAudioBus>();
            if (qualityController == null) qualityController = FindFirstObjectByType<MobileQualityController>();
        }

        private void OnEnable()
        {
            if (handTracker != null) handTracker.LandmarksUpdated += OnLandmarks;
            if (codeService != null) codeService.CodeRedeemed += OnCodeRedeemed;
            if (stateMachine != null) stateMachine.StateChanged += OnStateChanged;
        }

        private void Start()
        {
            if (handTracker != null && wristAnchor != null)
                handTracker.LandmarksUpdated += OnWristLandmarks;

            if (stateMachine != null) stateMachine.SetReady();
            audioBus?.Play(OmnitrixSoundEvent.Boot);
            if (codeService != null && codeService.MasterControlUnlocked)
            {
                stateMachine?.SetMasterControl(true);
                ui?.SetMasterControl(true);
            }
            RefreshUI();
        }

        private void OnDisable()
        {
            if (handTracker != null)
            {
                handTracker.LandmarksUpdated -= OnLandmarks;
                handTracker.LandmarksUpdated -= OnWristLandmarks;
            }
            if (codeService != null) codeService.CodeRedeemed -= OnCodeRedeemed;
            if (stateMachine != null) stateMachine.StateChanged -= OnStateChanged;
        }

        public bool SelectAlien(AlienDefinition alien)
        {
            if (stateMachine == null || !stateMachine.SelectAlien(alien))
            {
                ui?.ShowToast("Esse alienígena ainda não tem modelo, rig, animações e áudio validados.");
                audioBus?.Play(OmnitrixSoundEvent.Error);
                return false;
            }

            transformationDirector?.PreviewAlien(alien);
            audioBus?.Play(OmnitrixSoundEvent.Select);
            RefreshUI();
            return true;
        }

        public void SelectDevice(OmnitrixDeviceProfile profile)
        {
            if (deviceManager == null || !deviceManager.SetDevice(profile))
            {
                ui?.ShowToast("Este Omnitrix ainda não possui um modelo 3D importado e aprovado.");
                audioBus?.Play(OmnitrixSoundEvent.Error);
                return;
            }

            audioBus?.Play(OmnitrixSoundEvent.Dial);
            RefreshUI();
        }

        public void OpenSelection()
        {
            if (stateMachine != null && !stateMachine.OpenSelection())
            {
                ui?.ShowToast("O seletor está indisponível durante este estado do Omnitrix.");
                return;
            }
            ui?.OpenAlienPanel(alienCatalog);
        }

        public void CloseSelection()
        {
            stateMachine?.CloseSelection();
            RefreshUI();
        }

        public void CycleGraphicsProfile()
        {
            if (qualityController == null)
            {
                ui?.ShowToast("Controlador gráfico não configurado.");
                return;
            }
            qualityController.Cycle();
            ui?.ShowToast("PERFIL GRÁFICO: " + qualityController.CurrentLabel);
        }

        public void ToggleManualPlacement()
        {
            if (wristAnchor == null)
            {
                ui?.ShowToast("Sistema de posicionamento manual não está disponível.");
                return;
            }

            bool enable = !wristAnchor.ManualMode;
            wristAnchor.SetManualPlacement(enable);
            ui?.ShowToast(enable
                ? "MODO MANUAL: toque no ponto do pulso para posicionar o Omnitrix."
                : "MODO AUTOMÁTICO: aguardando landmarks da mão.");
        }

        public void TryTransform()
        {
            if (stateMachine == null || stateMachine.SelectedAlien == null)
            {
                ui?.ShowToast("Selecione um alienígena com recursos 3D completos primeiro.");
                audioBus?.Play(OmnitrixSoundEvent.Error);
                return;
            }

            if (deviceManager == null || deviceManager.CurrentDevice == null)
            {
                ui?.ShowToast("Importe e aprove o modelo 3D do Omnitrix antes de transformar.");
                audioBus?.Play(OmnitrixSoundEvent.Error);
                return;
            }

            if (!stateMachine.BeginTransform())
            {
                ui?.ShowToast("O Omnitrix não está pronto para iniciar outra transformação.");
                audioBus?.Play(OmnitrixSoundEvent.Error);
                return;
            }

            audioBus?.Play(OmnitrixSoundEvent.Transform);
            transformationDirector?.PlayTransformation(deviceManager.CurrentDevice, stateMachine.SelectedAlien);
            RefreshUI();
        }

        public void TryUseSelectedAbility()
        {
            if (stateMachine == null || stateMachine.State != OmnitrixState.Transformed)
            {
                ui?.ShowToast("Transforme-se antes de usar uma habilidade.");
                audioBus?.Play(OmnitrixSoundEvent.Error);
                return;
            }

            AlienDefinition alien = stateMachine.SelectedAlien;
            if (alien == null || !alien.HasPlayableAbility(0))
            {
                ui?.ShowToast("Habilidade indisponível: nenhum pacote completo de animação e efeito foi importado.");
                audioBus?.Play(OmnitrixSoundEvent.Error);
                return;
            }

            AlienAbilityDefinition ability = alien.abilities[0];
            string key = alien.alienId + ":" + ability.abilityId;
            if (_abilityReadyTimes.TryGetValue(key, out float readyAt) && Time.unscaledTime < readyAt)
            {
                ui?.ShowToast("Habilidade em recarga.");
                return;
            }

            if (transformationDirector == null || !transformationDirector.PlayAbility(alien, ability))
            {
                ui?.ShowToast("A animação ou o modelo desta habilidade não está pronto.");
                audioBus?.Play(OmnitrixSoundEvent.Error);
                return;
            }

            _abilityReadyTimes[key] = Time.unscaledTime + ability.cooldownSeconds;
            audioBus?.Play(OmnitrixSoundEvent.Confirm);
        }

        public void TryRevert()
        {
            if (stateMachine == null || !stateMachine.BeginRevert())
            {
                ui?.ShowToast("Nenhuma transformação ativa.");
                audioBus?.Play(OmnitrixSoundEvent.Error);
                return;
            }

            audioBus?.Play(OmnitrixSoundEvent.Revert);
            transformationDirector?.PlayRevert();
            StartCoroutine(CompleteRevertAfter(0.55f));
        }

        public void RedeemCode(string code)
        {
            if (codeService == null)
            {
                ui?.ShowToast("Banco de códigos não configurado.");
                audioBus?.Play(OmnitrixSoundEvent.Error);
                return;
            }

            bool accepted = codeService.TryRedeem(code, out string message);
            ui?.ShowToast(message);
            audioBus?.Play(accepted ? OmnitrixSoundEvent.Unlock : OmnitrixSoundEvent.Error);
            if (accepted) RefreshUI();
        }

        private IEnumerator CompleteRevertAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            stateMachine?.CompleteRevert();
            RefreshUI();
        }

        private void OnLandmarks(Vector3[] landmarks, HandGesture gesture)
        {
            float now = Time.unscaledTime;
            if (gesture == HandGesture.Fist)
            {
                if (_fistStartedAt < 0f) _fistStartedAt = now;
                if (!_fistTriggered && now - _fistStartedAt >= 0.72f)
                {
                    _fistTriggered = true;
                    if (stateMachine != null && stateMachine.State == OmnitrixState.Transformed) TryRevert();
                    else TryTransform();
                }
            }
            else
            {
                _fistStartedAt = -1f;
                _fistTriggered = false;
            }

            bool pinch = gesture == HandGesture.Pinch;
            if (pinch && !_pinchWasActive) OpenSelection();
            _pinchWasActive = pinch;
        }

        private void OnWristLandmarks(Vector3[] landmarks, HandGesture gesture)
        {
            wristAnchor?.OnLandmarks(landmarks, gesture);
        }

        private void OnStateChanged(OmnitrixState next, OmnitrixState previous)
        {
            if (next == OmnitrixState.Transformed)
                transformationDirector?.PlayAlienPresentation(stateMachine.SelectedAlien);

            ui?.SetOmnitrixState(next);
            RefreshUI();
        }

        private void OnCodeRedeemed(SecretReward reward, string label)
        {
            if (reward == SecretReward.MasterControl)
            {
                stateMachine?.SetMasterControl(true);
                ui?.SetMasterControl(true);
            }
            ui?.ShowToast(label + " desbloqueado.");
        }

        private void RefreshUI()
        {
            ui?.SetDevice(deviceManager != null ? deviceManager.CurrentDevice : null);
            ui?.SetPlayableAlienCount(alienCatalog != null ? alienCatalog.PlayableCount : 0);
            ui?.SetOmnitrixState(stateMachine != null ? stateMachine.State : OmnitrixState.Error);
        }
    }
}
