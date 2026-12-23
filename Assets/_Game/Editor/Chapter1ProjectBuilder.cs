using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;
using Luo2.UI;

namespace Luo2.Editor
{
    /// <summary>
    /// Upgrades Chapter 1 Prefabs, Weapon Handle Pivots, Per-Frame Hand Grip Sockets,
    /// Luo Shirtless Red-Hot Rage, Xia Dwarven Rune Shoulder Cannon, Tiefling Boss Wu Shurui,
    /// 3-Sub-Stage Tutorials, Interactive Hazards, uGUI Trait/Ult HUD, and Android Landscape APK Build!
    /// </summary>
    public static class Chapter1ProjectBuilder
    {
        private const string ScenePath = "Assets/_Game/Scenes/Chapter1_DuskStreet.unity";
        private const string TestBuildDefine = "LUO2_TEST_BUILD";
        private const string PrefabDir = "Assets/_Game/Prefabs";
        private const float FloorY = -3.25f;

        private static readonly Dictionary<string, Vector2> WeaponPivots = new Dictionary<string, Vector2>
        {
            ["wpn_hammer.png"] = new Vector2(0.300f, 0.628f),
            ["wpn_wrench.png"] = new Vector2(0.255f, 0.465f),
            ["wpn_pistol.png"] = new Vector2(0.195f, 0.465f),
            ["luo_arm_weapon.png"] = new Vector2(0.16f, 0.52f),
            ["luo_arm_weapon_fingers.png"] = new Vector2(0.16f, 0.52f),
            ["xia_arm_weapon.png"] = new Vector2(0.16f, 0.52f),
            ["xia_arm_weapon_fingers.png"] = new Vector2(0.16f, 0.52f),
            ["prop_retractable_gate.png"] = new Vector2(1.0f, 0.03f),
            ["prop_barrier_arm.png"] = new Vector2(0.92f, 0.5f),
            ["prop_barrier_box.png"] = new Vector2(0.5f, 0.03f)
        };

        [MenuItem("LuoXiang2/1. Import Art & Rebuild Chapter 1 Scene")]
        public static void BuildSceneAndPrefabs()
        {
            ConfigurePlayerSettings();
            ImportAllArtSprites();
            ImportAllAudioClips();

            string anchorJsonPath = "Assets/_Game/Art/Characters/hand_anchors.json";
            string anchorJson = File.Exists(anchorJsonPath) ? File.ReadAllText(anchorJsonPath) : "";

            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory("Assets/_Game/Scenes");

            Sprite shadowSpr = LoadSprite("Assets/_Game/Art/UI/contact_shadow.png");
            Sprite circleSpr = LoadSprite("Assets/_Game/Art/UI/ui_circle.png");
            Sprite ringSpr = LoadSprite("Assets/_Game/Art/UI/ui_ring.png");
            Sprite nailSpr = LoadSprite("Assets/_Game/Art/Weapons/proj_nail.png");
            Sprite hellfireOrbSpr = LoadSprite("Assets/_Game/Art/Weapons/proj_hellfire_orb.png");


            // 1. Save Chapter 1 multi-frame Enemy + Tiefling Mini-Boss Wu Shurui Prefabs
            GameObject guardPrefab = CreateEnemyPrefab("Enemy_Guard", EnemyId.Guard, "Guard", shadowSpr, circleSpr, ringSpr, nailSpr, null);
            GameObject wuShuruiPrefab = CreateEnemyPrefab("Boss_WuShurui", EnemyId.WuShuruiTieflingBoss, "WuShurui", shadowSpr, circleSpr, ringSpr, nailSpr, hellfireOrbSpr);
            GameObject grandpaPrefab = CreateEnemyPrefab("Enemy_GuardGrandpa", EnemyId.GuardGrandpa, "GuardGrandpa", shadowSpr, circleSpr, ringSpr, nailSpr, null);

            // 2. Save 8-frame Hero Prefabs with exact per-frame palm anchors & Finger-Over-Handle overlays!
            GameObject luoPrefab = CreateHeroPrefab("Hero_LuoXiang", HeroId.Luo, "Luo", 5.6f, shadowSpr, anchorJson);
            GameObject xiaPrefab = CreateHeroPrefab("Hero_XiaWeisong", HeroId.Xia, "Xia", 6.8f, shadowSpr, anchorJson);
            GameObject zhuoPrefab = CreateHeroPrefab("Hero_ZhuoJiabin", HeroId.Zhuo, "ZhuoNinja", 7.1f, shadowSpr, anchorJson);

            // 3. Author Chapter 1 Scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var systemsGo = new GameObject("GameSystems");
            systemsGo.AddComponent<InputIntentSource>();

            systemsGo.AddComponent<GameFeelDirector>();

            var audio = systemsGo.AddComponent<AudioDirector>();
            WireAudioClips(audio);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.12f, 0.18f, 1f);
            camGo.AddComponent<AudioListener>();

            var camRig = camGo.AddComponent<ParallaxCameraRig2D>();
            camRig.targetCamera = cam;
            camRig.minWorldX = StreetBounds.EntranceMinX;
            camRig.maxWorldX = StreetBounds.WorldLength;
            camRig.fixedCameraY = 0f;
            camRig.baseOrthoSize = 5.4f;

            var envRoot = new GameObject("Environment_2DParallax");
            var skyLayer = BuildTiledBackgroundStrip("SkyFar_Layer", "Assets/_Game/Art/Backgrounds/bg_sky_far.png",
                SortingOrder.SkyFar, 8, 38.4f, 0.35f, envRoot.transform, zoneTint: false, startIndex: -1);
            // Dedicated AI-painted Chinese Residential Compound Exterior Map (2304x1080 -> x = -23.04..0.00!)
            var extGo = new GameObject("EntranceOutside_Layer");
            extGo.transform.SetParent(envRoot.transform, false);
            extGo.transform.position = new Vector3(-11.52f, 0f, 0f);
            var extSr = extGo.AddComponent<SpriteRenderer>();
            extSr.sprite = LoadSprite("Assets/_Game/Art/Backgrounds/bg_hegang_gate_outside.png");
            extSr.sortingOrder = SortingOrder.StreetMain;
            // Inner Village Shop Street starts strictly at x = 0.0f! (12 x 19.2u non-mirrored asymmetric tiles!)
            var streetLayer = BuildTiledBackgroundStrip("StreetMain_Layer", "Assets/_Game/Art/Backgrounds/bg_street_main.png",
                SortingOrder.StreetMain, 12, 19.2f, 0f, envRoot.transform, zoneTint: false, startIndex: 0);

            camRig.layers = new[]
            {
                new ParallaxCameraRig2D.ParallaxLayer { layerRoot = skyLayer, parallaxFactor = 0.62f, baseX = 0f },
                new ParallaxCameraRig2D.ParallaxLayer { layerRoot = streetLayer, parallaxFactor = 0.0f, baseX = 0f }
            };

            BuildPhysicsStage(envRoot.transform);

            var luoInst = (GameObject)PrefabUtility.InstantiatePrefab(luoPrefab);
            luoInst.transform.position = new Vector3(3.5f, StreetBounds.DefaultLaneY, 0f);
            luoInst.SetActive(false);
            var xiaInst = (GameObject)PrefabUtility.InstantiatePrefab(xiaPrefab);
            xiaInst.transform.position = new Vector3(3.5f, StreetBounds.DefaultLaneY, 0f);
            xiaInst.SetActive(true);
            var zhuoInst = (GameObject)PrefabUtility.InstantiatePrefab(zhuoPrefab);
            zhuoInst.transform.position = new Vector3(3.5f, StreetBounds.DefaultLaneY, 0f);
            zhuoInst.SetActive(false);

