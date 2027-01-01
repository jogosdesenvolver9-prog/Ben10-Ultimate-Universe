using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using OmnitrixV5.Core;

namespace OmnitrixV5.Ar
{
    [RequireComponent(typeof(ARCameraManager))]
    public sealed class HandTrackingController : MonoBehaviour
    {
        [SerializeField] private ARCameraManager cameraManager;
        [SerializeField, Range(0.05f, 0.5f)] private float inferenceInterval = 0.12f;
        [SerializeField, Range(160, 640)] private int analysisWidth = 320;
        [SerializeField] private int imageRotationDegrees;
        private readonly AndroidMediaPipeBridge _bridge = new AndroidMediaPipeBridge();
        private float _nextInferenceTime;
        private bool _warnedMissingBridge;

        public event Action<Vector3[], HandGesture> LandmarksUpdated;
        public bool IsReady => _bridge.IsReady;

        private void Awake()
        {
            if (cameraManager == null) cameraManager = GetComponent<ARCameraManager>();
        }

        private void Start()
        {
            if (!_bridge.Initialize())
            {
                _warnedMissingBridge = true;
                Debug.LogWarning("[Omnitrix V5] Native MediaPipe bridge is only available in an Android build. Hand tracking is not simulated in the Editor.");
            }
        }

        private void Update()
        {
            if (!_bridge.IsReady || cameraManager == null || Time.unscaledTime < _nextInferenceTime) return;
            _nextInferenceTime = Time.unscaledTime + inferenceInterval;
            ProcessCameraFrame();
            ConsumeLatestResult();
        }

        private void ProcessCameraFrame()
        {
            if (!cameraManager.TryAcquireLatestCpuImage(out XRCpuImage image)) return;
            try
            {
                int width = Mathf.Min(analysisWidth, image.width);
                int height = Mathf.Max(1, Mathf.RoundToInt(image.height * (width / (float)image.width)));
                var conversion = new XRCpuImage.ConversionParams
                {
                    inputRect = new RectInt(0, 0, image.width, image.height),
                    outputDimensions = new Vector2Int(width, height),
                    outputFormat = TextureFormat.RGBA32,
                    transformation = XRCpuImage.Transformation.MirrorY
                };

                int byteCount = image.GetConvertedDataSize(conversion);
                using (NativeArray<byte> buffer = new NativeArray<byte>(byteCount, Allocator.Temp, NativeArrayOptions.UninitializedMemory))
                {
                    image.Convert(conversion, buffer);
                    _bridge.SubmitFrame(buffer.ToArray(), width, height, imageRotationDegrees);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Omnitrix V5] Camera frame conversion failed: " + exception.Message);
            }
            finally
            {
                image.Dispose();
            }
        }

        private void ConsumeLatestResult()
        {
            float[] values = _bridge.GetLatestLandmarks();
            if (values == null || values.Length < 63)
            {
                LandmarksUpdated?.Invoke(null, HandGesture.Unknown);
                return;
            }
            Vector3[] points = new Vector3[21];
            for (int i = 0; i < 21; i++)
                points[i] = new Vector3(values[i * 3], values[i * 3 + 1], values[i * 3 + 2]);

            HandGesture gesture = OmnitrixRules.ClassifyGesture(points);
            LandmarksUpdated?.Invoke(points, gesture);
        }

        private void OnDestroy()
        {
            _bridge.Dispose();
        }
    }
}
