using UnityEngine;
using OmnitrixV5.Core;
using OmnitrixV5.Devices;

namespace OmnitrixV5.Ar
{
    public sealed class WristAnchorController : MonoBehaviour
    {
        [SerializeField] private Camera arCamera;
        [SerializeField] private OmnitrixDeviceManager devices;
        [SerializeField] private Vector3 localWristOffset = Vector3.zero;
        [SerializeField, Range(4f, 35f)] private float positionSharpness = 19f;
        [SerializeField, Range(4f, 35f)] private float rotationSharpness = 17f;
        [SerializeField] private float holdTrackingSeconds = 0.22f;
        [SerializeField] private float hideAfterSeconds = 0.65f;
        [SerializeField, Range(0.2f, 0.9f)] private float manualPlacementDepth = 0.42f;

        private Transform _visual;
        private Vector3 _targetPosition;
        private Quaternion _targetRotation;
        private float _lastDetectionTime = -100f;
        private float _targetScale = 1f;
        private bool _hasPose;
        private bool _manualMode;
        private bool _manualPlaced;

        public bool HasTrackedWrist => !_manualMode && _hasPose &&
            Time.unscaledTime - _lastDetectionTime <= holdTrackingSeconds;
        public bool ManualMode => _manualMode;

        private void Awake()
        {
            if (arCamera == null) arCamera = Camera.main;
            if (devices != null) devices.DeviceChanged += OnDeviceChanged;
            if (devices != null && devices.CurrentDevice != null) OnDeviceChanged(devices.CurrentDevice);
        }

        public void SetCamera(Camera camera) => arCamera = camera;

        public void SetManualPlacement(bool enabled)
        {
            _manualMode = enabled;
            _manualPlaced = false;
            if (_visual != null) _visual.gameObject.SetActive(false);
        }

        public bool PlaceManualAt(Vector2 screenPosition)
        {
            if (!_manualMode || arCamera == null || _visual == null) return false;

            Ray ray = arCamera.ScreenPointToRay(screenPosition);
            _targetPosition = ray.GetPoint(manualPlacementDepth);
            _targetRotation = Quaternion.LookRotation(-arCamera.transform.forward, arCamera.transform.up);
            _targetScale = 1f;
            _lastDetectionTime = Time.unscaledTime;
            _manualPlaced = true;
            _visual.gameObject.SetActive(true);
            return true;
        }

        public void OnLandmarks(Vector3[] landmarks, HandGesture gesture)
        {
            if (_manualMode || landmarks == null || landmarks.Length < 21 || arCamera == null) return;

            Vector3 wrist = landmarks[0];
            Vector3 middleMcp = landmarks[9];
            Vector3 indexMcp = landmarks[5];
            Vector3 pinkyMcp = landmarks[17];
            Vector3 palm = middleMcp - wrist;
            float palmWidthNormalized = Vector2.Distance(
                new Vector2(indexMcp.x, indexMcp.y),
                new Vector2(pinkyMcp.x, pinkyMcp.y));
            if (palmWidthNormalized < 0.015f) return;

            float palmWidthPixels = palmWidthNormalized * Screen.width;
            float focalPixels = Screen.height / (2f * Mathf.Tan(arCamera.fieldOfView * Mathf.Deg2Rad * 0.5f));
            float depth = OmnitrixRules.EstimateDepth(focalPixels, palmWidthPixels);
            Vector2 wristScreen = new Vector2(wrist.x * Screen.width, (1f - wrist.y) * Screen.height);
            Vector2 palmScreenPixels = new Vector2(palm.x * Screen.width, -palm.y * Screen.height);
            Vector2 watchScreen = wristScreen + palmScreenPixels * 0.13f;

            Ray ray = arCamera.ScreenPointToRay(watchScreen);
            _targetPosition = ray.GetPoint(depth) + arCamera.transform.TransformVector(localWristOffset);

            Vector2 indexScreen = new Vector2(indexMcp.x, indexMcp.y);
            Vector2 pinkyScreen = new Vector2(pinkyMcp.x, pinkyMcp.y);
            float roll = Mathf.Atan2(pinkyScreen.y - indexScreen.y, pinkyScreen.x - indexScreen.x) * Mathf.Rad2Deg;
            _targetRotation = arCamera.transform.rotation * Quaternion.Euler(0f, 0f, -roll);
            _targetScale = Mathf.Clamp(palmWidthPixels * 0.0042f, 0.72f, 1.35f);
            _lastDetectionTime = Time.unscaledTime;
            _hasPose = true;

            if (_visual != null) _visual.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_visual == null) return;

            if (_manualMode)
            {
                if (!_manualPlaced)
                {
                    _visual.gameObject.SetActive(false);
                    return;
                }
                _visual.gameObject.SetActive(true);
                SmoothVisual();
                return;
            }

            float lostFor = Time.unscaledTime - _lastDetectionTime;
            if (lostFor > hideAfterSeconds)
            {
                _visual.gameObject.SetActive(false);
                return;
            }

            if (lostFor <= holdTrackingSeconds)
            {
                _visual.gameObject.SetActive(true);
                SmoothVisual();
            }
        }

        private void SmoothVisual()
        {
            _visual.position = OmnitrixRules.SmoothPosition(
                _visual.position, _targetPosition, Time.unscaledDeltaTime, positionSharpness);
            float alpha = 1f - Mathf.Exp(-rotationSharpness * Time.unscaledDeltaTime);
            _visual.rotation = Quaternion.Slerp(_visual.rotation, _targetRotation, alpha);
            float scale = Mathf.Lerp(_visual.localScale.x, _targetScale, alpha);
            _visual.localScale = Vector3.one * scale;
        }

        private void OnDeviceChanged(OmnitrixDeviceProfile profile)
        {
            if (_visual != null) Destroy(_visual.gameObject);
            _visual = null;

            if (profile == null || !profile.IsReady || profile.watchPrefab == null)
            {
                Debug.LogWarning("[Omnitrix V5] No production-approved 3D watch prefab is assigned. The app will not render a substitute watch.");
                return;
            }

            GameObject instance = Instantiate(profile.watchPrefab, _targetPosition, _targetRotation);
            instance.name = "Omnitrix Wrist Model — " + profile.displayName;
            _visual = instance.transform;
            _visual.localScale = Vector3.one;
            instance.SetActive(_manualMode ? _manualPlaced : HasTrackedWrist);
        }

        private void OnDestroy()
        {
            if (devices != null) devices.DeviceChanged -= OnDeviceChanged;
            if (_visual != null) Destroy(_visual.gameObject);
        }
    }
}
