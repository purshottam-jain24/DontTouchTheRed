using System.IO;
using DTTR.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace DTTR.EditorTools
{
    /// <summary>
    /// One-time project setup, run automatically when the editor loads (and from
    /// Tools ▸ Don't Touch the Red ▸ Set Up Project). Every step checks whether it's already
    /// done, so running it again is safe.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string MenuRoot = "Tools/Don't Touch the Red/";
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string FontSrc = "Assets/Fonts/";
        const string FontDst = "Assets/Resources/Fonts/";
        const string MobileSdfShader = "TextMeshPro/Mobile/Distance Field";
        const string ApplicationId = "com.donttouchthered.game";

        static readonly string[] FontFiles = { "SpaceGrotesk-Bold", "Inter-Regular", "Inter-Medium", "Inter-SemiBold" };
        static readonly string[] UnusedPackages =
        {
            "com.unity.learn.iet-framework",
            "com.unity.visualscripting",
            "com.unity.collab-proxy",
        };

        static int _waitFrames;

        static ProjectSetup()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () => Run(interactive: false);
        }

        [MenuItem(MenuRoot + "Set Up Project")]
        static void RunFromMenu() => Run(interactive: true);

        static void Run(bool interactive)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            // 1. TextMeshPro essentials (shaders + settings). Imported asynchronously, so come back later.
            if (Shader.Find(MobileSdfShader) == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
                {
                    Debug.Log("[Setup] Importing TextMeshPro essential resources…");
                    TMP_PackageResourceImporter.ImportResources(true, false, false);
                }
                WaitThenRun();
                return;
            }

            bool changed = false;
            changed |= CreateFontAssets();
            changed |= CreateMainScene();
            changed |= ConfigurePlayer();
            changed |= ConfigureAds();
            RemoveTemplateExtras();

            if (changed) AssetDatabase.SaveAssets();
            if (changed || interactive) Debug.Log("[Setup] Project is set up. Open Assets/Scenes/Main.unity and press Play.");
        }

        static void WaitThenRun()
        {
            _waitFrames = 0;
            EditorApplication.update -= Poll;
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (++_waitFrames < 30) return;
            _waitFrames = 0;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (Shader.Find(MobileSdfShader) == null) return;
            EditorApplication.update -= Poll;
            Run(interactive: false);
        }

        // ── Fonts ──────────────────────────────────────────────

        static bool CreateFontAssets()
        {
            bool changed = false;
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/Fonts");

            foreach (string name in FontFiles)
            {
                string dst = FontDst + name + " SDF.asset";
                if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(dst) != null) continue;

                var font = AssetDatabase.LoadAssetAtPath<Font>(FontSrc + name + ".ttf");
                if (font == null)
                {
                    Debug.LogError("[Setup] Missing font file " + FontSrc + name + ".ttf");
                    continue;
                }

                // Dynamic SDF font: glyphs are rendered on demand from the bundled TTF.
                var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                    AtlasPopulationMode.Dynamic, true);
                if (asset == null)
                {
                    Debug.LogError("[Setup] Could not create font asset for " + name);
                    continue;
                }
                asset.name = name + " SDF";
                AssetDatabase.CreateAsset(asset, dst);

                asset.atlasTextures[0].name = name + " Atlas";
                AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
                asset.material.name = name + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);

                // Pre-render the characters the game always shows, so the first frame doesn't stutter.
                asset.TryAddCharacters("0123456789+· ✕ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz.!'—", out _);
                EditorUtility.SetDirty(asset);
                changed = true;
                Debug.Log("[Setup] Created font asset " + dst);
            }
            return changed;
        }

        // ── Scene ──────────────────────────────────────────────

        static bool CreateMainScene()
        {
            if (File.Exists(ScenePath))
            {
                EnsureBuildScene();
                return false;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x0E, 0x11, 0x16, 255);
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            new GameObject("App").AddComponent<AppBootstrap>();

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildScene();
            Debug.Log("[Setup] Created " + ScenePath);
            return true;
        }

        static void EnsureBuildScene()
        {
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 1 && scenes[0].path == ScenePath) return;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ── Player settings ────────────────────────────────────

        static bool ConfigurePlayer()
        {
            const string marker = "ProjectSettings/DTTRPlayerConfigured.txt";
            if (File.Exists(marker)) return false;

            PlayerSettings.companyName = "Don't Touch the Red";
            PlayerSettings.productName = "Don't Touch the Red";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, ApplicationId);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; // Unity 6.6 minimum
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.bundleVersionCode = 1;

            File.WriteAllText(marker, "Player settings applied by ProjectSetup.cs. Delete this file to apply them again.\n");
            Debug.Log("[Setup] Applied Android player settings (portrait, API 26+, IL2CPP, ARM64).");
            return true;
        }

        // ── Ads ────────────────────────────────────────────────

        static bool ConfigureAds() => SyncAdMobAppId();

        /// <summary>
        /// Puts the AdMob app ID (<see cref="DTTR.Ads.AdMob.AdMobConfig.AppId"/>: yours once set, Google's
        /// test ID until then) into the Google Mobile Ads settings asset. The Android build fails or the
        /// app crashes at launch without one. The settings class is internal to the plugin, so it's
        /// reached by reflection. Returns true if it changed.
        /// </summary>
        public static bool SyncAdMobAppId()
        {
            System.Type settingsType = null;
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                settingsType = asm.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings");
                if (settingsType != null) break;
            }
            if (settingsType == null) return false; // plugin not installed

            var load = settingsType.GetMethod("LoadInstance",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            var settings = load?.Invoke(null, null) as ScriptableObject;
            if (settings == null) return false;

            var so = new SerializedObject(settings);
            var appId = so.FindProperty("adMobAndroidAppId");
            string wanted = DTTR.Ads.AdMob.AdMobConfig.AppId;
            if (appId == null || appId.stringValue == wanted) return false;

            appId.stringValue = wanted;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] AdMob Android app ID set to " + wanted +
                      (wanted == DTTR.Ads.AdMob.AdMobConfig.TestAppId ? " (Google's test app)" : ""));
            return true;
        }

        // ── Template clean-up ──────────────────────────────────

        static void RemoveTemplateExtras()
        {
            if (AssetDatabase.IsValidFolder("Assets/Welcome"))
            {
                AssetDatabase.DeleteAsset("Assets/Welcome");
                Debug.Log("[Setup] Removed the template's Welcome tutorial.");
            }

            string manifest = File.ReadAllText("Packages/manifest.json");
            var toRemove = new System.Collections.Generic.List<string>();
            foreach (string p in UnusedPackages)
                if (manifest.Contains("\"" + p + "\"")) toRemove.Add(p);
            if (toRemove.Count > 0)
            {
                Client.AddAndRemove(null, toRemove.ToArray());
                Debug.Log("[Setup] Removing unused packages: " + string.Join(", ", toRemove));
            }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
