using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SpatialTracking;
using SplatXR;

namespace Oktopus.QuestLab
{
    public static class QuestLabEditor
    {
        const string ScenePath = "Assets/Scenes/QuestLab.unity";

        [MenuItem("Oktopus/Quest Lab/Configure Android")]
        public static void Configure()
        {
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Install Android Build Support in Unity Hub.");
            PlayerSettings.productName = "Gaussian XR Lab";
            PlayerSettings.companyName = "Oktopus Art Studio";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.oktopusxr.gaussianxrlab");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("XR configuration", "Enable OpenXR on Android, Meta Quest support and Touch Controller Profile in XR Plug-in Management. Resolve validation warnings before building.", "OK");
        }

        [MenuItem("Oktopus/Quest Lab/Create test scene")]
        public static void CreateScene()
        {
            if (File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Scene already exists", "Open Assets/Scenes/QuestLab.unity. Existing work is preserved.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = new GameObject("Quest Rig");
            var cameraObject = new GameObject("XR Camera");
            cameraObject.transform.SetParent(rig.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 1.6f, 0);
            cameraObject.tag = "MainCamera";
            var cam = cameraObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.045f, 0.07f);
            cam.nearClipPlane = 0.05f;
            cameraObject.AddComponent<AudioListener>();
            var pose = cameraObject.AddComponent<TrackedPoseDriver>();
            pose.SetPoseSource(TrackedPoseDriver.DeviceType.GenericXRDevice, TrackedPoseDriver.TrackedPose.Center);
            pose.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            pose.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            rig.AddComponent<QuestLabNavigation>().head = cameraObject.transform;
            rig.AddComponent<QuestLabMetrics>();

            var reference = new GameObject("Reference Objects (disable after scale check)");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(reference.transform);
            floor.transform.position = new Vector3(0, -0.05f, 2);
            floor.transform.localScale = new Vector3(6, 0.1f, 8);
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(reference.transform);
            cube.transform.position = new Vector3(0, 0.5f, 2);
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(45, -35, 0);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Selection.activeGameObject = rig;
        }

        [MenuItem("Oktopus/Quest Lab/Import trained PLY")]
        public static void Import()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                EditorUtility.DisplayDialog("Open QuestLab", "Create or open the QuestLab scene first.", "OK");
                return;
            }
            var path = EditorUtility.OpenFilePanel("Trained Gaussian PLY", "", "ply");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                int count = Inspect(path);
                if (!EditorUtility.DisplayDialog("Import Gaussian scene", $"{count:N0} splats. Recommended visible budget ~200,000. Import using SplatXR's default Y-down orientation? Adjust via the Building Blocks Panel if the source uses another convention.", "Import", "Cancel")) return;
                var block = new SplatRendererBlock();
                var parameters = block.InitializeParameters();
                parameters["Object Name"] = Path.GetFileNameWithoutExtension(path);
                parameters["Renderer"] = 0;
                parameters["Input Splat File (PLY)"] = path;
                block.AddToScene(null, parameters);
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }
            catch (Exception ex) { Debug.LogException(ex); EditorUtility.DisplayDialog("PLY import failed", ex.Message, "OK"); }
        }

        static int Inspect(string path)
        {
            // SplatXR converter expects binary LE, float32 properties, vertex-only layout.
            using var stream = File.OpenRead(path);
            var lines = new List<string>();
            var line = new System.Text.StringBuilder();
            for (int i = 0; i < 65536; i++)
            {
                int b = stream.ReadByte();
                if (b < 0) break;
                if (b == 10)
                {
                    string s = line.ToString().Trim();
                    line.Clear();
                    lines.Add(s);
                    if (s == "end_header") break;
                }
                else if (b != 13) line.Append((char)b);
            }
            if (lines.Count == 0 || lines[0] != "ply" || !lines.Contains("format binary_little_endian 1.0") || lines[lines.Count - 1] != "end_header")
                throw new InvalidDataException("Expected binary little-endian PLY 1.0.");
            var properties = new HashSet<string>();
            int count = 0, elements = 0;
            foreach (var s in lines)
            {
                var p = s.Split(new[] {' '}, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 0) continue;
                if (p[0] == "element")
                {
                    if (++elements != 1 || p.Length != 3 || p[1] != "vertex" || !int.TryParse(p[2], out count) || count <= 0)
                        throw new InvalidDataException("Expected exactly one positive vertex element.");
                }
                if (p[0] == "property" && (p.Length != 3 || p[1] != "float" || !properties.Add(p[2])))
                    throw new InvalidDataException("Expected unique float properties.");
            }
            foreach (var key in new[] {"x","y","z","f_dc_0","f_dc_1","f_dc_2","opacity","scale_0","scale_1","scale_2","rot_0","rot_1","rot_2","rot_3"})
                if (!properties.Contains(key)) throw new InvalidDataException("Missing trained Gaussian attribute: " + key);
            if (stream.Length - stream.Position != (long)count * properties.Count * 4)
                throw new InvalidDataException("Unexpected payload size.");
            return count;
        }

        [MenuItem("Oktopus/Quest Lab/Build APK")]
        public static void BuildApk()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Run Configure Android first.");
            var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (settings == null || settings.Manager == null || !HasOpenXR(settings.Manager.activeLoaders))
                throw new InvalidOperationException("Enable Android OpenXR loader and resolve XR validation first.");
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
                throw new InvalidOperationException("Open the QuestLab scene first.");
            if (UnityEngine.Object.FindAnyObjectByType<BaseRendererSplatXR>() == null)
                throw new InvalidOperationException("Import a Gaussian scene first.");
            if (!EditorSceneManager.SaveOpenScenes()) return;
            var output = EditorUtility.SaveFilePanel("Build Quest APK", "", "GaussianXRLab", "apk");
            if (string.IsNullOrEmpty(output)) return;
            EditorUserBuildSettings.buildAppBundle = false;
            var result = BuildPipeline.BuildPlayer(new[] { ScenePath }, output, BuildTarget.Android, BuildOptions.None);
            if (result.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("Build failed: " + result.summary.result);
            Debug.Log("[QuestLab] APK built: " + output);
        }

        static bool HasOpenXR(IReadOnlyList<UnityEngine.XR.Management.XRLoader> loaders)
        {
            foreach (var loader in loaders)
                if (loader != null && loader.GetType().Name == "OpenXRLoader") return true;
            return false;
        }
    }
}
