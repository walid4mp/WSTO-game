using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
#if WSTO_URP
using UnityEngine.Rendering.Universal;
#endif

namespace WSTO.EditorTools
{
    /// <summary>
    /// One-click (and automatic, first-open) project configuration. Everything in the game is generated
    /// at runtime, so the only assets needed are: a boot scene, a URP pipeline asset, and a few materials
    /// that keep the shader variants used at runtime from being stripped from the Android build.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/WSTO/Scenes/Boot.unity";
        const string SettingsDir = "Assets/WSTO/Settings";
        const string WarmupDir = "Assets/WSTO/Resources/ShaderWarmup";
        const string MarkerKey = "WSTO.ProjectSetup.v1";

        static ProjectSetup()
        {
            // Run once per machine/project after scripts compile (also runs in batch mode for CI).
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ScenePath) || !File.Exists(SettingsDir + "/WSTO_URP.asset"))
                    Run(false);
            };
        }

        [MenuItem("WSTO/Setup Project (scene, URP, Android settings)")]
        public static void RunFromMenu() => Run(true);

        public static void Run(bool verbose)
        {
            Directory.CreateDirectory("Assets/WSTO/Scenes");
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory(WarmupDir);

            CreateBootScene();
            ConfigurePlayer();
            ConfigureRenderPipeline();
            CreateShaderWarmup();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorPrefs.SetBool(MarkerKey, true);
            Debug.Log("[WSTO] Project setup complete. Open " + ScenePath + " and press Play.");
            if (verbose && !Application.isBatchMode)
                EditorUtility.DisplayDialog("WSTO", "Project configured.\nOpen Assets/WSTO/Scenes/Boot.unity and press Play.", "OK");
        }

        static void CreateBootScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // The App bootstraps itself (RuntimeInitializeOnLoadMethod); the scene only needs to exist.
                var marker = new GameObject("WSTO Boot (App is created automatically on Play)");
                marker.transform.position = Vector3.zero;
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "WSTO";
            PlayerSettings.productName = "WSTO Crazy Bird Party";
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1" || PlayerSettings.bundleVersion == "1.0")
                PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.whsto.crazybirdparty");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Low);
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.MTRendering = true;
            PlayerSettings.Android.forceInternetPermission = true; // only used for the optional server health check
            PlayerSettings.runInBackground = false;
            // JsonUtility-serialized types live in WSTO assemblies: keep them from stripping.
            WriteLinkXml();
        }

        static void WriteLinkXml()
        {
            const string path = "Assets/WSTO/link.xml";
            if (File.Exists(path)) return;
            File.WriteAllText(path,
                "<linker>\n  <assembly fullname=\"WSTO.Logic\" preserve=\"all\"/>\n  <assembly fullname=\"WSTO.Runtime\" preserve=\"all\"/>\n</linker>\n");
        }

        static void ConfigureRenderPipeline()
        {
#if WSTO_URP
            string assetPath = SettingsDir + "/WSTO_URP.asset";
            string rendererPath = SettingsDir + "/WSTO_URP_Renderer.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (asset == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
                ResourceReloader.TryReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
                if (renderer.postProcessData == null)
                    renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
                EditorUtility.SetDirty(renderer);

                asset = UniversalRenderPipelineAsset.Create(renderer);
                asset.supportsHDR = false;
                asset.msaaSampleCount = 1;
                asset.renderScale = 1f;
                asset.shadowDistance = 45f;
                asset.shadowCascadeCount = 1;
                asset.supportsCameraDepthTexture = false;
                asset.supportsCameraOpaqueTexture = false;
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
#else
            Debug.LogWarning("[WSTO] URP package not found: the game falls back to the built-in pipeline shaders.");
#endif
        }

        /// <summary>
        /// Materials are created in code at runtime. Saving one material per shader/keyword combination in a
        /// Resources folder makes the build keep those shader variants.
        /// </summary>
        static void CreateShaderWarmup()
        {
            Make("Lit", "Universal Render Pipeline/Simple Lit", m => { });
            Make("LitSpecular", "Universal Render Pipeline/Simple Lit", m => { m.SetFloat("_SpecularHighlights", 1f); });
            Make("LitEmission", "Universal Render Pipeline/Simple Lit", m => { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.white); });
            Make("Unlit", "Universal Render Pipeline/Unlit", m => { });
            Make("UnlitTransparent", "Universal Render Pipeline/Unlit", m =>
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            });
            Make("Sprites", "Sprites/Default", m => { });
        }

        static void Make(string name, string shaderName, Action<Material> configure)
        {
            string path = WarmupDir + "/" + name + ".mat";
            if (File.Exists(path)) return;
            var shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogWarning("[WSTO] Shader not found for warmup: " + shaderName); return; }
            var m = new Material(shader) { enableInstancing = true };
            configure(m);
            AssetDatabase.CreateAsset(m, path);
        }
    }

    /// <summary>Android build entry point for local use and CI (-executeMethod WSTO.EditorTools.BuildScript.BuildAndroid).</summary>
    public static class BuildScript
    {
        public const string DefaultOutput = "Builds/Android/WSTO-CrazyBirdParty.apk";

        [MenuItem("WSTO/Build Android APK")]
        public static void BuildAndroidMenu() => Build(DefaultOutput, false);

        /// <summary>CI entry. Accepts -customBuildPath (game-ci) or -wstoOutput &lt;path&gt;.</summary>
        public static void BuildAndroid()
        {
            string output = Arg("-customBuildPath") ?? Arg("-wstoOutput") ?? DefaultOutput;
            if (!output.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) output = Path.Combine(output, "WSTO-CrazyBirdParty.apk");
            Build(output, true);
        }

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }

        static void Build(string output, bool exitOnFinish)
        {
            ProjectSetup.Run(false);
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;
            // Keystore credentials, if any, come from the environment (never from source).
            string ks = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
            if (!string.IsNullOrEmpty(ks) && File.Exists(ks))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ks;
                PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS") ?? "";
                PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME") ?? "";
                PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS") ?? "";
            }
            else PlayerSettings.Android.useCustomKeystore = false; // debug-signed test APK

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[WSTO] Build {s.result}: {output} ({s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalTime})");
            if (exitOnFinish) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
