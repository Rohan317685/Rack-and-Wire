using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using Unity.XR.OpenXR.Features.PICOSupport;

namespace RackWire.Editor
{
    public static class AndroidBuild
    {
        private const string Scene = "Assets/RackWire/Scenes/Workshop.unity";
        private const string Apk = "Builds/Android/RackAndWire.apk";
        private const BuildTargetGroup Group = BuildTargetGroup.Android;

        [MenuItem("Rack & Wire/Configure PICO Android")]
        public static void ConfigurePico()
        {
            PlayerSettings.companyName = "Rack and Wire";
            PlayerSettings.productName = "Rack & Wire";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.rackwire.workshop");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            var settings = GetXrSettings();
            if (!settings.HasManagerSettingsForBuildTarget(Group))
                settings.CreateDefaultManagerSettingsForBuildTarget(Group);
            var android = settings.SettingsForBuildTarget(Group);
            var manager = android.Manager;
            string loader = typeof(OpenXRLoader).FullName;
            if (!XRPackageMetadataStore.IsLoaderAssigned(loader, Group)
                && !XRPackageMetadataStore.AssignLoader(manager, loader, Group))
                throw new BuildFailedException("Could not assign the Android OpenXR loader.");

            android.InitManagerOnStart = true;
            FeatureHelpers.RefreshFeatures(Group);
            EnableFeature(PICOFeature.featureId);
            EnableFeature(OpenXRExtensions.featureId);
            EnableFeature(PICO4ControllerProfile.featureId);
            EnableFeature(PICO4UltraControllerProfile.featureId);

            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(android);
            IncludeRuntimeShaders();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Rack & Wire/Build PICO APK")]
        public static void BuildApk()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch the Unity build target to Android first (or pass -buildTarget Android).");

            ConfigurePico();
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(Apk));
            BuildReport result = BuildPipeline.BuildPlayer(new[] { Scene }, Apk, BuildTarget.Android, BuildOptions.None);
            if (result.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("APK build ended with " + result.summary.result);
            Debug.Log("Built " + Path.GetFullPath(Apk));
        }

        private static XRGeneralSettingsPerBuildTarget GetXrSettings()
        {
            if (EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                out XRGeneralSettingsPerBuildTarget settings))
                return settings;

            const string path = "Assets/RackWire/AndroidXRSettings.asset";
            settings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(settings, path);
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
            return settings;
        }

        private static void EnableFeature(string id)
        {
            var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(Group, id);
            if (feature == null)
                throw new BuildFailedException("PICO OpenXR feature unavailable: " + id);
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }

        private static void IncludeRuntimeShaders()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            var shaders = settings.FindProperty("m_AlwaysIncludedShaders");
            foreach (string name in new[] { "Standard", "Sprites/Default" })
            {
                Shader shader = Shader.Find(name);
                if (shader == null)
                    throw new BuildFailedException("Required shader unavailable: " + name);

                bool included = false;
                for (int i = 0; i < shaders.arraySize; i++)
                    included |= shaders.GetArrayElementAtIndex(i).objectReferenceValue == shader;
                if (!included)
                    shaders.GetArrayElementAtIndex(shaders.arraySize++).objectReferenceValue = shader;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
