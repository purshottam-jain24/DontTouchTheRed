using System;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DTTR.EditorTools
{
    /// <summary>
    /// Command-line and menu builds.
    ///
    /// Test APK (Google test ads + on-device test hook), installed with adb:
    ///   Unity -batchmode -quit -projectPath . -executeMethod DTTR.EditorTools.BuildScript.BuildTestApk
    ///
    /// Release bundle for Google Play (needs a keystore; see Tools/build_release.sh):
    ///   DTTR_KEYSTORE=… DTTR_KEYSTORE_PASS=… DTTR_KEY_ALIAS=… DTTR_KEY_PASS=… \
    ///   Unity -batchmode -quit -projectPath . -executeMethod DTTR.EditorTools.BuildScript.BuildReleaseAab
    ///
    /// Shareable APK: the release build as an installable .apk, for sending to friends
    /// (Tools/build_share_apk.sh). Same signing key as the Play Store bundle.
    /// </summary>
    public static class BuildScript
    {
        public const string Version = "1.0.0";
        public const int VersionCode = 2;

        const string ScenePath = "Assets/Scenes/Main.unity";
        const string IconDir = "Assets/Icons/";
        const string OutDir = "Builds/";

        [MenuItem("Tools/Don't Touch the Red/Build Test APK")]
        public static void BuildTestApk() => Build(release: false, bundle: false);

        [MenuItem("Tools/Don't Touch the Red/Build Release AAB")]
        public static void BuildReleaseAab() => Build(release: true, bundle: true);

        [MenuItem("Tools/Don't Touch the Red/Build Shareable APK")]
        public static void BuildReleaseApk() => Build(release: true, bundle: false);

        static void Build(bool release, bool bundle)
        {
            bool ok = false;
            try
            {
                ok = DoBuild(release, bundle);
            }
            catch (Exception e)
            {
                Debug.LogError("[Build] " + e);
            }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool DoBuild(bool release, bool bundle)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            ConfigurePlayer(release);
            ApplyIcons();
            ProjectSetup.SyncAdMobAppId();
            ResolveAndroidDependencies();

            if (release && !ConfigureSigning()) return false;
            if (!release) PlayerSettings.Android.useCustomKeystore = false;

            Directory.CreateDirectory(OutDir);
            string path = OutDir + (!release ? "DontTouchTheRed-test.apk"
                                  : bundle ? "DontTouchTheRed-" + Version + ".aab"
                                  : "DontTouchTheRed-" + Version + ".apk");
            EditorUserBuildSettings.buildAppBundle = bundle;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
                extraScriptingDefines = release ? new string[0] : new[] { "DTTR_TEST_BUILD" },
            };

            Debug.Log("[Build] Building " + path + (release ? " (release)" : " (test)"));
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log("[Build] Result " + s.result + ", " + s.totalErrors + " errors, " +
                      (s.totalSize / (1024f * 1024f)).ToString("F1") + " MB, " + s.totalTime);

            // Never leave signing passwords stored in the project settings.
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasPass = "";
            AssetDatabase.SaveAssets();
            return s.result == BuildResult.Succeeded;
        }

        static void ConfigurePlayer(bool release)
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.Android.minifyRelease = true; // R8 shrinks the Java side (ads SDK)
            PlayerSettings.Android.minifyDebug = false;
            PlayerSettings.SetIl2CppCodeGeneration(android, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetIl2CppCompilerConfiguration(android, Il2CppCompilerConfiguration.Release);
            EditorUserBuildSettings.development = false;
            // Plain log lines without stack traces (warnings and errors keep theirs).
            PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            PlayerSettings.SplashScreen.showUnityLogo = false; // allowed on Unity Personal from Unity 6
            PlayerSettings.SplashScreen.backgroundColor = new Color32(0x0E, 0x11, 0x16, 255);

            // Native debug symbols (function names only) inside the .aab, so Google Play can show
            // readable stack traces for native crashes and ANRs. They don't ship to players' phones.
            UserBuildSettings.DebugSymbols.level = release
                ? Unity.Android.Types.DebugSymbolLevel.SymbolTable
                : Unity.Android.Types.DebugSymbolLevel.None;
            UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;
        }

        // ── Icons ──────────────────────────────────────────────

        static Texture2D Icon(string name)
        {
            string path = IconDir + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new Exception("Missing icon " + path + " (run Tools/make_icons.py)");
            if (importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed ||
                importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static void ApplyIcons()
        {
            var t = NamedBuildTarget.Android;
            Texture2D bg = Icon("AdaptiveBackground"), fg = Icon("AdaptiveForeground");

            // Android 8+ (our minimum) always uses the adaptive icon; Unity 6.6 has no other kinds.
            var adaptive = PlayerSettings.GetPlatformIcons(t, AndroidPlatformIconKind.Adaptive);
            foreach (var icon in adaptive) icon.SetTextures(bg, fg);
            PlayerSettings.SetPlatformIcons(t, AndroidPlatformIconKind.Adaptive, adaptive);
            Debug.Log("[Build] Icons applied");
        }

        // ── Dependencies and signing ───────────────────────────

        /// <summary>
        /// Lets the External Dependency Manager write the ads SDK's Gradle dependencies into
        /// Assets/Plugins/Android/mainTemplate.gradle, so Gradle downloads them during the build.
        /// </summary>
        static void ResolveAndroidDependencies()
        {
            Type resolver = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                resolver = asm.GetType("GooglePlayServices.PlayServicesResolver");
                if (resolver != null) break;
            }
            if (resolver == null) { Debug.LogWarning("[Build] External Dependency Manager not found"); return; }
            var resolve = resolver.GetMethod("ResolveSync", new[] { typeof(bool) });
            bool ok = resolve != null && (bool)resolve.Invoke(null, new object[] { true });
            Debug.Log("[Build] Android dependencies resolved: " + ok);
        }

        static bool ConfigureSigning()
        {
            string ks = Environment.GetEnvironmentVariable("DTTR_KEYSTORE");
            string ksPass = Environment.GetEnvironmentVariable("DTTR_KEYSTORE_PASS");
            string alias = Environment.GetEnvironmentVariable("DTTR_KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("DTTR_KEY_PASS");
            if (string.IsNullOrEmpty(ks) || !File.Exists(ks) || string.IsNullOrEmpty(ksPass) || string.IsNullOrEmpty(alias))
            {
                Debug.LogError("[Build] Release builds need DTTR_KEYSTORE, DTTR_KEYSTORE_PASS and DTTR_KEY_ALIAS (see Tools/build_release.sh).");
                return false;
            }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = ksPass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = string.IsNullOrEmpty(keyPass) ? ksPass : keyPass;
            if (DTTR.Ads.AdMob.AdMobConfig.UseTestAds)
                Debug.LogWarning("[Build] No production AdMob IDs in AdMobConfig.cs: this release build shows Google TEST ads and earns nothing.");
            return true;
        }
    }
}
