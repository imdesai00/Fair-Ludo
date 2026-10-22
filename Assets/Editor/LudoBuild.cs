using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ludo.EditorTools
{
    /// <summary>
    /// One-click Android builds with the release settings this project needs, plus a headless entry point for CI.
    ///
    /// Signing secrets are read from environment variables and are never stored in the project:
    ///   LUDO_KEYSTORE_PATH, LUDO_KEYSTORE_PASS, LUDO_KEY_ALIAS, LUDO_KEY_PASS
    /// Optional: LUDO_APP_ID (package name), LUDO_VERSION_NAME, LUDO_VERSION_CODE (otherwise the code is incremented).
    ///
    /// After building, ALWAYS run:  python3 tools/ludo_release_check.py &lt;the .aab&gt;
    /// </summary>
    public static class LudoBuild
    {
        const string PlaceholderAppId = "com.yourname.fairludo";
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string OutputDir = "Builds/Android";

        // ------------------------------------------------------------------ menu

        [MenuItem("Ludo/Build/1. Apply Android release settings")]
        public static void ApplyAndroidSettingsMenu()
        {
            ApplyAndroidSettings(release: true);
            Debug.Log("Ludo: Android settings applied. Run 'Ludo/Build/2. Validate' next.");
        }

        [MenuItem("Ludo/Build/2. Validate settings")]
        public static void ValidateMenu()
        {
            var problems = Validate(requireSigning: true, release: true);
            if (problems.Count == 0) Debug.Log("Ludo: settings look good for a signed release build.");
            else Debug.LogWarning("Ludo: " + problems.Count + " problem(s):\n - " + string.Join("\n - ", problems));
        }

        [MenuItem("Ludo/Build/3. Android RELEASE bundle (.aab, signed)")]
        public static void BuildReleaseMenu() => BuildOrReport(release: true);

        [MenuItem("Ludo/Build/Android debug APK (phone + online emulators: ARM64 + x86_64)")]
        public static void BuildDebugMenu() => BuildOrReport(release: false);

        /// <summary>Headless: unity -batchmode -quit -projectPath . -executeMethod Ludo.EditorTools.LudoBuild.BuildReleaseCli</summary>
        public static void BuildReleaseCli()
        {
            try { Build(release: true); }
            catch (Exception e)
            {
                Debug.LogError("Ludo build failed: " + e.Message);
                EditorApplication.Exit(1);
            }
        }

        static void BuildOrReport(bool release)
        {
            try { Build(release); }
            catch (Exception e) { EditorUtility.DisplayDialog("Ludo build failed", e.Message, "OK"); Debug.LogError("Ludo build failed: " + e.Message); }
        }

        // ------------------------------------------------------------------ settings

        /// <param name="release">Release = ARM64 only (what Google Play wants). Debug = ARM64 + x86_64 so the same APK also runs
        /// on x86 emulators (Android Studio on Windows/Linux/Intel Mac, Appetize, BrowserStack...). Never upload the debug build.</param>
        public static void ApplyAndroidSettings(bool release)
        {
            var android = NamedBuildTarget.Android;

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCodeGeneration(android, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Medium);
            PlayerSettings.stripEngineCode = true;

            PlayerSettings.Android.targetArchitectures = release ? AndroidArchitecture.ARM64 : (AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto; // highest installed; the release check enforces >= 36
            PlayerSettings.Android.forceInternetPermission = false;                            // offline-only game

            PlayerSettings.SplashScreen.show = false;

            // GLES3 first: widest driver compatibility on mid-range phones; this scene is light enough that it costs nothing.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3, UnityEngine.Rendering.GraphicsDeviceType.Vulkan });

            string appId = Environment.GetEnvironmentVariable("LUDO_APP_ID");
            if (!string.IsNullOrEmpty(appId)) PlayerSettings.SetApplicationIdentifier(android, appId);
            else if (string.IsNullOrEmpty(PlayerSettings.GetApplicationIdentifier(android))) PlayerSettings.SetApplicationIdentifier(android, PlaceholderAppId);

            string versionName = Environment.GetEnvironmentVariable("LUDO_VERSION_NAME");
            if (!string.IsNullOrEmpty(versionName)) PlayerSettings.bundleVersion = versionName;

            EnsureScene();
        }

        static void EnsureScene()
        {
            if (EditorBuildSettings.scenes.Length > 0) return;

            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Ludo: created " + ScenePath + " (the game builds itself at runtime; any scene works).");
        }

        // ------------------------------------------------------------------ validation

        public static List<string> Validate(bool requireSigning, bool release)
        {
            var p = new List<string>();
            var android = NamedBuildTarget.Android;

            if (PlayerSettings.GetScriptingBackend(android) != ScriptingImplementation.IL2CPP) p.Add("Scripting backend must be IL2CPP.");
            if (release && PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64) p.Add("Release builds must target ARM64 only.");
            if (PlayerSettings.Android.minSdkVersion != AndroidSdkVersions.AndroidApiLevel26) p.Add("Minimum API level must be 26.");
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait) p.Add("Default orientation must be Portrait.");
            if (PlayerSettings.Android.forceInternetPermission) p.Add("'Internet Access' must not be Require (offline-only game).");
            if (EditorBuildSettings.scenes.Length == 0) p.Add("No scene in the build list (apply settings to create one).");

            string id = PlayerSettings.GetApplicationIdentifier(android);
            if (string.IsNullOrEmpty(id) || id == PlaceholderAppId || id.StartsWith("com.DefaultCompany", StringComparison.OrdinalIgnoreCase))
                p.Add("Package name is still a placeholder ('" + id + "'). Set LUDO_APP_ID or Player Settings > Identification. It can never change after publishing.");

            if (requireSigning)
            {
                foreach (var name in new[] { "LUDO_KEYSTORE_PATH", "LUDO_KEYSTORE_PASS", "LUDO_KEY_ALIAS", "LUDO_KEY_PASS" })
                    if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name))) p.Add("Environment variable " + name + " is not set.");
                string ks = Environment.GetEnvironmentVariable("LUDO_KEYSTORE_PATH");
                if (!string.IsNullOrEmpty(ks) && !File.Exists(ks)) p.Add("Keystore file not found: " + ks);
            }
            return p;
        }

        // ------------------------------------------------------------------ build

        static void Build(bool release)
        {
            ApplyAndroidSettings(release);
            var problems = Validate(requireSigning: release, release: release);
            if (problems.Count > 0) throw new InvalidOperationException("Fix these first:\n - " + string.Join("\n - ", problems));

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            EditorUserBuildSettings.buildAppBundle = release;
            ConfigureVersionAndSigning(release);

            var scenes = new List<string>();
            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);

            Directory.CreateDirectory(OutputDir);
            string file = $"Ludo-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}{(release ? ".aab" : "-debug.apk")}";
            string path = Path.Combine(OutputDir, file);

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = path,
                target = BuildTarget.Android,
                options = release ? BuildOptions.None : BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
                throw new Exception("Unity build result: " + summary.result + " (" + summary.totalErrors + " errors). See the Console.");

            double mb = summary.totalSize / (1024.0 * 1024.0);
            Debug.Log($"Ludo: built {path} ({mb:0.0} MB). NEXT: python3 tools/ludo_release_check.py \"{path}\"");
            EditorUtility.RevealInFinder(path);
        }

        static void ConfigureVersionAndSigning(bool release)
        {
            string code = Environment.GetEnvironmentVariable("LUDO_VERSION_CODE");
            if (int.TryParse(code, out int parsed)) PlayerSettings.Android.bundleVersionCode = parsed;
            else if (release) PlayerSettings.Android.bundleVersionCode++;   // Play requires a strictly increasing code per upload

            if (!release) { PlayerSettings.Android.useCustomKeystore = false; return; }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Environment.GetEnvironmentVariable("LUDO_KEYSTORE_PATH");
            PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("LUDO_KEYSTORE_PASS");
            PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("LUDO_KEY_ALIAS");
            PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("LUDO_KEY_PASS");
        }
    }
}
