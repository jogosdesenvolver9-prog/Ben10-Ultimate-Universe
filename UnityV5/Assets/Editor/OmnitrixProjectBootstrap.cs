#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;
using Unity.XR.CoreUtils;
using OmnitrixV5.Aliens;
using OmnitrixV5.Ar;
using OmnitrixV5.Audio;
using OmnitrixV5.Core;
using OmnitrixV5.Devices;
using OmnitrixV5.UI;

namespace OmnitrixV5.Editor
{
    public static class OmnitrixProjectBootstrap
    {
        private const string ScenePath = "Assets/Scenes/OmnitrixAR.unity";
        private const string ClassicFbxPath = "Assets/Art/Models/Omnitrix_Ben10.fbx";
        private const string ClassicPrefabPath = "Assets/Resources/DeviceModels/Omnitrix_Classic2005.prefab";
        private const string XrSettingsAssetPath = "Assets/Settings/XRGeneralSettingsPerBuildTarget.asset";

        [MenuItem("Omnitrix V5/Initialize Project and Generate AR Scene")]
        public static void InitializeProject()
        {
            EnsureFolders();
            ConfigureUrp();
            ConfigureAndroidXrLoader();
            ImportUserWatchIfPresent();
            CreateDataAssets();
            CreateArScene();
            ConfigureAndroidPlayer();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Omnitrix V5] Native Unity foundation generated. Missing art assets remain explicitly unavailable.");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/Scenes", "Assets/Settings", "Assets/Settings/Rendering",
                "Assets/Art", "Assets/Art/Source", "Assets/Art/Models", "Assets/Art/Prefabs",
                "Assets/Resources", "Assets/Resources/AlienDefinitions", "Assets/Resources/DeviceProfiles",
                "Assets/Resources/DeviceModels", "Assets/Resources/Security", "Assets/Scripts"
            };

            foreach (string folder in folders)
            {
                if (AssetDatabase.IsValidFolder(folder)) continue;
                string parent = Path.GetDirectoryName(folder).Replace("\\", "/");
                string name = Path.GetFileName(folder);
                if (!AssetDatabase.IsValidFolder(parent))
                    throw new DirectoryNotFoundException("Parent folder does not exist: " + parent);
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void ConfigureUrp()
        {
            const string rendererPath = "Assets/Settings/Rendering/OmnitrixForwardRenderer.asset";
            const string pipelinePath = "Assets/Settings/Rendering/OmnitrixURP.asset";
            UniversalRendererData renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);

            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.name = "Omnitrix Forward Renderer";
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }

            bool hasArFeature = false;
            foreach (ScriptableRendererFeature feature in renderer.rendererFeatures)
                if (feature is ARBackgroundRendererFeature) hasArFeature = true;

