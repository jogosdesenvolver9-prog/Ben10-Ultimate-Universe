using UnityEngine;

namespace OmnitrixV5.Devices
{
    public enum OmnitrixGeneration { Classic2005, AlienForceRecalibrated, Ultimatrix, Omniverse, OriginalFanDevice }
    public enum DeviceAssetState { MetadataOnly, ModelImported, VisualReviewPassed, ProductionReady }

    [CreateAssetMenu(menuName = "Omnitrix V5/Device Profile")]
    public sealed class OmnitrixDeviceProfile : ScriptableObject
    {
        public string deviceId;
        public string displayName;
        public OmnitrixGeneration generation;
        [TextArea] public string visualNotes;
        public GameObject watchPrefab;
        public Material dialMaterial;
        public AudioClip activationSound;
        public AudioClip selectorSound;
        public bool showAlienHologram;
        public DeviceAssetState assetState = DeviceAssetState.MetadataOnly;

        public bool IsReady => watchPrefab != null && assetState == DeviceAssetState.ProductionReady;
    }
}
