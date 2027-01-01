using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmnitrixV5.Devices
{
    [DefaultExecutionOrder(-100)]
    public sealed class OmnitrixDeviceManager : MonoBehaviour
    {
        [SerializeField] private List<OmnitrixDeviceProfile> devices = new List<OmnitrixDeviceProfile>();
        public OmnitrixDeviceProfile CurrentDevice { get; private set; }
        public IReadOnlyList<OmnitrixDeviceProfile> Devices => devices;
        public event Action<OmnitrixDeviceProfile> DeviceChanged;

        private void Awake()
        {
            if (devices.Count == 0)
                Configure(Resources.LoadAll<OmnitrixDeviceProfile>("DeviceProfiles"));
        }

        public void Configure(IEnumerable<OmnitrixDeviceProfile> profiles, string preferredId = "classic-2005")
        {
            devices.Clear();
            if (profiles != null) devices.AddRange(profiles);
            OmnitrixDeviceProfile preferred = devices.Find(item => item != null && item.deviceId == preferredId && item.IsReady);
            if (preferred == null) preferred = devices.Find(item => item != null && item.IsReady);
            SetDevice(preferred);
        }

        public bool SetDevice(OmnitrixDeviceProfile profile)
        {
            if (profile == null || !profile.IsReady) return false;
            CurrentDevice = profile;
            DeviceChanged?.Invoke(profile);
            return true;
        }
    }
}