            if (!hasArFeature)
            {
                ARBackgroundRendererFeature arFeature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
                arFeature.name = "AR Camera Background";
                AssetDatabase.AddObjectToAsset(arFeature, renderer);
                renderer.rendererFeatures.Add(arFeature);
                EditorUtility.SetDirty(renderer);
            }

            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.name = "Omnitrix URP Mobile";
                pipeline.msaaSampleCount = 2;
                pipeline.renderScale = 0.9f;
                pipeline.supportsHDR = false;
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            EditorUtility.SetDirty(pipeline);
            EditorUtility.SetDirty(renderer);
        }

        private static void ConfigureAndroidXrLoader()
        {
            const BuildTargetGroup targetGroup = BuildTargetGroup.Android;
            XRGeneralSettingsPerBuildTarget perTarget = null;
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out perTarget);

            if (perTarget == null)
            {
                perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(XrSettingsAssetPath);
                if (perTarget == null)
                {
                    perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(perTarget, XrSettingsAssetPath);
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }

            if (!perTarget.HasSettingsForBuildTarget(targetGroup))
                perTarget.CreateDefaultSettingsForBuildTarget(targetGroup);
            if (!perTarget.HasManagerSettingsForBuildTarget(targetGroup))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(targetGroup);

            XRGeneralSettings settings = perTarget.SettingsForBuildTarget(targetGroup);
            if (settings == null || settings.Manager == null)
                throw new BuildFailedException("Could not create XR Plug-in Management Android settings.");

            const string arCoreLoaderType = "UnityEngine.XR.ARCore.ARCoreLoader";
            bool alreadyAssigned = false;
            foreach (var loader in settings.Manager.activeLoaders)
            {
                if (loader != null && loader.GetType().FullName == arCoreLoaderType)
                {
                    alreadyAssigned = true;
                    break;
                }
            }

            if (!alreadyAssigned)
            {
                bool assigned = XRPackageMetadataStore.AssignLoader(settings.Manager, arCoreLoaderType, targetGroup);
                if (!assigned)
                    throw new BuildFailedException("Could not assign ARCoreLoader. Check that com.unity.xr.arcore is installed and resolved.");
            }

            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(settings.Manager);
            EditorUtility.SetDirty(perTarget);
        }

        private static void ImportUserWatchIfPresent()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ClassicFbxPath);
            if (model == null)
            {
                Debug.LogWarning("[Omnitrix V5] Classic watch FBX is not present. Export the supplied .blend with Tools/export_omnitrix.py, then place it at " + ClassicFbxPath + ". No substitute watch will be rendered.");
                return;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
            if (instance == null)
                throw new BuildFailedException("Could not instantiate the imported Classic Omnitrix FBX.");
            try
            {
                instance.name = "Omnitrix Classic 2005 — user source";
                PrefabUtility.SaveAsPrefabAsset(instance, ClassicPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static void CreateDataAssets()
        {
            string[] classics =
            {
                "Four Arms", "Heatblast", "XLR8", "Diamondhead", "Grey Matter",
                "Wildmutt", "Stinkfly", "Upgrade", "Ghostfreak", "Ripjaws"
            };

            foreach (string name in classics)
            {
                string id = name.ToLowerInvariant().Replace(" ", "-");
                string path = "Assets/Resources/AlienDefinitions/" + id + ".asset";
                AlienDefinition asset = AssetDatabase.LoadAssetAtPath<AlienDefinition>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<AlienDefinition>();
                    asset.alienId = id;
                    asset.displayName = name;
                    asset.series = AlienSeries.Classic;
                    asset.description = "Metadata entry only. A generation-correct 3D model, rig, clips, VFX and sound must be imported before this alien can be selected.";
                    asset.assetState = AlienAssetState.MetadataOnly;
                    AssetDatabase.CreateAsset(asset, path);
                }
            }

            string classicPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ClassicPrefabPath) != null
                ? ClassicPrefabPath : null;
            CreateDeviceAsset("classic-2005", "Omnitrix Clássico (2005)", OmnitrixGeneration.Classic2005, classicPrefab,
                "Source mesh supplied in Blender by the user. Visual fidelity and proportions require manual reference review.");
            CreateDeviceAsset("alien-force", "Omnitrix Recalibrado", OmnitrixGeneration.AlienForceRecalibrated, null,
                "Generation-specific model not supplied; locked.");
            CreateDeviceAsset("ultimatrix", "Ultimatrix", OmnitrixGeneration.Ultimatrix, null,
                "Generation-specific model not supplied; locked.");
            CreateDeviceAsset("omniverse", "Omnitrix Omniverse", OmnitrixGeneration.Omniverse, null,
                "Generation-specific model not supplied; locked.");

            const string codePath = "Assets/Resources/Security/SecretCodes.asset";
            SecretCodeDatabase database = AssetDatabase.LoadAssetAtPath<SecretCodeDatabase>(codePath);
            if (database == null)
            {
                database = ScriptableObject.CreateInstance<SecretCodeDatabase>();
                database.entries = new List<SecretCodeEntry>
                {
                    new SecretCodeEntry { code = "MASTER-10", reward = SecretReward.MasterControl, label = "MASTER CONTROL" },
                    new SecretCodeEntry { code = "OMNI-PRIME", reward = SecretReward.PrimeEnergy, label = "PRIME ENERGY" }
                };
                AssetDatabase.CreateAsset(database, codePath);
            }
        }

        private static void CreateDeviceAsset(string id, string title, OmnitrixGeneration generation, string prefabPath, string notes)
        {
            string path = "Assets/Resources/DeviceProfiles/" + id + ".asset";
            OmnitrixDeviceProfile profile = AssetDatabase.LoadAssetAtPath<OmnitrixDeviceProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<OmnitrixDeviceProfile>();
                profile.deviceId = id;
                profile.displayName = title;
                profile.generation = generation;
                profile.visualNotes = notes;
                AssetDatabase.CreateAsset(profile, path);
            }

            profile.watchPrefab = !string.IsNullOrEmpty(prefabPath)
                ? AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)
                : null;
            profile.assetState = profile.watchPrefab != null
                ? DeviceAssetState.ModelImported
                : DeviceAssetState.MetadataOnly;
            EditorUtility.SetDirty(profile);
        }

        private static void CreateArScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject sessionObject = new GameObject("AR Session", typeof(ARSession));
            ARSession session = sessionObject.GetComponent<ARSession>();

            GameObject originObject = new GameObject("XR Origin", typeof(XROrigin), typeof(ARAnchorManager));
            XROrigin origin = originObject.GetComponent<XROrigin>();

            GameObject cameraObject = new GameObject("AR Camera", typeof(Camera), typeof(AudioListener),
                typeof(ARCameraManager), typeof(ARCameraBackground), typeof(AROcclusionManager));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(originObject.transform, false);
            Camera arCamera = cameraObject.GetComponent<Camera>();
            arCamera.clearFlags = CameraClearFlags.SolidColor;
            arCamera.backgroundColor = Color.black;
            origin.Camera = arCamera;

            GameObject trackables = new GameObject("Trackables");
            trackables.transform.SetParent(originObject.transform, false);
            origin.TrackablesParent = trackables.transform;

            AROcclusionManager occlusion = cameraObject.GetComponent<AROcclusionManager>();
            occlusion.requestedEnvironmentDepthMode = EnvironmentDepthMode.Fastest;

            GameObject systems = new GameObject("Omnitrix Systems");
            OmnitrixStateMachine stateMachine = systems.AddComponent<OmnitrixStateMachine>();
            AlienCatalogService alienCatalog = systems.AddComponent<AlienCatalogService>();
            OmnitrixDeviceManager deviceManager = systems.AddComponent<OmnitrixDeviceManager>();
            SecretCodeService codeService = systems.AddComponent<SecretCodeService>();
            TransformationDirector director = systems.AddComponent<TransformationDirector>();
            ArSessionBootstrap sessionBootstrap = systems.AddComponent<ArSessionBootstrap>();
            OmnitrixAudioBus audioBus = systems.AddComponent<OmnitrixAudioBus>();
            MobileQualityController qualityController = systems.AddComponent<MobileQualityController>();

            HandTrackingController handTracking = cameraObject.AddComponent<HandTrackingController>();
            WristAnchorController wrist = systems.AddComponent<WristAnchorController>();
            ManualPlacementInput manualInput = cameraObject.AddComponent<ManualPlacementInput>();
            OmnitrixUIController ui = systems.AddComponent<OmnitrixUIController>();
            OmnitrixAppController app = systems.AddComponent<OmnitrixAppController>();

            SetReference(handTracking, "cameraManager", cameraObject.GetComponent<ARCameraManager>());
            SetReference(wrist, "arCamera", arCamera);
            SetReference(wrist, "devices", deviceManager);
            SetReference(manualInput, "wristAnchor", wrist);
            SetReference(director, "arCamera", arCamera);
            SetReference(sessionBootstrap, "session", session);
            SetReference(app, "stateMachine", stateMachine);
            SetReference(app, "alienCatalog", alienCatalog);
            SetReference(app, "deviceManager", deviceManager);
            SetReference(app, "codeService", codeService);
            SetReference(app, "handTracker", handTracking);
            SetReference(app, "wristAnchor", wrist);
            SetReference(app, "transformationDirector", director);
            SetReference(app, "ui", ui);
            SetReference(app, "audioBus", audioBus);
            SetReference(app, "qualityController", qualityController);
            SetReference(ui, "appController", app);
            SetReference(ui, "arBootstrap", sessionBootstrap);
            ui.Bind(app, sessionBootstrap);

            GameObject keyLightObject = new GameObject("Key Light", typeof(Light));
            Light keyLight = keyLightObject.GetComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.1f;
            keyLightObject.transform.rotation = Quaternion.Euler(35f, -25f, 0f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static void SetReference(Object target, string propertyName, Object value)
        {
            if (target == null || value == null) return;
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null) return;
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureAndroidPlayer()
        {
            PlayerSettings.companyName = "KAIKODEV";
            PlayerSettings.productName = "BEN 10 — ULTIMATE OMNITRIX AR";
            PlayerSettings.bundleVersion = "5.0.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.kaikodev.ultimateomnitrixar");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel28;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
#pragma warning disable 618
            PlayerSettings.SetPropertyInt("activeInputHandler", 1, BuildTargetGroup.Android);
#pragma warning restore 618
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetStackTraceLogType(LogType.Exception, StackTraceLogType.ScriptOnly);
        }
    }
}
#endif