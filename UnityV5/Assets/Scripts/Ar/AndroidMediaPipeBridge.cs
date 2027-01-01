using UnityEngine;

namespace OmnitrixV5.Ar
{
    public sealed class AndroidMediaPipeBridge : System.IDisposable
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _tracker;
#endif
        public bool IsReady { get; private set; }

        public bool Initialize()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    _tracker = new AndroidJavaObject("com.kaikodev.omnitrixvision.OmnitrixHandTracker", activity);
                    IsReady = _tracker.Call<bool>("initialize");
                }
            }
            catch (System.Exception exception)
            {
                Debug.LogError("[Omnitrix V5] MediaPipe initialization failed: " + exception);
                IsReady = false;
            }
#else
            IsReady = false;
#endif
            return IsReady;
        }

        public void SubmitFrame(byte[] rgba, int width, int height, int rotationDegrees)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (IsReady && rgba != null && rgba.Length > 0)
                _tracker.Call("detect", rgba, width, height, rotationDegrees);
#endif
        }

        public float[] GetLatestLandmarks()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (IsReady) return _tracker.Call<float[]>("getLatestLandmarks");
#endif
            return null;
        }

        public void Dispose()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_tracker != null)
            {
                try { _tracker.Call("close"); }
                catch (System.Exception exception) { Debug.LogWarning(exception.Message); }
                _tracker.Dispose();
                _tracker = null;
            }
#endif
            IsReady = false;
        }
    }
}
