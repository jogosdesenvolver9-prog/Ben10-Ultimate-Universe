using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using OmnitrixV5.Aliens;
using OmnitrixV5.Ar;
using OmnitrixV5.Core;
using OmnitrixV5.Devices;

namespace OmnitrixV5.UI
{
    public sealed class OmnitrixUIController : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private OmnitrixAppController appController;
        [SerializeField] private ArSessionBootstrap arBootstrap;

        private Text _status;
        private Text _state;
        private Text _device;
        private Text _alienCount;
        private Text _toast;
        private Text _masterStatus;
        private InputField _codeInput;
        private GameObject _alienPanel;
        private GameObject _devicePanel;
        private GameObject _codesPanel;
        private GameObject _masterPanel;
        private bool _masterPanelBuilt;
        private bool _masterUnlocked;
        private readonly List<GameObject> _generatedRows = new List<GameObject>();

        private static readonly Color PanelColor = new Color(0.018f, 0.055f, 0.034f, 0.94f);
        private static readonly Color Accent = new Color(0.65f, 1f, 0.36f, 1f);
        private static readonly Color Muted = new Color(0.66f, 0.77f, 0.67f, 1f);

        private void Awake()
        {
            if (appController == null) appController = FindFirstObjectByType<OmnitrixAppController>();
            if (arBootstrap == null) arBootstrap = FindFirstObjectByType<ArSessionBootstrap>();
            if (canvas == null) BuildCanvas();
            if (arBootstrap != null) arBootstrap.StatusChanged += SetStatus;
        }

        private void OnDestroy()
        {
            if (arBootstrap != null) arBootstrap.StatusChanged -= SetStatus;
        }

        public void Bind(OmnitrixAppController app, ArSessionBootstrap bootstrap)
        {
            if (arBootstrap != null) arBootstrap.StatusChanged -= SetStatus;
            appController = app;
            arBootstrap = bootstrap;
            if (arBootstrap != null) arBootstrap.StatusChanged += SetStatus;
        }

        private void BuildCanvas()
        {
            GameObject canvasObject = new GameObject("Omnitrix V5 HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.layer = LayerMask.NameToLayer("UI");
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject top = CreatePanel("Header Panel", canvas.transform, new Vector2(0.04f, 0.90f), new Vector2(0.96f, 0.985f), PanelColor);
            CreateText("OMNITRIX", top.transform, new Vector2(0.04f, 0.38f), new Vector2(0.65f, 0.92f), 34, Accent, TextAnchor.MiddleLeft);
            CreateText("ULTIMATE AR  /  V5.0.0", top.transform, new Vector2(0.04f, 0.04f), new Vector2(0.65f, 0.42f), 17, Muted, TextAnchor.MiddleLeft);
            _state = CreateText("SYSTEM: BOOTING", top.transform, new Vector2(0.65f, 0.53f), new Vector2(0.97f, 0.95f), 18, Accent, TextAnchor.MiddleRight);
            _device = CreateText("DEVICE: MODEL PENDING", top.transform, new Vector2(0.54f, 0.08f), new Vector2(0.97f, 0.48f), 14, Muted, TextAnchor.MiddleRight);

            GameObject statusPanel = CreatePanel("System Status", canvas.transform, new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.89f), PanelColor);
            _status = CreateText("Preparando câmera e serviço ARCore…", statusPanel.transform, new Vector2(0.025f, 0.05f), new Vector2(0.38f, 0.95f), 13, Muted, TextAnchor.MiddleCenter);
            CreateButton("MANUAL", statusPanel.transform, new Vector2(0.40f, 0.12f), new Vector2(0.57f, 0.88f), () => appController?.ToggleManualPlacement());
            CreateButton("GRAF.", statusPanel.transform, new Vector2(0.59f, 0.12f), new Vector2(0.77f, 0.88f), () => appController?.CycleGraphicsProfile());
            CreateButton("RETRY", statusPanel.transform, new Vector2(0.79f, 0.12f), new Vector2(0.97f, 0.88f), RetryArButton);

            GameObject bottom = CreatePanel("Control Deck", canvas.transform, new Vector2(0.04f, 0.025f), new Vector2(0.96f, 0.17f), PanelColor);
            _alienCount = CreateText("ALIENS PRONTOS: 0", bottom.transform, new Vector2(0.03f, 0.72f), new Vector2(0.97f, 0.97f), 16, Accent, TextAnchor.MiddleCenter);
            CreateButton("DISPOSITIVOS", bottom.transform, new Vector2(0.02f, 0.38f), new Vector2(0.24f, 0.69f), () => OpenDevicePanel(FindFirstObjectByType<OmnitrixDeviceManager>()));
            CreateButton("ALIENS", bottom.transform, new Vector2(0.27f, 0.38f), new Vector2(0.49f, 0.69f), () => OpenAlienPanel(FindFirstObjectByType<AlienCatalogService>()));
            CreateButton("TRANSFORMAR", bottom.transform, new Vector2(0.52f, 0.38f), new Vector2(0.75f, 0.69f), () => appController?.TryTransform());
            CreateButton("HABILIDADE", bottom.transform, new Vector2(0.78f, 0.38f), new Vector2(0.98f, 0.69f), () => appController?.TryUseSelectedAbility());
            CreateButton("CÓDIGOS SECRETOS", bottom.transform, new Vector2(0.03f, 0.04f), new Vector2(0.48f, 0.32f), OpenCodesPanel);
            CreateButton("MASTER CONTROL", bottom.transform, new Vector2(0.52f, 0.04f), new Vector2(0.97f, 0.32f), OpenMasterPanel);

            _toast = CreateText(string.Empty, canvas.transform, new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.24f), 18, Accent, TextAnchor.MiddleCenter);
            _toast.gameObject.SetActive(false);

