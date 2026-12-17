using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;

namespace Memora.EditorTools
{
    /// <summary>One-click setup: MEMORA menu at the top of the Unity editor.</summary>
    public static class MemoraSetup
    {
        const string ScenePath = "Assets/MEMORA/Scenes/Main.unity";

        // ---------- Step 1 ----------
        [MenuItem("MEMORA/1. Configure project for Android")]
        public static void ConfigureProject()
        {
            PlayerSettings.companyName = "MEMORA";
            PlayerSettings.productName = "MEMORA";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.memora.app");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            AddAlwaysIncludedShader("Unlit/Color");
            AddAlwaysIncludedShader("Unlit/Texture");

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/MEMORA/Art/AppIcon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            bool restart = SetBothInputSystems();
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("MEMORA",
                "Project configured for Android (package com.memora.app, API 24+, IL2CPP, ARM64, portrait).\n\n" +
                "One manual tick is still needed: Edit > Project Settings > XR Plug-in Management > Android tab > tick ARCore.\n\n" +
                (restart ? "Unity may ask to restart because the input setting changed: choose Yes." : "Next: MEMORA > 2. Create AR scene."), "OK");
        }

        static void AddAlwaysIncludedShader(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) return;
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/GraphicsSettings.asset");
            var so = new SerializedObject(asset);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            so.ApplyModifiedProperties();
        }

        // The app uses the old Input class (touch, GPS) and AR Foundation uses the new Input System: allow both.
        static bool SetBothInputSystems()
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (asset == null) return false;
            var so = new SerializedObject(asset);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue == 2) return false;
            prop.intValue = 2;
            so.ApplyModifiedProperties();
            return true;
        }

        // ---------- Step 2 ----------
        [MenuItem("MEMORA/2. Create AR scene")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Use Unity's own AR rig so the camera and tracking are set up correctly.
            bool a = EditorApplication.ExecuteMenuItem("GameObject/XR/AR Session");
            bool b = EditorApplication.ExecuteMenuItem("GameObject/XR/XR Origin (Mobile AR)");
            var origin = Object.FindObjectOfType<XROrigin>();
            if (!a || !b || origin == null)
            {
                EditorUtility.DisplayDialog("MEMORA",
                    "Could not add the AR rig automatically. Add it by hand: GameObject > XR > AR Session, then GameObject > XR > XR Origin (Mobile AR). " +
                    "Then run MEMORA > 3. Wire up scene.", "OK");
                return;
            }
            Wire(origin);
            Directory.CreateDirectory("Assets/MEMORA/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorUtility.DisplayDialog("MEMORA", "Scene created and saved: " + ScenePath + "\n\nNext: MEMORA > 4. Build APK.", "OK");
        }

        // ---------- Step 3 (only if step 2 could not add the rig) ----------
        [MenuItem("MEMORA/3. Wire up scene (after adding the AR rig by hand)")]
        public static void WireOnly()
        {
            var origin = Object.FindObjectOfType<XROrigin>();
            if (origin == null) { EditorUtility.DisplayDialog("MEMORA", "No XR Origin found in this scene.", "OK"); return; }
            Wire(origin);
            Directory.CreateDirectory("Assets/MEMORA/Scenes");
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorUtility.DisplayDialog("MEMORA", "Scene wired and saved: " + ScenePath, "OK");
        }

        static void Wire(XROrigin origin)
        {
            var go = origin.gameObject;
            var planes = go.GetComponent<ARPlaneManager>();
            if (planes == null) planes = go.AddComponent<ARPlaneManager>();
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            if (go.GetComponent<ARRaycastManager>() == null) go.AddComponent<ARRaycastManager>();
            var ctrl = go.GetComponent<ARMemoryController>();
            if (ctrl == null) ctrl = go.AddComponent<ARMemoryController>();
            ctrl.planes = planes;
            ctrl.arCamera = origin.Camera;

            var app = GameObject.Find("App");
            if (app != null) Object.DestroyImmediate(app);
            app = new GameObject("App");
            var doc = app.AddComponent<UIDocument>();
            doc.panelSettings = GetOrCreatePanelSettings();
            var loc = app.AddComponent<MemoraLocation>();
            var ui = app.AddComponent<MemoraApp>();
            ui.ar = ctrl;
            ui.location = loc;
        }

        static PanelSettings GetOrCreatePanelSettings()
        {
            string[] found = AssetDatabase.FindAssets("t:PanelSettings");
            if (found.Length == 0)
            {
                // Unity's own menu also creates the default UI theme the buttons need.
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/MEMORA");
                EditorApplication.ExecuteMenuItem("Assets/Create/UI Toolkit/Panel Settings Asset");
                AssetDatabase.Refresh();
                found = AssetDatabase.FindAssets("t:PanelSettings");
            }
            PanelSettings ps;
            if (found.Length > 0) ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(AssetDatabase.GUIDToAssetPath(found[0]));
            else
            {
                ps = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(ps, "Assets/MEMORA/MemoraPanelSettings.asset");
                Debug.LogWarning("MEMORA: created Panel Settings without a theme. Buttons may look plain; use Assets > Create > UI Toolkit > Panel Settings Asset and assign it to the App object.");
            }
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1080, 1920);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            EditorUtility.SetDirty(ps);
            return ps;
        }

        // ---------- Step 4 ----------
        [MenuItem("MEMORA/4. Build APK")]
        public static void BuildApk()
        {
            if (!File.Exists(ScenePath)) { EditorUtility.DisplayDialog("MEMORA", "Run step 2 first (Create AR scene).", "OK"); return; }
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/MEMORA.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            string msg = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded
                ? "Build finished: Builds/MEMORA.apk (" + (report.summary.totalSize / 1048576) + " MB)"
                : "Build failed. Open the Console window to read the errors and send them to Claude.";
            EditorUtility.DisplayDialog("MEMORA", msg, "OK");
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorUtility.RevealInFinder("Builds/MEMORA.apk");
        }
    }
}
