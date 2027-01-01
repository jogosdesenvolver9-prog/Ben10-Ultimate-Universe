#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OmnitrixV5.Editor
{
    public static class AndroidBuild
    {
        public static void BuildApk()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Open Unity with -buildTarget Android and install Android Build Support (SDK, NDK and OpenJDK) before building.");

            OmnitrixProjectBootstrap.InitializeProject();
            EditorUserBuildSettings.buildAppBundle = false;

            string outputDirectory = Path.GetFullPath("Build/Android");
            Directory.CreateDirectory(outputDirectory);
            string output = Path.Combine(outputDirectory, "BEN10_ULTIMATE_OMNITRIX_V6.0.apk");

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/OmnitrixAR.unity" },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Omnitrix V6 Android build failed: " + report.summary.result +
                    " / " + report.summary.totalErrors + " errors.");

            if (!File.Exists(output) || new FileInfo(output).Length < 1024 * 1024)
                throw new BuildFailedException("Unity reported success but the APK is missing or unexpectedly small.");

            Debug.Log("[Omnitrix V6] Android APK created at: " + output);
        }
    }
}
#endif