            _alienPanel = CreateModal("ALIEN DATABASE");
            _devicePanel = CreateModal("DEVICE ARCHIVE");
            _codesPanel = CreateModal("SECRET CODE TERMINAL");
            _masterPanel = CreateModal("MASTER CONTROL");
        }

        private GameObject CreateModal(string title)
        {
            GameObject panel = CreatePanel(title, canvas.transform, new Vector2(0.06f, 0.25f), new Vector2(0.94f, 0.78f), PanelColor);
            panel.SetActive(false);
            CreateText(title, panel.transform, new Vector2(0.04f, 0.89f), new Vector2(0.82f, 0.99f), 28, Accent, TextAnchor.MiddleLeft);
            CreateButton("FECHAR", panel.transform, new Vector2(0.82f, 0.90f), new Vector2(0.97f, 0.99f), ClosePanelsButton);
            return panel;
        }

        public void SetStatus(string message, bool fatal)
        {
            if (_status == null) return;
            _status.text = (fatal ? "AR ERROR / " : "LIVE STATUS / ") + message;
            _status.color = fatal ? new Color(1f, 0.55f, 0.4f) : Muted;
        }

        public void SetDevice(OmnitrixDeviceProfile profile)
        {
            if (_device != null)
                _device.text = profile != null ? "DEVICE: " + profile.displayName.ToUpperInvariant() : "DEVICE: MODEL PENDING";
        }

        public void SetPlayableAlienCount(int count)
        {
            if (_alienCount != null) _alienCount.text = "ALIENS PRONTOS: " + count;
        }

        public void SetOmnitrixState(OmnitrixState state)
        {
            if (_state != null) _state.text = "SYSTEM: " + state.ToString().ToUpperInvariant();
        }

        public void SetMasterControl(bool unlocked)
        {
            _masterUnlocked = unlocked;
            if (_masterStatus != null)
                _masterStatus.text = unlocked ? "STATUS: MASTER CONTROL ONLINE" : "STATUS: LOCKED — VALIDATE MASTER-10";
        }

        public void OpenAlienPanel(AlienCatalogService catalog)
        {
            ClosePanels(false);
            _alienPanel.SetActive(true);
            ClearRows();
            if (catalog == null) return;

            float y = 0.84f;
            foreach (AlienDefinition alien in catalog.Definitions)
            {
                if (alien == null) continue;
                bool playable = alien.IsPlayable;
                string label = alien.displayName.ToUpperInvariant() + (playable ? "  /  READY" : "  /  ASSETS PENDING");
                Action action = playable
                    ? (Action)(() => appController?.SelectAlien(alien))
                    : () => ShowToast("Modelo, rig, animações e áudio ainda não foram validados.");
                GameObject row = CreateButton(label, _alienPanel.transform,
                    new Vector2(0.05f, y - 0.055f), new Vector2(0.95f, y), action);
                row.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                _generatedRows.Add(row);
                y -= 0.073f;
                if (y < 0.09f) break;
            }

            if (catalog.Definitions.Count == 0)
                CreateText("Nenhum AlienDefinition foi importado.", _alienPanel.transform,
                    new Vector2(0.06f, 0.45f), new Vector2(0.94f, 0.6f), 18, Muted, TextAnchor.MiddleCenter);
        }

        public void OpenDevicePanel(OmnitrixDeviceManager manager)
        {
            ClosePanels(true);
            _devicePanel.SetActive(true);
            ClearRows();
            if (manager == null) return;

            float y = 0.84f;
            foreach (OmnitrixDeviceProfile profile in manager.Devices)
            {
                if (profile == null) continue;
                bool ready = profile.IsReady;
                string label = profile.displayName.ToUpperInvariant() + (ready ? "  /  READY" : "  /  MODEL REVIEW REQUIRED");
                Action action = ready
                    ? (Action)(() => appController?.SelectDevice(profile))
                    : () => ShowToast("Este modelo ainda precisa de revisão visual e aprovação de produção.");
                GameObject row = CreateButton(label, _devicePanel.transform,
                    new Vector2(0.05f, y - 0.065f), new Vector2(0.95f, y), action);
                row.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                _generatedRows.Add(row);
                y -= 0.09f;
            }
        }

        private void OpenCodesPanel()
        {
            ClosePanels(true);
            _codesPanel.SetActive(true);
            if (_codeInput == null)
            {
                GameObject inputObject = CreatePanel("Code Input", _codesPanel.transform,
                    new Vector2(0.07f, 0.52f), new Vector2(0.93f, 0.67f), new Color(0.02f,0.08f,0.04f,1f));
                _codeInput = inputObject.AddComponent<InputField>();
                Text valueText = CreateText(string.Empty, inputObject.transform,
                    new Vector2(0.03f,0.08f), new Vector2(0.97f,0.92f), 20, Accent, TextAnchor.MiddleCenter);
                _codeInput.textComponent = valueText;
                _codeInput.characterLimit = 24;
                Text placeholder = CreateText("ENTER SECRET CODE", inputObject.transform,
                    new Vector2(0.03f,0.08f), new Vector2(0.97f,0.92f), 18, Muted, TextAnchor.MiddleCenter);
                _codeInput.placeholder = placeholder;
                _codeInput.targetGraphic = inputObject.GetComponent<Image>();
                CreateButton("VALIDAR CÓDIGO", _codesPanel.transform,
                    new Vector2(0.25f,0.37f), new Vector2(0.75f,0.49f), SubmitCode);
            }
        }

        private void OpenMasterPanel()
        {
            ClosePanels(true);
            _masterPanel.SetActive(true);
            if (_masterPanelBuilt) return;
            _masterStatus = CreateText(_masterUnlocked ? "STATUS: MASTER CONTROL ONLINE" : "STATUS: LOCKED — VALIDATE MASTER-10",
                _masterPanel.transform, new Vector2(0.08f,0.50f), new Vector2(0.92f,0.72f), 18, Accent, TextAnchor.MiddleCenter);
            CreateText("Master Control removes the standard recharge gate and unlocks rapid alien switching. It does not unlock missing model assets.", _masterPanel.transform,
                new Vector2(0.08f,0.32f), new Vector2(0.92f,0.48f), 15, Muted, TextAnchor.MiddleCenter);
            CreateButton("OPEN SECRET CODES", _masterPanel.transform,
                new Vector2(0.25f,0.17f), new Vector2(0.75f,0.29f), OpenCodesPanel);
            _masterPanelBuilt = true;
        }

        private void SubmitCode()
        {
            appController?.RedeemCode(_codeInput != null ? _codeInput.text : string.Empty);
            if (_codeInput != null) _codeInput.text = string.Empty;
        }

        public void RetryArButton()
        {
            arBootstrap?.Retry();
        }

        public void ShowToast(string message)
        {
            if (_toast == null) return;
            _toast.text = message;
            _toast.gameObject.SetActive(true);
            CancelInvoke(nameof(HideToast));
            Invoke(nameof(HideToast), 2.8f);
        }

        private void HideToast()
        {
            if (_toast != null) _toast.gameObject.SetActive(false);
        }

        private void ClosePanelsButton()
        {
            ClosePanels(true);
        }

        private void ClosePanels(bool notifySelection)
        {
            if (_alienPanel != null) _alienPanel.SetActive(false);
            if (_devicePanel != null) _devicePanel.SetActive(false);
            if (_codesPanel != null) _codesPanel.SetActive(false);
            if (_masterPanel != null) _masterPanel.SetActive(false);
            ClearRows();
            if (notifySelection) appController?.CloseSelection();
        }

        private void ClearRows()
        {
            foreach (GameObject row in _generatedRows)
                if (row != null) Destroy(row);
            _generatedRows.Clear();
        }

        private GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        private Text CreateText(string content, Transform parent, Vector2 anchorMin, Vector2 anchorMax, int size, Color color, TextAnchor alignment)
        {
            GameObject label = new GameObject("Text", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(parent, false);
            RectTransform rect = label.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Text text = label.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private GameObject CreateButton(string label, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Action action)
        {
            GameObject buttonObject = CreatePanel(label, parent, anchorMin, anchorMax, new Color(0.07f, 0.17f, 0.09f, 0.96f));
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            Text text = CreateText(label, buttonObject.transform, new Vector2(0.03f, 0.08f),
                new Vector2(0.97f, 0.92f), 17, Accent, TextAnchor.MiddleCenter);
            text.fontStyle = FontStyle.Bold;
            button.onClick.AddListener(() => action?.Invoke());
            return buttonObject;
        }
    }
}