            var party = systemsGo.AddComponent<HeroPartyDirector>();
            party.luoHero = luoInst.GetComponent<HeroController2D>();
            party.xiaHero = xiaInst.GetComponent<HeroController2D>();
            party.zhuoHero = zhuoInst.GetComponent<HeroController2D>();
            party.hammerSprite = LoadSprite("Assets/_Game/Art/Weapons/wpn_hammer.png");
            party.wrenchSprite = LoadSprite("Assets/_Game/Art/Weapons/wpn_wrench.png");
            party.pistolSprite = LoadSprite("Assets/_Game/Art/Weapons/wpn_pistol.png");
            party.nailProjSprite = nailSpr;
            party.runeBoltSprite = LoadSprite("Assets/_Game/Art/Weapons/proj_rune_bolt.png");
            party.windBladeProjSprite = LoadSprite("Assets/_Game/Art/Weapons/proj_wind_blade.png");
            party.kunaiProjSprite = LoadSprite("Assets/_Game/Art/Weapons/proj_kunai.png");
            party.shurikenProjSprite = LoadSprite("Assets/_Game/Art/Weapons/proj_shuriken.png");

            var interactablesRoot = new GameObject("StageInteractables").transform;
            // Exterior Compound Entrance Gate (电动伸缩门 + 道闸起落杆 aligned flush inside AI archway -5.92..-2.55!)
            Sprite retractSpr = LoadSprite("Assets/_Game/Art/Props/prop_retractable_gate.png");
            Sprite barrierArmSpr = LoadSprite("Assets/_Game/Art/Props/prop_barrier_arm.png");
            Sprite barrierBoxSpr = LoadSprite("Assets/_Game/Art/Props/prop_barrier_box.png");
            HegangVillageGate2D entranceGate = CreateCompoundGate("HegangVillageGate", retractSpr, barrierArmSpr, barrierBoxSpr,
                new Vector3(-2.55f, -2.72f, 0f), interactablesRoot);

            // V15 Clean Street: ALL shared weapon pickups REMOVED; V30: Bell Shrines REMOVED per client spec!
            var crateSpr = LoadSprite("Assets/_Game/Art/Props/prop_crate.png");
            var crates = new[]
            {
                CreateBreakableCrate("Crate_01", crateSpr, new Vector3(30.0f, -3.60f, 0f), interactablesRoot),
                CreateBreakableCrate("Crate_02", crateSpr, new Vector3(96.0f, -3.60f, 0f), interactablesRoot),
                CreateBreakableCrate("Crate_03", crateSpr, new Vector3(132.0f, -3.60f, 0f), interactablesRoot),
                CreateBreakableCrate("Crate_04", crateSpr, new Vector3(178.0f, -3.60f, 0f), interactablesRoot)
            };

            // V11 Clean Street: ALL 10 street hazards (fire hydrants, power boxes, scooters) REMOVED per client spec!
            var stage = systemsGo.AddComponent<Chapter1StageDirector>();
            stage.cameraRig = camRig;
            stage.fullStageMinX = StreetBounds.EntranceMinX;
            stage.fullStageMaxX = StreetBounds.WorldLength;
            stage.streetFloorY = StreetBounds.DefaultLaneY;
            stage.enemyPrefabs = new[] { guardPrefab, wuShuruiPrefab, grandpaPrefab };
            stage.weaponPickups = new WeaponPickup2D[0];
            stage.breakables = crates;
            stage.streetHazards = new StreetHazard2D[0];
            stage.entranceGate = entranceGate;
            stage.magicCrystalDropSprite = LoadSprite("Assets/_Game/Art/Props/prop_magic_crystal.png");
            stage.potionDropSprite = LoadSprite("Assets/_Game/Art/UI/icon_potion.png");
            stage.allowAutoBossSpawn = false;
            stage.bossTriggerX = 192.0f;
            stage.bossSpawnX = 204.0f;
            // V26: Village interior starts completely empty (6 Grandpas + 4 Guards spawn right after Wu's CG cutscene!)
            stage.waveZones = new WaveZoneSpec[0];
            stage.spawnTable = new EnemySpawnPoint[0];

            Font uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/Fonts/HoyoUiFont.ttf");
            if (uiFont == null)
                uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Font displayFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/Fonts/HoyoDisplayFont.ttf");
            if (displayFont == null)
                displayFont = uiFont;

            systemsGo.AddComponent<HotUpdateService>();

