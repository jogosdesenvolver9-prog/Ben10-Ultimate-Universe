#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.XR.Management;
using OmnitrixV5.Aliens;

namespace OmnitrixV5.Editor
{
    public sealed class ProjectAudit : IPreprocessBuildWithReport
    {
        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            List<string> errors = new List<string>();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/OmnitrixAR.unity") == null)
                errors.Add("AR scene missing. Run Omnitrix V5/Initialize Project and Generate AR Scene.");

            if (report.summary.platform == BuildTarget.Android)
            {
                if (PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) != ScriptingImplementation.IL2CPP)
                    errors.Add("Android scripting backend must be IL2CPP.");
                if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                    errors.Add("Android target architecture must be ARM64.");
                if (PlayerSettings.Android.targetSdkVersion != AndroidSdkVersions.AndroidApiLevel36)
                    errors.Add("Android target API must be 36 for current Google Play submissions.");

                XRGeneralSettings xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
                bool hasArCoreLoader = false;
                if (xr != null && xr.Manager != null)
                {
                    foreach (var loader in xr.Manager.activeLoaders)
                        if (loader != null && loader.GetType().FullName == "UnityEngine.XR.ARCore.ARCoreLoader")
                            hasArCoreLoader = true;
                }

                if (!hasArCoreLoader)
                    errors.Add("ARCoreLoader is not assigned for Android. Run the V5 project bootstrap and resolve the ARCore package.");
            }

            string[] alienGuids = AssetDatabase.FindAssets("t:AlienDefinition", new[] { "Assets/Resources/AlienDefinitions" });
            int playableAliens = 0;
            foreach (string guid in alienGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AlienDefinition alien = AssetDatabase.LoadAssetAtPath<AlienDefinition>(path);
                if (alien != null && alien.IsPlayable) playableAliens++;
            }

            string[] deviceGuids = AssetDatabase.FindAssets("t:OmnitrixDeviceProfile", new[] { "Assets/Resources/DeviceProfiles" });
            int readyDevices = 0;
            foreach (string guid in deviceGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                OmnitrixV5.Devices.OmnitrixDeviceProfile device =
                    AssetDatabase.LoadAssetAtPath<OmnitrixV5.Devices.OmnitrixDeviceProfile>(path);
                if (device != null && device.IsReady) readyDevices++;
            }

            Debug.Log("[Omnitrix V5 Audit] Alien metadata: " + alienGuids.Length +
                      " / production-ready aliens: " + playableAliens +
                      " / device profiles: " + deviceGuids.Length +
                      " / production-ready devices: " + readyDevices + ".");

            if (alienGuids.Length > 0 && playableAliens == 0)
                Debug.LogWarning("[Omnitrix V5 Audit] No alien assets are production-ready. The catalogue will mark them unavailable; no placeholder aliens are substituted.");
            if (deviceGuids.Length > 0 && readyDevices == 0)
                Debug.LogWarning("[Omnitrix V5 Audit] No Omnitrix device model is approved for production. The AR wrist mount will remain hidden until an approved device prefab is assigned.");

            if (errors.Count > 0)
                throw new BuildFailedException(string.Join("\n", errors));
        }
    }
}
#endif
