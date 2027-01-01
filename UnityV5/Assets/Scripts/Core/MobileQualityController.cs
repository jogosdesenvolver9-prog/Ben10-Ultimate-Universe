using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OmnitrixV5.Core
{
    public enum MobileGraphicsTier { Economy, Balanced, Quality }

    [DefaultExecutionOrder(-200)]
    public sealed class MobileQualityController : MonoBehaviour
    {
        [SerializeField] private bool autoDetectOnStartup = true;
        [SerializeField] private MobileGraphicsTier initialTier = MobileGraphicsTier.Balanced;

        public MobileGraphicsTier CurrentTier { get; private set; }
        public string CurrentLabel => CurrentTier.ToString().ToUpperInvariant();

        private UniversalRenderPipelineAsset _urp;

        private void Awake()
        {
            _urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_urp == null)
                _urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;

            MobileGraphicsTier selected = autoDetectOnStartup ? DetectTier() : initialTier;
            Apply(selected);
        }

        public MobileGraphicsTier DetectTier()
        {
            int ramMb = SystemInfo.systemMemorySize;
            int gpuMb = SystemInfo.graphicsMemorySize;
            int cores = SystemInfo.processorCount;

            if ((ramMb > 0 && ramMb < 3500) ||
                (gpuMb > 0 && gpuMb < 900) ||
                (cores > 0 && cores <= 4))
                return MobileGraphicsTier.Economy;

            if (ramMb >= 7000 && gpuMb >= 2500 && cores >= 8)
                return MobileGraphicsTier.Quality;

            return MobileGraphicsTier.Balanced;
        }

        public void Cycle()
        {
            MobileGraphicsTier next = CurrentTier switch
            {
                MobileGraphicsTier.Economy => MobileGraphicsTier.Balanced,
                MobileGraphicsTier.Balanced => MobileGraphicsTier.Quality,
                _ => MobileGraphicsTier.Economy
            };
            Apply(next);
        }

        public void Apply(MobileGraphicsTier tier)
        {
            CurrentTier = tier;
            QualitySettings.vSyncCount = 0;
            QualitySettings.streamingMipmapsActive = true;

            switch (tier)
            {
                case MobileGraphicsTier.Economy:
                    Application.targetFrameRate = 30;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.shadowDistance = 0f;
                    QualitySettings.lodBias = 0.65f;
                    QualitySettings.maximumLODLevel = 1;
                    ApplyUrp(0.68f, 1);
                    ScalableBufferManager.ResizeBuffers(0.72f, 0.72f);
                    break;

                case MobileGraphicsTier.Quality:
                    Application.targetFrameRate = 60;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowDistance = 18f;
                    QualitySettings.lodBias = 1.25f;
                    QualitySettings.maximumLODLevel = 0;
                    ApplyUrp(1f, 2);
                    ScalableBufferManager.ResizeBuffers(1f, 1f);
                    break;

                default:
                    Application.targetFrameRate = 45;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowDistance = 8f;
                    QualitySettings.lodBias = 0.85f;
                    QualitySettings.maximumLODLevel = 0;
                    ApplyUrp(0.85f, 2);
                    ScalableBufferManager.ResizeBuffers(0.88f, 0.88f);
                    break;
            }

            Debug.Log("[Omnitrix V5] Mobile graphics profile: " + CurrentLabel +
                      " / RAM " + SystemInfo.systemMemorySize + " MB / GPU " +
                      SystemInfo.graphicsMemorySize + " MB / " + Application.targetFrameRate + " FPS cap.");
        }

        private void ApplyUrp(float scale, int msaa)
        {
            if (_urp == null) return;
            _urp.renderScale = scale;
            _urp.msaaSampleCount = msaa;
            _urp.supportsHDR = false;
        }
    }
}