            HoyoUiBuilder.BuildAdaptiveCanvasUi(systemsGo, uiFont, displayFont, circleSpr, ringSpr, party);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Chapter1ProjectBuilder] V23 Stylized Typography & Fullscreen Scene built cleanly: " + ScenePath);
        }

        // Re-apply sprite/audio import settings (ASTC, voice load type) without
        // rebuilding scene/prefabs. Used by batch import-setting changes.
        [MenuItem("LuoXiang2/1B. Apply Import Settings Only")]
        public static void ApplyImportSettingsOnly()
        {
            ImportAllArtSprites();
            ImportAllAudioClips();
            AssetDatabase.SaveAssets();
            Debug.Log("[Chapter1ProjectBuilder] Import settings applied (ASTC 6x6 Android, voice CompressedInMemory).");
        }

        [MenuItem("LuoXiang2/2. Build Windows Dev Player (With Verifier)")]
        public static void BuildWindowsDev()
        {
            BuildSceneAndPrefabs();
            BuildWindowsInternal("Build/WindowsDev/LuoXiang2Dev.exe", BuildOptions.Development);
        }

        [MenuItem("LuoXiang2/2B. Build Linux Dev Player (Preview Only)")]
        public static void BuildLinuxDevPreview()
        {
            BuildSceneAndPrefabs();
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build/LinuxDev/LuoXiang2Dev"));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = fullPath,
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.Development
            });
            Debug.Log($"[Chapter1ProjectBuilder] Build Linux Dev -> {report.summary.result} (errors={report.summary.totalErrors})");
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        [MenuItem("LuoXiang2/3. Build Windows Release Player (Clean Playable)")]
        public static void BuildWindowsRelease()
        {
            BuildSceneAndPrefabs();
            BuildWindowsInternal("Build/Windows/LuoXiang2.exe", BuildOptions.None);
        }

        [MenuItem("LuoXiang2/3B. Build Windows Test Player (With Cheat & Jump Panel)")]
        public static void BuildWindowsTest()
        {
            BuildSceneAndPrefabs();
            BuildWindowsInternal("Build/WindowsTest/LuoXiang2Test.exe", BuildOptions.None, testBuild: true);
        }

        [MenuItem("LuoXiang2/4. Build Android Landscape APK")]
        public static void BuildAndroidApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogWarning("[Chapter1ProjectBuilder] Android Build Support module is not installed in Unity Hub yet. Install 'Android Build Support' (with OpenJDK & SDK/NDK) to export the landscape APK.");
                return;
            }

            BuildSceneAndPrefabs();
            ConfigurePlayerSettings();
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.luoxiang.hegang2");
            PlayerSettings.Android.bundleVersionCode = 3;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            // Signing key lives OUTSIDE the repo (see Docs/AILISI-APK-BUILD.md).
            // Path/password come from the environment, never from source.
            string keystorePath = Environment.GetEnvironmentVariable("LUOXIANG2_KEYSTORE_PATH");
            string keystorePass = Environment.GetEnvironmentVariable("LUOXIANG2_KEYSTORE_PASS");
            if (string.IsNullOrEmpty(keystorePath) || !File.Exists(keystorePath) || string.IsNullOrEmpty(keystorePass))
                throw new InvalidOperationException(
                    "Android signing not configured: set LUOXIANG2_KEYSTORE_PATH (keystore file outside the repo) " +
                    "and LUOXIANG2_KEYSTORE_PASS before building. See Docs/AILISI-APK-BUILD.md.");
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(keystorePath);
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName =
                Environment.GetEnvironmentVariable("LUOXIANG2_KEY_ALIAS") ?? "ailisi";
            PlayerSettings.Android.keyaliasPass =
                Environment.GetEnvironmentVariable("LUOXIANG2_KEY_PASS") ?? keystorePass;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build/Android/LuoXiang2.apk"));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            // Release APK must never inherit a persisted cheat/test define.
            string originalDefines = SetTestBuildDefine(NamedBuildTarget.Android, enabled: false);
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = fullPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
            }
            finally
            {
                RestoreScriptingDefines(NamedBuildTarget.Android, originalDefines);
            }

            Debug.Log($"[Chapter1ProjectBuilder] Build Android APK -> {report.summary.result} (errors={report.summary.totalErrors})");
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        private static void BuildWindowsInternal(string relExePath, BuildOptions opts, bool testBuild = false)
        {
            ConfigurePlayerSettings();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", relExePath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            // Set the symbol in PlayerSettings (not extraScriptingDefines) so
            // ReleaseStripProcessor and the compiler agree on cheat inclusion.
            // Release/dev builds force it off; only the explicit test build enables it.
            string originalDefines = SetTestBuildDefine(NamedBuildTarget.Standalone, testBuild);
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = fullPath,
                    target = BuildTarget.StandaloneWindows64,
                    options = opts
                });
            }
            finally
            {
                RestoreScriptingDefines(NamedBuildTarget.Standalone, originalDefines);
            }

            Debug.Log($"[Chapter1ProjectBuilder] Build {relExePath} -> {report.summary.result} (errors={report.summary.totalErrors})");
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        private static string SetTestBuildDefine(NamedBuildTarget target, bool enabled)
        {
            string original = PlayerSettings.GetScriptingDefineSymbols(target) ?? "";
            var defines = original.Split(';')
                .Select(d => d.Trim())
                .Where(d => d.Length > 0 && d != TestBuildDefine)
                .ToList();
            if (enabled) defines.Add(TestBuildDefine);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
            return original;
        }

        private static void RestoreScriptingDefines(NamedBuildTarget target, string original)
        {
            PlayerSettings.SetScriptingDefineSymbols(target, original ?? "");
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "LuoXiangStudio";
            PlayerSettings.productName = "Luo Xiang & Xia Weisong 2";
            PlayerSettings.bundleVersion = "0.03";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            ConfigureAppIcon();
        }

        private static void ConfigureAppIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/UI/app_icon_pangmao.png");
            var iconBg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/UI/app_icon_pangmao_bg.png");
            var iconFg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/UI/app_icon_pangmao_fg.png");
            if (icon == null)
            {
                Debug.LogError("[Chapter1ProjectBuilder] app icon texture missing");
                return;
            }
            foreach (var kind in new[] { UnityEditor.Android.AndroidPlatformIconKind.Adaptive })
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                if (icons == null || icons.Length == 0) continue;
                foreach (var platformIcon in icons)
                {
                    platformIcon.SetTextures(kind == UnityEditor.Android.AndroidPlatformIconKind.Adaptive && iconBg != null && iconFg != null
                        ? new[] { iconBg, iconFg, iconFg }
                        : new[] { icon });
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new[] { icon });
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, new[] { icon });
            Debug.Log("[Chapter1ProjectBuilder] Android/Standalone app icon set to pangmao.");
        }

        private static void ImportAllArtSprites()
        {
            string[] pngs = Directory.GetFiles("Assets/_Game/Art", "*.png", SearchOption.AllDirectories);
            foreach (string rawPath in pngs)
            {
                string path = rawPath.Replace('\\', '/');
                string fname = Path.GetFileName(path);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                bool isChar = path.Contains("/Characters/");
                bool isCutscene = path.Contains("/Cutscenes/");
                bool isTachie = path.Contains("/Tachie/");
                bool isBottomProp = path.Contains("prop_crate")
                                    || path.Contains("prop_hegang_gate")
                                    || path.Contains("hazard_hydrant")
                                    || path.Contains("hazard_powerbox") || path.Contains("hazard_scooter");

                float ppu = isChar ? 175f : 100f;
                Vector2 pivot;
                if (WeaponPivots.TryGetValue(fname, out Vector2 wpnGripPivot))
                {
                    // Exact weapon handle grip pivot!
                    pivot = wpnGripPivot;
                }
                else if (isChar)
                {
                    pivot = new Vector2(256f / 512f, 16f / 512f);
                }
                else if (isBottomProp)
                {
                    pivot = new Vector2(0.5f, 0.03f);
                }
                else
                {
                    pivot = new Vector2(0.5f, 0.5f);
                }

                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                settings.spritePixelsPerUnit = ppu;
                settings.alphaIsTransparency = true;
                settings.mipmapEnabled = false;
                settings.filterMode = FilterMode.Bilinear;
                Vector4 border = Vector4.zero;
                if (fname == "ui_frame_panel.png")
                    border = new Vector4(36f, 36f, 36f, 36f);
                else if (fname == "ui_bar_bg.png")
                    border = new Vector4(16f, 10f, 16f, 10f);
                else if (fname == "ui_slot_weapon.png")
                    border = new Vector4(44f, 44f, 44f, 44f);
                else if (fname == "hoyo_panel_glass.png")
                    border = new Vector4(24f, 24f, 24f, 24f);
                else if (fname == "hoyo_panel_card.png")
                    border = new Vector4(20f, 20f, 20f, 20f);
                else if (fname == "hoyo_btn_ivory.png" || fname == "hoyo_btn_slate.png")
                    border = new Vector4(32f, 16f, 32f, 16f);
                else if (fname == "hoyo_btn_row.png")
                    border = new Vector4(18f, 12f, 18f, 12f);
                else if (fname == "hoyo_bar_track.png")
                    border = new Vector4(12f, 6f, 12f, 6f);
                else if (fname == "hoyo_keycap_pill.png")
                    border = new Vector4(14f, 8f, 14f, 8f);
                settings.spriteBorder = border;
                imp.SetTextureSettings(settings);

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.spriteBorder = border;
                // Batch 3 (v50): ASTC 6x6 on Android. Uncompressed sprites kept
                // ~403MB resident; ASTC 6x6 brings that to roughly 45MB.
                imp.textureCompression = TextureImporterCompression.Compressed;
                imp.maxTextureSize = (isCutscene || isTachie) ? 2048 : 4096;
                var androidSettings = imp.GetPlatformTextureSettings("Android");
                androidSettings.overridden = true;
                androidSettings.format = TextureImporterFormat.ASTC_6x6;
                androidSettings.textureCompression = TextureImporterCompression.Compressed;
                androidSettings.maxTextureSize = imp.maxTextureSize;
                imp.SetPlatformTextureSettings(androidSettings);
                imp.SaveAndReimport();
            }
            AssetDatabase.Refresh();
        }


        private static void ImportAllAudioClips()
        {
            if (!Directory.Exists("Assets/_Game/Audio")) return;
            string[] files = Directory.GetFiles("Assets/_Game/Audio", "*.*", SearchOption.AllDirectories);
            foreach (string rawPath in files)
            {
                string ext = Path.GetExtension(rawPath).ToLowerInvariant();
                if (ext != ".ogg" && ext != ".wav" && ext != ".mp3") continue;
                string path = rawPath.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;

                bool isMusic = path.Contains("/MusicV31/") || path.Contains("/Music/");
                bool isVoice = path.Contains("/Voice/");
                bool isAmb = Path.GetFileName(path).StartsWith("amb_", StringComparison.OrdinalIgnoreCase);

                var s = imp.defaultSampleSettings;
                bool changed = false;
                if (isMusic)
                {
                    if (imp.forceToMono) { imp.forceToMono = false; changed = true; }
                    if (s.loadType != AudioClipLoadType.Streaming) { s.loadType = AudioClipLoadType.Streaming; changed = true; }
                    if (s.compressionFormat != AudioCompressionFormat.Vorbis) { s.compressionFormat = AudioCompressionFormat.Vorbis; changed = true; }
                    if (Mathf.Abs(s.quality - 0.7f) > 0.01f) { s.quality = 0.7f; changed = true; }
                }
                else if (isVoice)
                {
                    // Batch 3 (v50): voice lines stay compressed in memory and
                    // decode on play; DecompressOnLoad kept ~30MB resident.
                    if (!imp.forceToMono) { imp.forceToMono = true; changed = true; }
                    if (s.loadType != AudioClipLoadType.CompressedInMemory) { s.loadType = AudioClipLoadType.CompressedInMemory; changed = true; }
                }
                else if (!isAmb)
                {
                    if (!imp.forceToMono) { imp.forceToMono = true; changed = true; }
                    if (s.loadType != AudioClipLoadType.DecompressOnLoad) { s.loadType = AudioClipLoadType.DecompressOnLoad; changed = true; }
                }
                if (changed)
                {
                    imp.defaultSampleSettings = s;
                    imp.SaveAndReimport();
                }
            }
        }


        private static Sprite LoadSprite(string path) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static Sprite[] LoadFrameSeq(string prefixNoExt, int count)
        {
            var list = new List<Sprite>(count);
            for (int i = 0; i < count; i++)
            {
                var s = LoadSprite($"{prefixNoExt}{i}.png");
                if (s != null) list.Add(s);
            }
            return list.ToArray();
        }

        private static Sprite[] LoadFrames(params string[] paths)
        {
            var list = new List<Sprite>(paths.Length);
            foreach (var path in paths)
            {
                var spr = LoadSprite(path);
                if (spr != null) list.Add(spr);
            }
            return list.ToArray();
        }

        // Ailisi in-between frame sets: original keyframes + generated _mid frames interleaved.
        // Idle is single-frame (procedural breathing); generated idle1 frames are retired.
        private static Sprite[] Idle2(string p) => LoadFrames($"{p}_idle.png");
        private static Sprite[] Run8(string p) => LoadFrames(
            $"{p}_run0.png", $"{p}_run_mid_a.png", $"{p}_run1.png", $"{p}_run2.png",
            $"{p}_run_mid_b.png", $"{p}_run3.png", $"{p}_run4.png", $"{p}_run5.png");
        private static Sprite[] Dodge5(string p) => LoadFrames(
            $"{p}_dodge0.png", $"{p}_dodge_mid_a.png", $"{p}_dodge1.png",
            $"{p}_dodge_mid_b.png", $"{p}_dodge2.png");
        // Attack clip: windup / in-between / strike / in-between / recover.
        // Characters without _mid_a/_mid_b yet load the original 3 frames (missing files skipped).
        private static Sprite[] AtkFrames(string p, int n) => LoadFrames(
            $"{p}_atk{n}_0.png", $"{p}_atk{n}_mid_a.png", $"{p}_atk{n}_mid.png",
            $"{p}_atk{n}_mid_b.png", $"{p}_atk{n}_1.png");
        private static Sprite[] Skill6(string p) => LoadFrames(
            $"{p}_skill0.png", $"{p}_skill_mid_a.png", $"{p}_skill1.png",
            $"{p}_skill2.png", $"{p}_skill_mid_b.png", $"{p}_skill3.png");
        private static Sprite[] Hurt4(string p) => LoadFrames(
            $"{p}_hurt0.png", $"{p}_hurt_mid.png", $"{p}_hurt1.png", $"{p}_hurt2.png");

        private static Sprite[] LoadSeqAuto(string prefixNoExt)
        {
            var list = new List<Sprite>();
            for (int i = 0; i < 10; i++)
            {
                var spr = LoadSprite($"{prefixNoExt}_seq{i}.png");
                if (spr == null) break;
                list.Add(spr);
            }
            return list.Count > 0 ? list.ToArray() : null;
        }

        private static Vector2 ParseGripAnchor(string json, string heroFolder, string poseKey, Vector2 fallback)
        {
            if (string.IsNullOrEmpty(json)) return fallback;
            int hIdx = json.IndexOf($"\"{heroFolder}\"", StringComparison.Ordinal);
            if (hIdx < 0) return fallback;
            string sub = json.Substring(hIdx);
            var m = Regex.Match(sub, $"\"{poseKey}\"\\s*:\\s*\\{{\\s*\"x\"\\s*:\\s*([-0-9.]+)\\s*,\\s*\"y\"\\s*:\\s*([-0-9.]+)");
            if (!m.Success) return fallback;
            return new Vector2(
                float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
        }

        private static Vector2 ParseAnchorInSection(string json, string section, string heroFolder, string poseKey, Vector2 fallback)
        {
            if (string.IsNullOrEmpty(json)) return fallback;
            int sIdx = json.IndexOf($"\"{section}\"", StringComparison.Ordinal);
            if (sIdx < 0) return fallback;
            int hIdx = json.IndexOf($"\"{heroFolder}\"", sIdx, StringComparison.Ordinal);
            if (hIdx < 0) return fallback;
            string sub = json.Substring(hIdx);
            var m = Regex.Match(sub, $"\"{poseKey}\"\\s*:\\s*\\{{\\s*\"x\"\\s*:\\s*([-0-9.]+)\\s*,\\s*\"y\"\\s*:\\s*([-0-9.]+)");
            if (!m.Success) return fallback;
            return new Vector2(
                float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
        }

        private static Vector2 ParseArmHandOffset(string json, string heroFolder, Vector2 fallback)
        {
            if (string.IsNullOrEmpty(json)) return fallback;
            int sIdx = json.IndexOf("\"armHandOffsets\"", StringComparison.Ordinal);
            if (sIdx < 0) return fallback;
            string sub = json.Substring(sIdx);
            var m = Regex.Match(sub, $"\"{heroFolder}\"\\s*:\\s*\\[\\s*([-0-9.]+)\\s*,\\s*([-0-9.]+)\\s*\\]");
            if (!m.Success) return fallback;
            return new Vector2(
                float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
        }

        private static GameObject CreateHeroPrefab(string prefabName, HeroId id, string folder,
            float speed, Sprite shadowSpr, string anchorJson)
        {
            var root = new GameObject(prefabName);
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = root.AddComponent<BoxCollider2D>();
            col.size = id == HeroId.Xia ? new Vector2(0.76f, 1.78f) : new Vector2(0.84f, 2.08f);
            col.offset = new Vector2(0f, col.size.y * 0.5f);
            col.isTrigger = true;

            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(root.transform, false);
            var shSr = shadowGo.AddComponent<SpriteRenderer>();
            shSr.sprite = shadowSpr;
            shSr.sortingOrder = SortingOrder.Shadows;

            var visGo = new GameObject("Visual");
            visGo.transform.SetParent(root.transform, false);
            visGo.transform.localScale = Vector3.one;

            var bodySr = visGo.AddComponent<SpriteRenderer>();
            bodySr.sortingOrder = SortingOrder.ActiveHero;

            string prefix = $"Assets/_Game/Art/Characters/{folder}/{folder.ToLower()}";

            // V9 2D Modular Weapon-Arm Rig (tucked naturally behind torso):
            // WeaponArmBack (-3) -> WeaponSocket (-2) -> WeaponArmFingers (-1) -> Body (0)!
            var armPivotGo = new GameObject("WeaponArmPivot");
            armPivotGo.transform.SetParent(visGo.transform, false);

            var armBackGo = new GameObject("WeaponArmBack");
            armBackGo.transform.SetParent(armPivotGo.transform, false);
            var armBackSr = armBackGo.AddComponent<SpriteRenderer>();
            armBackSr.sprite = LoadSprite($"{prefix}_arm_weapon.png");
            armBackSr.sortingOrder = SortingOrder.ActiveHero - 3;
            armBackSr.enabled = false;

            var wpnPivot = new GameObject("WeaponSocket");
            wpnPivot.transform.SetParent(armPivotGo.transform, false);
            var wpnSr = wpnPivot.AddComponent<SpriteRenderer>();
            wpnSr.sortingOrder = SortingOrder.ActiveHero - 2;
            wpnSr.enabled = false;

            var armFngGo = new GameObject("WeaponArmFingers");
            armFngGo.transform.SetParent(armPivotGo.transform, false);
            var armFngSr = armFngGo.AddComponent<SpriteRenderer>();
            armFngSr.sprite = LoadSprite($"{prefix}_arm_weapon_fingers.png");
            armFngSr.sortingOrder = SortingOrder.ActiveHero - 1;
            armFngSr.enabled = false;

            // Legacy finger overlay kept inactive when modular arm rig is active
            var fingerGo = new GameObject("FingerGripOverlay");
            fingerGo.transform.SetParent(visGo.transform, false);
            var fingerSr = fingerGo.AddComponent<SpriteRenderer>();
            fingerSr.sortingOrder = SortingOrder.HeroFingerOverlay;
            fingerSr.enabled = false;

            var anim = root.AddComponent<CharacterAnimator2D>();
            anim.idleSprite = LoadSprite($"{prefix}_idle.png");
            anim.runFrames = new[]
            {
                LoadSprite($"{prefix}_run0.png"),
                LoadSprite($"{prefix}_run1.png"),
                LoadSprite($"{prefix}_run2.png"),
                LoadSprite($"{prefix}_run3.png")
            };
            anim.attackSprite = LoadSprite($"{prefix}_attack.png");
            anim.attack2Sprite = LoadSprite($"{prefix}_attack2.png");
            anim.hurtSprite = LoadSprite($"{prefix}_hurt.png");

            anim.armedIdleSprite = LoadSprite($"{prefix}_idle_armed.png");
            anim.armedRunFrames = new[]
            {
                LoadSprite($"{prefix}_run0_armed.png"),
                LoadSprite($"{prefix}_run1_armed.png"),
                LoadSprite($"{prefix}_run2_armed.png"),
                LoadSprite($"{prefix}_run3_armed.png")
            };
            anim.armedAttackSprite = LoadSprite($"{prefix}_attack_armed.png");
            anim.armedAttack2Sprite = LoadSprite($"{prefix}_attack2_armed.png");
            anim.armedHurtSprite = LoadSprite($"{prefix}_hurt_armed.png");

            if (id == HeroId.Luo)
            {
                anim.scaleBoostOnAlternateForm = true;
                string hammerPrefix = "Assets/_Game/Art/Characters/LuoHammer/luohammer";
                Sprite hammerIdle = LoadSprite($"{hammerPrefix}_idle.png");
                if (hammerIdle != null)
                {
                    anim.idleSprite = hammerIdle;
                    anim.idleFrames = Idle2(hammerPrefix);
                    anim.runFrames = Run8(hammerPrefix);
                    anim.dodgeFrames = Dodge5(hammerPrefix);
                    anim.attack1Frames = AtkFrames(hammerPrefix, 1);
                    anim.attack2Frames = AtkFrames(hammerPrefix, 2);
                    anim.attack3Frames = AtkFrames(hammerPrefix, 3);
                    anim.skillFrames = Skill6(hammerPrefix);
                    anim.skillChargeSprite = LoadSprite($"{hammerPrefix}_skill_charge.png");
                    anim.hurtFrames = Hurt4(hammerPrefix);
                    anim.attackSprite = LoadSprite($"{hammerPrefix}_attack.png");
                    anim.attack2Sprite = LoadSprite($"{hammerPrefix}_attack2.png");
                    anim.hurtSprite = LoadSprite($"{hammerPrefix}_hurt.png");
                    anim.skillSprite = LoadSprite($"{hammerPrefix}_skill.png");
                    anim.armedIdleSprite = null;
                    anim.armedRunFrames = null;
                    anim.armedAttackSprite = null;
                    anim.armedAttack2Sprite = null;
                    anim.armedHurtSprite = null;
                }

                string ragePrefix = "Assets/_Game/Art/Characters/LuoRage/luorage";
                anim.altIdleSprite = LoadSprite($"{ragePrefix}_idle.png");
                anim.altRunFrames = new[]
                {
                    LoadSprite($"{ragePrefix}_run0.png"),
                    LoadSprite($"{ragePrefix}_run1.png"),
                    LoadSprite($"{ragePrefix}_run2.png"),
                    LoadSprite($"{ragePrefix}_run3.png")
                };
                anim.altAttackSprite = LoadSprite($"{ragePrefix}_attack.png");
                anim.altAttack2Sprite = LoadSprite($"{ragePrefix}_attack2.png");
                anim.altHurtSprite = LoadSprite($"{ragePrefix}_hurt.png");
            }
            else if (id == HeroId.Xia)
            {
                // V29 Xia Weisong · Classic multi-frame zero-reuse action sets!
                anim.idleFrames = Idle2(prefix);
                anim.runFrames = Run8(prefix);
                anim.dodgeFrames = Dodge5(prefix);
                anim.attack1Frames = AtkFrames(prefix, 1);
                anim.attack2Frames = AtkFrames(prefix, 2);
                anim.attack3Frames = AtkFrames(prefix, 3);
                anim.skillFrames = LoadFrameSeq($"{prefix}_skill", 4);
                anim.combo3UsesSkillFrames = false; // Ailisi: Xia combo 3rd = mini tornado, use atk3 frames
                anim.hurtFrames = Hurt4(prefix);
                anim.armedIdleSprite = null;
                anim.armedRunFrames = null;
                anim.armedAttackSprite = null;
                anim.armedAttack2Sprite = null;
                anim.armedHurtSprite = null;

                // V29 Xia Weisong · Wind alt form multi-frame zero-reuse sprites!
                string windPrefix = "Assets/_Game/Art/Characters/XiaWind/xiawind";
                Sprite windIdle = LoadSprite($"{windPrefix}_idle.png");
                if (windIdle != null)
                {
                    anim.altIdleSprite = windIdle;
                    anim.altIdleFrames = Idle2(windPrefix);
                    anim.altRunFrames = Run8(windPrefix);
                    anim.altDodgeFrames = Dodge5(windPrefix);
                    anim.altAttack1Frames = AtkFrames(windPrefix, 1);
                    anim.altAttack2Frames = AtkFrames(windPrefix, 2);
                    anim.altAttack3Frames = AtkFrames(windPrefix, 3);
                    anim.altSkillFrames = Skill6(windPrefix);
                    anim.altHurtFrames = Hurt4(windPrefix);
                    anim.altAttackSprite = LoadSprite($"{windPrefix}_attack.png");
                    anim.altAttack2Sprite = LoadSprite($"{windPrefix}_attack2.png");
                    anim.altHurtSprite = LoadSprite($"{windPrefix}_hurt.png");
                }
                var cannonGo = new GameObject("DwarfShoulderCannon");
                cannonGo.transform.SetParent(visGo.transform, false);
                cannonGo.transform.localPosition = new Vector3(-0.08f, 1.48f, 0f);
                cannonGo.transform.localScale = Vector3.one * 0.42f;
                var cannonSr = cannonGo.AddComponent<SpriteRenderer>();
                cannonSr.sprite = LoadSprite("Assets/_Game/Art/Props/prop_dwarf_cannon.png");
                cannonSr.sortingOrder = SortingOrder.DwarfShoulderCannon;
                cannonSr.enabled = false;
                anim.shoulderCannonPivot = cannonGo.transform;
                anim.shoulderCannonRenderer = cannonSr;
            }
            else if (id == HeroId.Zhuo)
            {
                string zPrefix = "Assets/_Game/Art/Characters/ZhuoNinja/zhuoninja";
                anim.idleSprite = LoadSprite($"{zPrefix}_idle.png");
                anim.idleFrames = Idle2(zPrefix);
                anim.runFrames = Run8(zPrefix);
                anim.dodgeFrames = Dodge5(zPrefix);
                anim.attack1Frames = AtkFrames(zPrefix, 1);
                anim.attack2Frames = AtkFrames(zPrefix, 2);
                anim.attack3Frames = AtkFrames(zPrefix, 3);
                anim.skillFrames = LoadFrames($"{zPrefix}_skill0.png", $"{zPrefix}_skill_mid.png", $"{zPrefix}_skill1.png", $"{zPrefix}_skill2.png");
                anim.skillRecastFrames = LoadFrames($"{zPrefix}_skill_recast0.png", $"{zPrefix}_skill_recast_mid.png", $"{zPrefix}_skill_recast1.png", $"{zPrefix}_skill_recast2.png");
                anim.hurtFrames = Hurt4(zPrefix);
                anim.attackSprite = LoadSprite($"{zPrefix}_attack.png");
                anim.attack2Sprite = LoadSprite($"{zPrefix}_attack2.png");
                anim.hurtSprite = LoadSprite($"{zPrefix}_hurt.png");
                anim.armedIdleSprite = null;
                anim.armedRunFrames = null;
                anim.armedAttackSprite = null;
                anim.armedAttack2Sprite = null;
                anim.armedHurtSprite = null;
            }

            anim.idleFingerSprite = LoadSprite($"{prefix}_idle_fingers.png");
            anim.runFingerSprites = new[]
            {
                LoadSprite($"{prefix}_run0_fingers.png"),
                LoadSprite($"{prefix}_run1_fingers.png"),
                LoadSprite($"{prefix}_run2_fingers.png"),
                LoadSprite($"{prefix}_run3_fingers.png")
            };
            anim.attackFingerSprite = LoadSprite($"{prefix}_attack_fingers.png");
            anim.attack2FingerSprite = LoadSprite($"{prefix}_attack2_fingers.png");
            anim.hurtFingerSprite = LoadSprite($"{prefix}_hurt_fingers.png");

            anim.idleGrip = ParseGripAnchor(anchorJson, folder, "idle", new Vector2(0.45f, 1.35f));
            anim.runGrips = new[]
            {
                ParseGripAnchor(anchorJson, folder, "run0", anim.idleGrip),
                ParseGripAnchor(anchorJson, folder, "run1", anim.idleGrip),
                ParseGripAnchor(anchorJson, folder, "run2", anim.idleGrip),
                ParseGripAnchor(anchorJson, folder, "run3", anim.idleGrip)
            };
            anim.attackGrip = ParseGripAnchor(anchorJson, folder, "attack", new Vector2(0.95f, 1.42f));
            anim.attack2Grip = ParseGripAnchor(anchorJson, folder, "attack2", anim.attackGrip);
            anim.hurtGrip = ParseGripAnchor(anchorJson, folder, "hurt", anim.idleGrip);

            anim.idleShoulder = ParseAnchorInSection(anchorJson, "shoulders", folder, "idle", new Vector2(0.27f, 1.80f));
            anim.runShoulders = new[]
            {
                ParseAnchorInSection(anchorJson, "shoulders", folder, "run0", anim.idleShoulder),
                ParseAnchorInSection(anchorJson, "shoulders", folder, "run1", anim.idleShoulder),
                ParseAnchorInSection(anchorJson, "shoulders", folder, "run2", anim.idleShoulder),
                ParseAnchorInSection(anchorJson, "shoulders", folder, "run3", anim.idleShoulder)
            };
            anim.attackShoulder = ParseAnchorInSection(anchorJson, "shoulders", folder, "attack", anim.idleShoulder);
            anim.attack2Shoulder = ParseAnchorInSection(anchorJson, "shoulders", folder, "attack2", anim.idleShoulder);
            anim.hurtShoulder = ParseAnchorInSection(anchorJson, "shoulders", folder, "hurt", anim.idleShoulder);
            anim.armHandLocalOffset = ParseArmHandOffset(anchorJson, folder, new Vector2(0.75f, -0.07f));

            anim.visualRoot = visGo.transform;
            anim.bodyRenderer = bodySr;
            anim.fingerOverlayRenderer = fingerSr;
            anim.weaponArmPivot = armPivotGo.transform;
            anim.weaponArmRenderer = armBackSr;
            anim.weaponArmFingersRenderer = armFngSr;
            anim.weaponPivot = wpnPivot.transform;
            anim.weaponRenderer = wpnSr;
            anim.shadowTransform = shadowGo.transform;
            if (id == HeroId.Luo)
            {
                anim.strideBobHeight = 0.06f;
                anim.runForwardLeanDeg = 5.5f;
                anim.strideRateMultiplier = 1.25f;
            }
            else
            {
                anim.strideBobHeight = 0.045f;
                anim.runForwardLeanDeg = 4.0f;
                anim.strideRateMultiplier = 1.32f;
            }
            bodySr.sprite = anim.idleSprite;

            var ctrl = root.AddComponent<HeroController2D>();
            ctrl.heroId = id;
            ctrl.anim = anim;
            ctrl.moveSpeed = speed;

            string outPath = $"{PrefabDir}/{prefabName}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, outPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateEnemyPrefab(string prefabName, EnemyId id, string folder,
            Sprite shadowSpr, Sprite circleSpr, Sprite ringSpr, Sprite nailSpr,
            Sprite hellfireOrbSpr)
        {
            var root = new GameObject(prefabName);
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = root.AddComponent<BoxCollider2D>();
            col.size = id == EnemyId.WuShuruiTieflingBoss ? new Vector2(0.98f, 2.35f) : new Vector2(0.84f, 2.05f);
            col.offset = new Vector2(0f, col.size.y * 0.5f);
            col.isTrigger = true;

            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(root.transform, false);
            var shSr = shadowGo.AddComponent<SpriteRenderer>();
            shSr.sprite = shadowSpr;
            shSr.sortingOrder = SortingOrder.Shadows;

            var visGo = new GameObject("Visual");
            visGo.transform.SetParent(root.transform, false);
            var bodySr = visGo.AddComponent<SpriteRenderer>();
            bodySr.sortingOrder = SortingOrder.Enemies;

            string prefix = $"Assets/_Game/Art/Characters/{folder}/{folder.ToLower()}";
            var anim = root.AddComponent<CharacterAnimator2D>();
            anim.idleSprite = LoadSprite($"{prefix}_idle.png");
            anim.idleFrames = Idle2(prefix);
            anim.runFrames = Run8(prefix);
            anim.attack1Frames = AtkFrames(prefix, 1);
            anim.attack2Frames = AtkFrames(prefix, 2);
            anim.hurtFrames = Hurt4(prefix);
            anim.attackSprite = LoadSprite($"{prefix}_attack.png");
            anim.attack2Sprite = LoadSprite($"{prefix}_attack2.png");
            anim.hurtSprite = LoadSprite($"{prefix}_hurt.png");
            if (id == EnemyId.Guard)
            {
                string brokenPrefix = "Assets/_Game/Art/Characters/GuardBroken/guardbroken";
                Sprite brkIdle = LoadSprite($"{brokenPrefix}_idle.png");
                if (brkIdle != null)
                {
                    anim.altIdleSprite = brkIdle;
                    anim.altIdleFrames = Idle2(brokenPrefix);
                    anim.altRunFrames = Run8(brokenPrefix);
                    anim.altAttack1Frames = AtkFrames(brokenPrefix, 1);
                    anim.altAttack2Frames = AtkFrames(brokenPrefix, 2);
                    anim.altHurtFrames = Hurt4(brokenPrefix);
                    anim.altAttackSprite = LoadSprite($"{brokenPrefix}_attack.png");
                    anim.altAttack2Sprite = LoadSprite($"{brokenPrefix}_attack2.png");
                    anim.altHurtSprite = LoadSprite($"{brokenPrefix}_hurt.png");
                }
            }
            anim.visualRoot = visGo.transform;
            anim.bodyRenderer = bodySr;
            anim.shadowTransform = shadowGo.transform;
            switch (id)
            {
                case EnemyId.Guard:
                    anim.strideBobHeight = 0.03f;
                    anim.runForwardLeanDeg = 2.0f;
                    anim.strideRateMultiplier = 1.20f;
                    break;
                case EnemyId.WuShuruiTieflingBoss:
                    anim.strideBobHeight = 0.035f;
                    anim.runForwardLeanDeg = 3.0f;
                    anim.strideRateMultiplier = 1.22f;
                    break;
            }
            bodySr.sprite = anim.idleSprite;

            var actor = root.AddComponent<EnemyActor2D>();
            actor.enemyId = id;
            actor.anim = anim;
            actor.circleSprite = circleSpr;
            actor.ringSprite = ringSpr;
            actor.nailStuckSprite = nailSpr;
            actor.attackAlertSprite = LoadSprite("Assets/_Game/Art/UI/badge_attack_alert.png");
            actor.stunStarsSprite = LoadSprite("Assets/_Game/Art/UI/badge_stun_stars.png");
            actor.bleedDropSprite = LoadSprite("Assets/_Game/Art/UI/badge_bleed_drop.png");
            actor.windDebuffSprite = LoadSprite("Assets/_Game/Art/UI/badge_wind_debuff.png");
            actor.hellfireOrbSprite = hellfireOrbSpr;

            string outPath = $"{PrefabDir}/{prefabName}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, outPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static StreetHazard2D CreateStreetHazard(string name, StreetHazardKind kind, Sprite mainSpr,
            Sprite secondarySpr, Sprite ringSpr, Vector3 pos, float scale, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = mainSpr;
            sr.sortingOrder = SortingOrder.StageProps + 2;

            var haz = go.AddComponent<StreetHazard2D>();
            haz.kind = kind;
            haz.mainRenderer = sr;
            haz.secondaryEffectSprite = secondarySpr;
            haz.ringSprite = ringSpr;
            return haz;
        }

        private static Transform BuildTiledBackgroundStrip(string name, string spritePath, int order,
            int count, float tileWidthUnits, float worldY, Transform parent, bool zoneTint = false, int startIndex = 0)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            Sprite spr = LoadSprite(spritePath);
            for (int k = 0; k < count; k++)
            {
                int i = startIndex + k;
                float worldX = i * tileWidthUnits + tileWidthUnits * 0.5f;
                var tile = new GameObject($"Tile_{k}");
                tile.transform.SetParent(root, false);
                tile.transform.localPosition = new Vector3(worldX, worldY, 0f);
                var sr = tile.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.sortingOrder = order;
                // V11 3-Zone atmospheric color grading until bespoke AI backdrops are generated post-quota!
                if (zoneTint)
                {
                    if (worldX < 74f) sr.color = new Color(1.0f, 0.94f, 0.86f, 1f);        // Zone 1-1: Warm Dusk
                    else if (worldX < 148f) sr.color = new Color(0.76f, 0.84f, 1.0f, 1f);  // Zone 1-2: Neon Night Market
                    else sr.color = new Color(0.94f, 0.72f, 0.78f, 1f);                    // Zone 1-3: Crimson Boss Plaza
                }
            }
            return root;
        }

        private static void BuildPhysicsStage(Transform parent)
        {
            // V11 2.5D XY Belt-Scroller: NO rigid sidewalk floor collider or floating awning platforms!
            // Keep actors smoothly grounded on StreetBounds [LaneMinY..LaneMaxY].
        }

        private static WeaponPickup2D CreateWeaponPickup(string name, WeaponId id, Sprite iconSpr,
            Vector3 pos, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;


            var iconGo = new GameObject("WeaponIcon");
            iconGo.transform.SetParent(go.transform, false);
            iconGo.transform.localScale = Vector3.one * 0.68f;
            var iconSr = iconGo.AddComponent<SpriteRenderer>();
            iconSr.sprite = iconSpr;
            iconSr.sortingOrder = SortingOrder.Pickups;

            var pickup = go.AddComponent<WeaponPickup2D>();
            pickup.weaponId = id;
            pickup.iconTransform = iconGo.transform;
            return pickup;
        }

        private static HegangVillageGate2D CreateCompoundGate(string name, Sprite retractSpr, Sprite barrierArmSpr, Sprite barrierBoxSpr,
            Vector3 pos, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var retractGo = new GameObject("RetractableGatePivot");
            retractGo.transform.SetParent(go.transform, false);
            retractGo.transform.localPosition = Vector3.zero;
            retractGo.transform.localScale = new Vector3(0.74f, 0.85f, 1f);
            var rSr = retractGo.AddComponent<SpriteRenderer>();
            rSr.sprite = retractSpr;
            rSr.sortingOrder = SortingOrder.StageProps + 4;

            var boxGo = new GameObject("BarrierBox");
            boxGo.transform.SetParent(go.transform, false);
            boxGo.transform.localPosition = new Vector3(-0.08f, -0.02f, 0f);
            boxGo.transform.localScale = Vector3.one * 0.68f;
            var boxSr = boxGo.AddComponent<SpriteRenderer>();
            boxSr.sprite = barrierBoxSpr;
            boxSr.sortingOrder = SortingOrder.StageProps + 5;

            var armGo = new GameObject("BarrierArmPivot");
            armGo.transform.SetParent(go.transform, false);
            armGo.transform.localPosition = new Vector3(-0.08f, 0.72f, 0f);
            armGo.transform.localScale = new Vector3(0.88f, 0.90f, 1f);
            var armSr = armGo.AddComponent<SpriteRenderer>();
            armSr.sprite = barrierArmSpr;
            armSr.sortingOrder = SortingOrder.StageProps + 6;


            var gate = go.AddComponent<HegangVillageGate2D>();
            gate.gateRenderer = rSr;
            gate.retractableGatePivot = retractGo.transform;
            gate.barrierArmPivot = armGo.transform;
            return gate;
        }

        private static BreakableProp2D CreateBreakableCrate(string name, Sprite crateSpr, Vector3 pos, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.56f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = crateSpr;
            sr.sortingOrder = SortingOrder.StageProps + 1;
            return go.AddComponent<BreakableProp2D>();
        }

        private static void WireAudioClips(AudioDirector audio)
        {
            audio.bgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Music/bgm_combat_bell_loop.ogg");
            audio.musicTitleStory = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/MusicV31/bgm_title_story.ogg");
            audio.musicExplore = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/MusicV31/bgm_explore_dusk.ogg");
            audio.musicCombat = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/MusicV31/bgm_combat_rock.ogg");
            audio.musicBoss = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/MusicV31/bgm_boss_wushurui.ogg");
            audio.musicVictory = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/MusicV31/bgm_victory_fanfare.ogg");
            audio.ambientClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/amb_street_dusk_loop.wav");

            // Voice acting: every clip under Audio/Voice is keyed by file name
            // (loc key for story lines, voice_* key for battle shouts).
            var voiceList = new List<VoiceEntry>();
            if (Directory.Exists("Assets/_Game/Audio/Voice"))
            {
                string[] voiceFiles = Directory.GetFiles("Assets/_Game/Audio/Voice", "*.mp3");
                Array.Sort(voiceFiles, StringComparer.Ordinal);
                foreach (string rawPath in voiceFiles)
                {
                    string path = rawPath.Replace('\\', '/');
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip != null)
                        voiceList.Add(new VoiceEntry { key = Path.GetFileNameWithoutExtension(path), clip = clip });
                }
            }
            audio.voiceEntries = voiceList.ToArray();

            Debug.Log($"[Chapter1ProjectBuilder] V32 Audio wired: music={(audio.musicTitleStory != null ? 1 : 0) + (audio.musicExplore != null ? 1 : 0) + (audio.musicCombat != null ? 1 : 0) + (audio.musicBoss != null ? 1 : 0) + (audio.musicVictory != null ? 1 : 0)}/5, voices={voiceList.Count}");

            SfxEntry MakeEntry(SfxId id, float vol, params string[] relPaths)
            {
                var clips = new List<AudioClip>();
                foreach (string rp in relPaths)
                {
                    var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/" + rp);
                    if (c != null) clips.Add(c);
                }
                return new SfxEntry { id = id, volume = vol, clips = clips.ToArray() };
            }

            audio.sfxEntries = new[]
            {
                MakeEntry(SfxId.UiConfirm, 0.75f, "SfxEleven/sfx_ui_confirm.mp3"),
                MakeEntry(SfxId.UiCancel, 0.75f, "sfx_ui_cancel_01.wav", "sfx_ui_cancel_02.wav"),
                MakeEntry(SfxId.SwingLight, 0.80f, "CombatV32/sfx_swing_light_01.ogg", "CombatV32/sfx_swing_light_02.ogg", "CombatV32/sfx_swing_light_03.ogg"),
                MakeEntry(SfxId.SwingHeavy, 0.90f, "CombatV32/sfx_swing_heavy_01.ogg", "CombatV32/sfx_swing_heavy_02.ogg", "CombatV32/sfx_swing_heavy_03.ogg"),
                MakeEntry(SfxId.BladeSlash, 0.88f, "SfxEleven/sfx_sword_slash.mp3"),
                MakeEntry(SfxId.WindCast, 0.86f, "SfxEleven/sfx_wind_gust.mp3"),
                MakeEntry(SfxId.FistPunch, 0.92f, "CombatV32/sfx_fist_punch_01.ogg", "CombatV32/sfx_fist_punch_02.ogg", "CombatV32/sfx_fist_punch_03.ogg"),
                MakeEntry(SfxId.HitFleshLight, 0.88f, "CombatV32/sfx_hit_light_01.ogg", "CombatV32/sfx_hit_light_02.ogg", "CombatV32/sfx_hit_light_03.ogg"),
                MakeEntry(SfxId.HitFleshHeavy, 0.96f, "CombatV32/sfx_hit_heavy_01.ogg", "CombatV32/sfx_hit_heavy_02.ogg", "CombatV32/sfx_hit_heavy_03.ogg"),
                MakeEntry(SfxId.HitShield, 0.90f, "SfxEleven/sfx_shield_hit.mp3"),
                MakeEntry(SfxId.ShieldBreak, 1.00f, "SfxEleven/sfx_shield_break.mp3"),
                MakeEntry(SfxId.ParryClang, 0.98f, "CombatV32/sfx_shield_hit_01.ogg", "CombatV32/sfx_shield_break_01.ogg"),
                MakeEntry(SfxId.SwapWhoosh, 0.86f, "SfxEleven/sfx_switch.mp3"),
                MakeEntry(SfxId.Jump, 0.75f, "sfx_jump_01.wav", "sfx_jump_02.wav"),
                MakeEntry(SfxId.Land, 0.68f, "CombatV32/sfx_land_01.ogg", "CombatV32/sfx_land_02.ogg"),
                MakeEntry(SfxId.Dash, 0.95f, "SfxEleven/sfx_dodge.mp3"),
                MakeEntry(SfxId.PotionDrink, 0.92f, "CombatV32/sfx_potion_heal_01.ogg", "CombatV32/sfx_potion_heal_02.ogg"),
                MakeEntry(SfxId.HeroHurt, 0.92f, "CombatV32/sfx_hero_hurt_01.ogg", "CombatV32/sfx_hero_hurt_02.ogg"),
                MakeEntry(SfxId.EnemyDown, 0.90f, "SfxEleven/sfx_enemy_down.mp3"),
                MakeEntry(SfxId.WeaponUnlock, 0.95f, "sfx_weapon_unlock_01.wav"),
                MakeEntry(SfxId.CheckpointBell, 0.95f, "sfx_bell_shatter_wake_01.wav"),
                MakeEntry(SfxId.NailFire, 0.80f, "Weapons/sfx_nailgun_fire_01.wav", "Weapons/sfx_nailgun_fire_02.wav"),
                MakeEntry(SfxId.NailPin, 0.85f, "Weapons/sfx_nailgun_pin_01.wav"),
                MakeEntry(SfxId.CrateBreak, 0.85f, "BreakablesCollectibles/sfx_break_cardboard_break_01.wav"),
                MakeEntry(SfxId.WrenchHit, 0.92f, "Weapons/sfx_pipe_hit_01.wav", "Weapons/sfx_pipe_hit_02.wav", "Weapons/sfx_pipe_hit_03.wav"),
                MakeEntry(SfxId.HammerHit, 1.15f, "SfxEleven/sfx_hammer_hit.mp3"),
                MakeEntry(SfxId.PistolFire, 0.88f, "Weapons/sfx_pistol_fire_01.wav", "Weapons/sfx_pistol_fire_02.wav"),
                MakeEntry(SfxId.DoorLocked, 0.92f, "Door/sfx_door_locked_rattle_01.wav", "Door/sfx_door_locked_rattle_02.wav"),
                MakeEntry(SfxId.DoorOpen, 0.96f, "Door/sfx_door_creak_open_01.wav", "Door/sfx_door_open_bump_01.wav"),
                MakeEntry(SfxId.GuardRage, 0.95f, "Telegraph/sfx_guard_rage_start_01.wav", "Telegraph/sfx_guard_rage_start_02.wav"),
                // Ailisi: ElevenLabs SFX pack (loudness-normalized, see preview7-sfx report)
                MakeEntry(SfxId.HammerCharge, 0.85f, "SfxEleven/sfx_hammer_charge.mp3"),
                MakeEntry(SfxId.HammerFullRelease, 1.00f, "SfxEleven/sfx_hammer_full_release.mp3"),
                MakeEntry(SfxId.SwordHit, 0.90f, "SfxEleven/sfx_sword_hit.mp3"),
                MakeEntry(SfxId.ShurikenThrow, 0.88f, "SfxEleven/sfx_shuriken_throw.mp3"),
                MakeEntry(SfxId.UiClick, 0.90f, "SfxEleven/sfx_ui_click.mp3"),
                MakeEntry(SfxId.UiOpen, 0.65f, "SfxEleven/sfx_ui_open.mp3"),
                MakeEntry(SfxId.DialogueNext, 0.55f, "SfxEleven/sfx_dialogue_next.mp3"),
                MakeEntry(SfxId.Pickup, 0.80f, "SfxEleven/sfx_pickup.mp3"),
                MakeEntry(SfxId.Coin, 0.85f, "SfxEleven/sfx_coin.mp3"),
                MakeEntry(SfxId.Footstep, 0.90f, "SfxEleven/sfx_footstep_street.mp3"),
                // Ailisi: enemy SFX pack (5 clips generated; rest intentionally skipped by user)
                MakeEntry(SfxId.GuardAttack, 0.88f, "SfxEleven/sfx_guard_attack.mp3"),
                MakeEntry(SfxId.ShieldBlock, 0.90f, "SfxEleven/sfx_shield_block.mp3"),
                MakeEntry(SfxId.EnemyAlert, 0.80f, "SfxEleven/sfx_enemy_alert.mp3")
            };
        }
    }
}
