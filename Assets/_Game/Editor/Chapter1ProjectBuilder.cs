using System;
using System.Collections.Generic;
using System.IO;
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
        private const string PrefabDir = "Assets/_Game/Prefabs";
        private const float FloorY = -3.25f;

        private static readonly Dictionary<string, Vector2> WeaponPivots = new Dictionary<string, Vector2>
        {
            ["wpn_hammer.png"] = new Vector2(0.2995f, 0.5039f),
            ["wpn_wrench.png"] = new Vector2(0.2634f, 0.5072f),
            ["wpn_pistol.png"] = new Vector2(0.2673f, 0.4172f)
        };

        [MenuItem("LuoXiang2/1. Import Art & Rebuild Chapter 1 Scene")]
        public static void BuildSceneAndPrefabs()
        {
            ConfigurePlayerSettings();
            ImportAllArtSprites();

            string anchorJsonPath = "Assets/_Game/Art/Characters/hand_anchors.json";
            string anchorJson = File.Exists(anchorJsonPath) ? File.ReadAllText(anchorJsonPath) : "";

            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory("Assets/_Game/Scenes");

            Sprite shadowSpr = LoadSprite("Assets/_Game/Art/UI/contact_shadow.png");
            Sprite circleSpr = LoadSprite("Assets/_Game/Art/UI/ui_circle.png");
            Sprite ringSpr = LoadSprite("Assets/_Game/Art/UI/ui_ring.png");
            Sprite slashSpr = LoadSprite("Assets/_Game/Art/UI/vfx_slash_arc.png");
            Sprite mealBoxSpr = LoadSprite("Assets/_Game/Art/Weapons/proj_mealbox.png");
            Sprite nailSpr = LoadSprite("Assets/_Game/Art/Weapons/proj_nail.png");
            Sprite hellfireOrbSpr = LoadSprite("Assets/_Game/Art/Weapons/proj_hellfire_orb.png");
            Sprite bellIntactSpr = LoadSprite("Assets/_Game/Art/Props/icon_bell_intact.png");
            Sprite bellShatterSpr = LoadSprite("Assets/_Game/Art/Props/vfx_bell_shatter.png");
            Sprite parryGlintSpr = LoadSprite("Assets/_Game/Art/UI/vfx_parry_glint.png");

            // 1. Save 4-phase stride Enemy + Tiefling Mini-Boss Wu Shurui Prefabs
            GameObject dancerPrefab = CreateEnemyPrefab("Enemy_Dancer", EnemyId.Dancer, "Dancer", shadowSpr, circleSpr, ringSpr, mealBoxSpr, nailSpr, bellIntactSpr, bellShatterSpr, parryGlintSpr, null);
            GameObject guardPrefab = CreateEnemyPrefab("Enemy_Guard", EnemyId.Guard, "Guard", shadowSpr, circleSpr, ringSpr, mealBoxSpr, nailSpr, bellIntactSpr, bellShatterSpr, parryGlintSpr, null);
            GameObject deliveryPrefab = CreateEnemyPrefab("Enemy_Delivery", EnemyId.Delivery, "Delivery", shadowSpr, circleSpr, ringSpr, mealBoxSpr, nailSpr, bellIntactSpr, bellShatterSpr, parryGlintSpr, null);
            GameObject wuShuruiPrefab = CreateEnemyPrefab("Boss_WuShurui", EnemyId.WuShuruiTieflingBoss, "WuShurui", shadowSpr, circleSpr, ringSpr, mealBoxSpr, nailSpr, bellIntactSpr, bellShatterSpr, parryGlintSpr, hellfireOrbSpr);

            // 2. Save 8-frame Hero Prefabs with exact per-frame palm anchors & Finger-Over-Handle overlays!
            GameObject luoPrefab = CreateHeroPrefab("Hero_LuoXiang", HeroId.Luo, "Luo", 5.6f, 13.0f, shadowSpr, anchorJson);
            GameObject xiaPrefab = CreateHeroPrefab("Hero_XiaWeisong", HeroId.Xia, "Xia", 6.8f, 13.8f, shadowSpr, anchorJson);

            // 3. Author Chapter 1 Scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var systemsGo = new GameObject("GameSystems");
            systemsGo.AddComponent<InputIntentSource>();

            var feel = systemsGo.AddComponent<GameFeelDirector>();
            feel.circleSprite = circleSpr;
            feel.ringSprite = ringSpr;
            feel.slashSprite = slashSpr;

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
            camRig.minWorldX = 0f;
            camRig.maxWorldX = 160.0f;
            camRig.fixedCameraY = 0f;
            camRig.baseOrthoSize = 5.4f;

            var envRoot = new GameObject("Environment_2DParallax");
            var skyLayer = BuildTiledBackgroundStrip("SkyFar_Layer", "Assets/_Game/Art/Backgrounds/bg_sky_far.png",
                SortingOrder.SkyFar, 5, 38.4f, 0.35f, envRoot.transform);
            var streetLayer = BuildTiledBackgroundStrip("StreetMain_Layer", "Assets/_Game/Art/Backgrounds/bg_street_main.png",
                SortingOrder.StreetMain, 5, 38.4f, 0f, envRoot.transform);
            var fgPolesLayer = BuildTiledBackgroundStrip("ForegroundPoles_Layer", "Assets/_Game/Art/Backgrounds/fg_lamp_pole.png",
                SortingOrder.CombatVfx + 10, 6, 32.0f, 0f, envRoot.transform);

            camRig.layers = new[]
            {
                new ParallaxCameraRig2D.ParallaxLayer { layerRoot = skyLayer, parallaxFactor = 0.62f, baseX = 0f },
                new ParallaxCameraRig2D.ParallaxLayer { layerRoot = streetLayer, parallaxFactor = 0.0f, baseX = 0f },
                new ParallaxCameraRig2D.ParallaxLayer { layerRoot = fgPolesLayer, parallaxFactor = -0.15f, baseX = 8.0f }
            };

            BuildPhysicsStage(envRoot.transform);

            var luoInst = (GameObject)PrefabUtility.InstantiatePrefab(luoPrefab);
            luoInst.transform.position = new Vector3(3.0f, FloorY, 0f);
            var xiaInst = (GameObject)PrefabUtility.InstantiatePrefab(xiaPrefab);
            xiaInst.transform.position = new Vector3(3.0f, FloorY, 0f);
            xiaInst.SetActive(false);

            var party = systemsGo.AddComponent<HeroPartyDirector>();
            party.luoHero = luoInst.GetComponent<HeroController2D>();
            party.xiaHero = xiaInst.GetComponent<HeroController2D>();
            party.hammerSprite = LoadSprite("Assets/_Game/Art/Weapons/wpn_hammer.png");
            party.wrenchSprite = LoadSprite("Assets/_Game/Art/Weapons/wpn_wrench.png");
            party.pistolSprite = LoadSprite("Assets/_Game/Art/Weapons/wpn_pistol.png");
            party.nailProjSprite = nailSpr;
            party.runeBoltSprite = LoadSprite("Assets/_Game/Art/Weapons/proj_rune_bolt.png");

            var interactablesRoot = new GameObject("StageInteractables").transform;
            var pickupWrench = CreateWeaponPickup("Pickup_PipeWrench", WeaponId.Wrench, party.wrenchSprite, circleSpr,
                new Vector3(7.5f, FloorY + 0.68f, 0f), interactablesRoot);
            var pickupHammer = CreateWeaponPickup("Pickup_OctagonHammer", WeaponId.Hammer, party.hammerSprite, circleSpr,
                new Vector3(60.5f, -0.45f + 0.72f, 0f), interactablesRoot);
            var pickupPistol = CreateWeaponPickup("Pickup_NailPistol", WeaponId.NailPistol, party.pistolSprite, circleSpr,
                new Vector3(84.5f, FloorY + 0.68f, 0f), interactablesRoot);

            var bellSpr = LoadSprite("Assets/_Game/Art/Props/prop_bell_shrine.png");
            var bellCp1 = CreateCheckpointShrine("BellShrine_Checkpoint1", 1, bellSpr, circleSpr,
                new Vector3(50.0f, FloorY, 0f), interactablesRoot);
            var bellCp2 = CreateCheckpointShrine("BellShrine_Checkpoint2", 2, bellSpr, circleSpr,
                new Vector3(104.0f, FloorY, 0f), interactablesRoot);
            var bellCp3 = CreateCheckpointShrine("BellShrine_Checkpoint3", 3, bellSpr, circleSpr,
                new Vector3(132.0f, FloorY, 0f), interactablesRoot);

            var crateSpr = LoadSprite("Assets/_Game/Art/Props/prop_crate.png");
            var crates = new[]
            {
                CreateBreakableCrate("Crate_01", crateSpr, new Vector3(16.5f, FloorY, 0f), interactablesRoot),
                CreateBreakableCrate("Crate_02", crateSpr, new Vector3(36.0f, FloorY, 0f), interactablesRoot),
                CreateBreakableCrate("Crate_03", crateSpr, new Vector3(56.0f, FloorY, 0f), interactablesRoot),
                CreateBreakableCrate("Crate_04", crateSpr, new Vector3(74.0f, FloorY, 0f), interactablesRoot),
                CreateBreakableCrate("Crate_05", crateSpr, new Vector3(96.0f, FloorY, 0f), interactablesRoot),
                CreateBreakableCrate("Crate_06", crateSpr, new Vector3(116.0f, FloorY, 0f), interactablesRoot),
                CreateBreakableCrate("Crate_07", crateSpr, new Vector3(134.0f, FloorY, 0f), interactablesRoot),
                CreateBreakableCrate("Crate_08", crateSpr, new Vector3(140.0f, FloorY, 0f), interactablesRoot)
            };

            // Interactive Street Hazards (keep Boss Arena x >= 140 clear of parked scooters!)
            Sprite hydrantSpr = LoadSprite("Assets/_Game/Art/Props/hazard_hydrant.png");
            Sprite geyserSpr = LoadSprite("Assets/_Game/Art/Props/vfx_water_geyser.png");
            Sprite powerboxSpr = LoadSprite("Assets/_Game/Art/Props/hazard_powerbox.png");
            Sprite scooterSpr = LoadSprite("Assets/_Game/Art/Props/hazard_scooter.png");

            var hazards = new[]
            {
                CreateStreetHazard("Hazard_FireHydrant_1", StreetHazardKind.FireHydrant, hydrantSpr, geyserSpr, ringSpr, new Vector3(14.0f, FloorY, 0f), 0.56f, interactablesRoot),
                CreateStreetHazard("Hazard_ParkedScooter_1", StreetHazardKind.ParkedScooter, scooterSpr, null, ringSpr, new Vector3(28.5f, FloorY, 0f), 0.72f, interactablesRoot),
                CreateStreetHazard("Hazard_PowerBox_1", StreetHazardKind.ElectricPowerBox, powerboxSpr, null, ringSpr, new Vector3(44.0f, FloorY, 0f), 0.65f, interactablesRoot),
                CreateStreetHazard("Hazard_FireHydrant_2", StreetHazardKind.FireHydrant, hydrantSpr, geyserSpr, ringSpr, new Vector3(64.5f, FloorY, 0f), 0.56f, interactablesRoot),
                CreateStreetHazard("Hazard_PowerBox_2", StreetHazardKind.ElectricPowerBox, powerboxSpr, null, ringSpr, new Vector3(79.5f, FloorY, 0f), 0.65f, interactablesRoot),
                CreateStreetHazard("Hazard_ParkedScooter_2", StreetHazardKind.ParkedScooter, scooterSpr, null, ringSpr, new Vector3(88.0f, FloorY, 0f), 0.72f, interactablesRoot),
                CreateStreetHazard("Hazard_FireHydrant_3", StreetHazardKind.FireHydrant, hydrantSpr, geyserSpr, ringSpr, new Vector3(98.5f, FloorY, 0f), 0.56f, interactablesRoot),
                CreateStreetHazard("Hazard_PowerBox_3", StreetHazardKind.ElectricPowerBox, powerboxSpr, null, ringSpr, new Vector3(118.0f, FloorY, 0f), 0.65f, interactablesRoot),
                CreateStreetHazard("Hazard_ParkedScooter_3", StreetHazardKind.ParkedScooter, scooterSpr, null, ringSpr, new Vector3(126.5f, FloorY, 0f), 0.72f, interactablesRoot),
                CreateStreetHazard("Hazard_FireHydrant_4", StreetHazardKind.FireHydrant, hydrantSpr, geyserSpr, ringSpr, new Vector3(139.0f, FloorY, 0f), 0.56f, interactablesRoot)
            };

            var stage = systemsGo.AddComponent<Chapter1StageDirector>();
            stage.cameraRig = camRig;
            stage.fullStageMinX = 0f;
            stage.fullStageMaxX = 160.0f;
            stage.streetFloorY = FloorY;
            stage.enemyPrefabs = new[] { dancerPrefab, guardPrefab, deliveryPrefab, wuShuruiPrefab };
            stage.weaponPickups = new[] { pickupWrench, pickupHammer, pickupPistol };
            stage.checkpoints = new[] { bellCp1, bellCp2, bellCp3 };
            stage.breakables = crates;
            stage.streetHazards = hazards;
            stage.bossTriggerX = 145.0f;
            stage.bossSpawnX = 152.0f;
            stage.waveZones = new[]
            {
                new WaveZoneSpec
                {
                    subStage = 1, triggerX = 6f, lockMinX = 0f, lockMaxX = 22f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer, worldX = 11.5f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,  worldX = 15.5f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer, worldX = 18.5f, subStage = 1 }
                    }
                },
                new WaveZoneSpec
                {
                    subStage = 1, triggerX = 26f, lockMinX = 18f, lockMaxX = 40f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer, worldX = 29.5f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,  worldX = 32.5f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer, worldX = 35.5f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,  worldX = 37.5f, subStage = 1 }
                    }
                },
                new WaveZoneSpec
                {
                    subStage = 1, triggerX = 42f, lockMinX = 32f, lockMaxX = 54f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 44.5f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 47.5f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer,   worldX = 49.5f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 51.0f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer,   worldX = 52.0f, subStage = 1 }
                    }
                },
                new WaveZoneSpec
                {
                    subStage = 2, triggerX = 58f, lockMinX = 50f, lockMaxX = 74f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,  worldX = 63.0f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer, worldX = 66.0f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,  worldX = 68.5f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer, worldX = 71.0f, subStage = 2 }
                    }
                },
                new WaveZoneSpec
                {
                    subStage = 2, triggerX = 78f, lockMinX = 70f, lockMaxX = 94f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 82.5f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 85.0f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer,   worldX = 87.5f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 90.0f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 91.5f, subStage = 2 }
                    }
                },
                new WaveZoneSpec
                {
                    subStage = 2, triggerX = 94f, lockMinX = 86f, lockMaxX = 108f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 98.0f,  subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 100.5f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer,   worldX = 102.5f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 104.0f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 105.5f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 106.5f, subStage = 2 }
                    }
                },
                new WaveZoneSpec
                {
                    subStage = 3, triggerX = 114f, lockMinX = 106f, lockMaxX = 130f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 118.5f, subStage = 3 },
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 121.0f, subStage = 3 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer,   worldX = 123.5f, subStage = 3 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 125.5f, subStage = 3 },
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 127.5f, subStage = 3 }
                    }
                },
                new WaveZoneSpec
                {
                    subStage = 3, triggerX = 132f, lockMinX = 124f, lockMaxX = 148f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 136.5f, subStage = 3 },
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 139.5f, subStage = 3 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 142.0f, subStage = 3 },
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 144.5f, subStage = 3 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 146.0f, subStage = 3 }
                    }
                }
            };
            stage.spawnTable = new EnemySpawnPoint[0];

            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/Fonts/SmileySans-Oblique.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            BuildAdaptiveCanvasUi(systemsGo, font, circleSpr, ringSpr, party);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Chapter1ProjectBuilder] V5 Scene & Prefabs built cleanly: " + ScenePath);
        }

        [MenuItem("LuoXiang2/2. Build Windows Dev Player (With Verifier)")]
        public static void BuildWindowsDev()
        {
            BuildSceneAndPrefabs();
            BuildWindowsInternal("Build/WindowsDev/LuoXiang2Dev.exe", BuildOptions.Development);
        }

        [MenuItem("LuoXiang2/3. Build Windows Release Player (Clean Playable)")]
        public static void BuildWindowsRelease()
        {
            BuildSceneAndPrefabs();
            BuildWindowsInternal("Build/Windows/LuoXiang2.exe", BuildOptions.None);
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
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build/Android/LuoXiang2.apk"));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = fullPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });

            Debug.Log($"[Chapter1ProjectBuilder] Build Android APK -> {report.summary.result} (errors={report.summary.totalErrors})");
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        private static void BuildWindowsInternal(string relExePath, BuildOptions opts)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", relExePath));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = fullPath,
                target = BuildTarget.StandaloneWindows64,
                options = opts
            });

            Debug.Log($"[Chapter1ProjectBuilder] Build {relExePath} -> {report.summary.result} (errors={report.summary.totalErrors})");
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "LuoXiangStudio";
            PlayerSettings.productName = "Luo Xiang & Xia Weisong 2";
            PlayerSettings.bundleVersion = "5.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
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
                bool isBottomProp = path.Contains("prop_bell_shrine") || path.Contains("prop_crate")
                                    || path.Contains("hazard_hydrant") || path.Contains("vfx_water_geyser")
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
                    pivot = new Vector2(238f / 512f, 16f / 512f);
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
                imp.SetTextureSettings(settings);

                imp.textureType = TextureImporterType.Sprite;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = 4096;
                imp.SaveAndReimport();
            }
            AssetDatabase.Refresh();
        }

        private static Sprite LoadSprite(string path) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(path);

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

        private static GameObject CreateHeroPrefab(string prefabName, HeroId id, string folder,
            float speed, float jumpVel, Sprite shadowSpr, string anchorJson)
        {
            var root = new GameObject(prefabName);
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.1f;
            rb.freezeRotation = true;

            var col = root.AddComponent<BoxCollider2D>();
            col.size = id == HeroId.Xia ? new Vector2(0.76f, 1.78f) : new Vector2(0.84f, 2.08f);
            col.offset = new Vector2(0f, col.size.y * 0.5f);

            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(root.transform, false);
            var shSr = shadowGo.AddComponent<SpriteRenderer>();
            shSr.sprite = shadowSpr;
            shSr.sortingOrder = SortingOrder.Shadows;

            var visGo = new GameObject("Visual");
            visGo.transform.SetParent(root.transform, false);
            // Xia's lean compact dwarf stature is already baked cleanly at 79% pixel height on the 512 canvas!
            visGo.transform.localScale = Vector3.one;

            var bodySr = visGo.AddComponent<SpriteRenderer>();
            bodySr.sortingOrder = SortingOrder.ActiveHero;

            var wpnPivot = new GameObject("WeaponSocket");
            wpnPivot.transform.SetParent(visGo.transform, false);
            var wpnSr = wpnPivot.AddComponent<SpriteRenderer>();
            wpnSr.sortingOrder = SortingOrder.HeldWeapon;

            // Finger-Over-Handle overlay sits directly on Visual at identical pivot/scale, rendering ABOVE weapon!
            var fingerGo = new GameObject("FingerGripOverlay");
            fingerGo.transform.SetParent(visGo.transform, false);
            var fingerSr = fingerGo.AddComponent<SpriteRenderer>();
            fingerSr.sortingOrder = SortingOrder.HeroFingerOverlay;

            string prefix = $"Assets/_Game/Art/Characters/{folder}/{folder.ToLower()}";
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

            if (id == HeroId.Luo)
            {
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

            anim.visualRoot = visGo.transform;
            anim.bodyRenderer = bodySr;
            anim.fingerOverlayRenderer = fingerSr;
            anim.weaponPivot = wpnPivot.transform;
            anim.weaponRenderer = wpnSr;
            anim.shadowTransform = shadowGo.transform;
            bodySr.sprite = anim.idleSprite;

            var ctrl = root.AddComponent<HeroController2D>();
            ctrl.heroId = id;
            ctrl.anim = anim;
            ctrl.moveSpeed = speed;
            ctrl.jumpVelocity = jumpVel;

            string outPath = $"{PrefabDir}/{prefabName}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, outPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateEnemyPrefab(string prefabName, EnemyId id, string folder,
            Sprite shadowSpr, Sprite circleSpr, Sprite ringSpr, Sprite mealBoxSpr, Sprite nailSpr,
            Sprite bellIntactSpr, Sprite bellShatterSpr, Sprite parryGlintSpr, Sprite hellfireOrbSpr)
        {
            var root = new GameObject(prefabName);
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.0f;
            rb.freezeRotation = true;

            var col = root.AddComponent<BoxCollider2D>();
            col.size = id == EnemyId.WuShuruiTieflingBoss ? new Vector2(0.98f, 2.35f) : new Vector2(0.84f, 2.05f);
            col.offset = new Vector2(0f, col.size.y * 0.5f);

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
            anim.visualRoot = visGo.transform;
            anim.bodyRenderer = bodySr;
            anim.shadowTransform = shadowGo.transform;
            bodySr.sprite = anim.idleSprite;

            var actor = root.AddComponent<EnemyActor2D>();
            actor.enemyId = id;
            actor.anim = anim;
            actor.circleSprite = circleSpr;
            actor.ringSprite = ringSpr;
            actor.mealBoxSprite = mealBoxSpr;
            actor.nailStuckSprite = nailSpr;
            actor.bellIntactSprite = bellIntactSpr;
            actor.bellShatterSprite = bellShatterSpr;
            actor.parryGlintSprite = parryGlintSpr;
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
            int count, float tileWidthUnits, float worldY, Transform parent)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            Sprite spr = LoadSprite(spritePath);
            for (int i = 0; i < count; i++)
            {
                var tile = new GameObject($"Tile_{i}");
                tile.transform.SetParent(root, false);
                tile.transform.localPosition = new Vector3((i - 0.5f) * tileWidthUnits + 19.2f, worldY, 0f);
                var sr = tile.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.sortingOrder = order;
            }
            return root;
        }

        private static void BuildPhysicsStage(Transform parent)
        {
            var floorGo = new GameObject("Sidewalk_GroundCollider");
            floorGo.transform.SetParent(parent, false);
            floorGo.transform.position = new Vector3(80f, FloorY - 1.0f, 0f);
            var floorCol = floorGo.AddComponent<BoxCollider2D>();
            floorCol.size = new Vector2(180f, 2.0f);

            Sprite awningSpr = LoadSprite("Assets/_Game/Art/Props/prop_awning_platform.png");
            Vector2[] platformPositions =
            {
                new Vector2(12.5f, -1.05f),
                new Vector2(24.5f, -0.45f),
                new Vector2(40.0f, -1.05f),
                new Vector2(60.5f, -0.45f),
                new Vector2(76.0f, -1.05f),
                new Vector2(92.0f, -0.45f),
                new Vector2(112.0f, -1.05f),
                new Vector2(128.0f, -0.45f),
                new Vector2(142.0f, -1.05f),
                new Vector2(154.0f, -0.45f)
            };

            for (int i = 0; i < platformPositions.Length; i++)
            {
                var pGo = new GameObject($"AwningPlatform_{i + 1}");
                pGo.transform.SetParent(parent, false);
                pGo.transform.position = new Vector3(platformPositions[i].x, platformPositions[i].y, 0f);
                pGo.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                var sr = pGo.AddComponent<SpriteRenderer>();
                sr.sprite = awningSpr;
                sr.sortingOrder = SortingOrder.Platforms;

                var pCol = pGo.AddComponent<BoxCollider2D>();
                pCol.size = new Vector2(4.2f, 0.28f);
                pCol.offset = new Vector2(0f, 0.42f);
                pCol.usedByEffector = true;
                var eff = pGo.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 165f;
            }
        }

        private static WeaponPickup2D CreateWeaponPickup(string name, WeaponId id, Sprite iconSpr, Sprite glowSpr,
            Vector3 pos, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var glowGo = new GameObject("GlowHalo");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, -0.58f, 0f);
            glowGo.transform.localScale = new Vector3(0.18f, 0.06f, 1f);
            var glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = glowSpr;
            glowSr.color = new Color(1f, 0.88f, 0.36f, 0.24f);
            glowSr.sortingOrder = SortingOrder.Pickups - 1;

            var iconGo = new GameObject("WeaponIcon");
            iconGo.transform.SetParent(go.transform, false);
            iconGo.transform.localScale = Vector3.one * 0.68f;
            var iconSr = iconGo.AddComponent<SpriteRenderer>();
            iconSr.sprite = iconSpr;
            iconSr.sortingOrder = SortingOrder.Pickups;

            var pickup = go.AddComponent<WeaponPickup2D>();
            pickup.weaponId = id;
            pickup.iconTransform = iconGo.transform;
            pickup.glowRenderer = glowSr;
            return pickup;
        }

        private static CheckpointBell2D CreateCheckpointShrine(string name, int index, Sprite shrineSpr, Sprite glowSpr,
            Vector3 pos, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.72f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = shrineSpr;
            sr.sortingOrder = SortingOrder.StageProps;

            var haloGo = new GameObject("BellHalo");
            haloGo.transform.SetParent(go.transform, false);
            haloGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            haloGo.transform.localScale = Vector3.one * 0.14f;
            var haloSr = haloGo.AddComponent<SpriteRenderer>();
            haloSr.sprite = glowSpr;
            haloSr.color = new Color(1f, 0.86f, 0.34f, 0f);
            haloSr.sortingOrder = SortingOrder.StageProps - 1;

            var cp = go.AddComponent<CheckpointBell2D>();
            cp.checkpointIndex = index;
            cp.haloRenderer = haloSr;
            return cp;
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
            audio.ambientClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/amb_street_dusk_loop.wav");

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
                MakeEntry(SfxId.UiConfirm, 0.75f, "sfx_ui_confirm_01.wav", "sfx_ui_confirm_02.wav"),
                MakeEntry(SfxId.UiCancel, 0.75f, "sfx_ui_cancel_01.wav", "sfx_ui_cancel_02.wav"),
                MakeEntry(SfxId.SwingLight, 0.75f, "sfx_swing_light_01.wav", "sfx_swing_light_02.wav", "sfx_swing_light_03.wav"),
                MakeEntry(SfxId.SwingHeavy, 0.85f, "sfx_swing_heavy_01.wav", "sfx_swing_heavy_02.wav", "sfx_swing_heavy_03.wav"),
                MakeEntry(SfxId.HitFleshLight, 0.85f, "sfx_hit_flesh_01.wav", "sfx_hit_flesh_02.wav"),
                MakeEntry(SfxId.HitFleshHeavy, 0.95f, "sfx_hit_flesh_heavy_01.wav", "sfx_hit_flesh_heavy_02.wav"),
                MakeEntry(SfxId.HitShield, 0.85f, "sfx_hit_metal_xia_01.wav", "sfx_hit_metal_xia_02.wav"),
                MakeEntry(SfxId.ShieldBreak, 1.0f, "sfx_shield_break_01.wav", "sfx_shield_break_02.wav"),
                MakeEntry(SfxId.ParryClang, 1.0f, "sfx_hit_metal_xia_01.wav", "sfx_shield_break_01.wav"),
                MakeEntry(SfxId.SwapWhoosh, 0.85f, "sfx_swap_01.wav", "sfx_swap_02.wav"),
                MakeEntry(SfxId.Jump, 0.75f, "sfx_jump_01.wav", "sfx_jump_02.wav"),
                MakeEntry(SfxId.Land, 0.65f, "sfx_land_01.wav"),
                MakeEntry(SfxId.Dash, 0.75f, "sfx_swap_02.wav"),
                MakeEntry(SfxId.HeroHurt, 0.90f, "sfx_hurt_01.wav", "sfx_hurt_02.wav"),
                MakeEntry(SfxId.EnemyDown, 0.85f, "sfx_down_01.wav", "sfx_down_02.wav"),
                MakeEntry(SfxId.WeaponUnlock, 0.95f, "sfx_weapon_unlock_01.wav"),
                MakeEntry(SfxId.CheckpointBell, 0.95f, "sfx_bell_shatter_wake_01.wav"),
                MakeEntry(SfxId.NailFire, 0.80f, "Weapons/sfx_nailgun_fire_01.wav", "Weapons/sfx_nailgun_fire_02.wav"),
                MakeEntry(SfxId.NailPin, 0.85f, "Weapons/sfx_nailgun_pin_01.wav"),
                MakeEntry(SfxId.CrateBreak, 0.85f, "BreakablesCollectibles/sfx_break_cardboard_break_01.wav")
            };
        }

        private static void BuildAdaptiveCanvasUi(GameObject systemsGo, Font font, Sprite circleSpr, Sprite ringSpr, HeroPartyDirector party)
        {
            Sprite luoPort = LoadSprite("Assets/_Game/Art/UI/portrait_luo.png");
            Sprite luoRagePort = LoadSprite("Assets/_Game/Art/UI/portrait_luo_rage.png");
            Sprite xiaPort = LoadSprite("Assets/_Game/Art/UI/portrait_xia.png");
            Sprite whiteSq = LoadSprite("Assets/_Game/Art/UI/ui_white_square.png");

            var canvasGo = new GameObject("AdaptiveGameCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safeFitter = safeGo.AddComponent<SafeAreaFitter>();
            safeFitter.minHorizontalInsetPx = 28f;
            safeFitter.minVerticalInsetPx = 16f;

            var hudGo = CreateUiRect("HudRoot", safeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var hud = hudGo.gameObject.AddComponent<HudView>();
            hud.luoPortrait = luoPort;
            hud.luoRagePortrait = luoRagePort;
            hud.xiaPortrait = xiaPort;
            hud.hammerSprite = party.hammerSprite;
            hud.wrenchSprite = party.wrenchSprite;
            hud.pistolSprite = party.pistolSprite;

            // Top-Left Active Hero, Trait Gauge, Ultimate Gauge & Standby Partner
            var topLeft = CreateUiRect("TopLeftParty", hudGo, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(620f, 196f));
            topLeft.pivot = new Vector2(0f, 1f);

            var activePortRt = CreateUiRect("ActivePortrait", topLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(116f, 116f));
            activePortRt.pivot = new Vector2(0f, 1f);
            hud.activePortraitImg = activePortRt.gameObject.AddComponent<Image>();
            hud.activePortraitImg.sprite = luoPort;
            hud.activePortraitImg.raycastTarget = false;

            hud.activeHeroNameText = CreateUiText("HeroName", topLeft, font, 26, TextAnchor.MiddleLeft, new Color(1f, 0.94f, 0.78f),
                new Vector2(0f, 1f), new Vector2(130f, -4f), new Vector2(260f, 34f));

            var hpBg = CreateUiPanel("HpBarBg", topLeft, new Color(0.09f, 0.08f, 0.13f, 0.92f),
                new Vector2(0f, 1f), new Vector2(128f, -42f), new Vector2(310f, 32f));
            var hpGhost = CreateUiPanel("HpGhostFill", hpBg, new Color(1f, 0.96f, 0.88f, 0.85f),
                new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(302f, 24f));
            hpGhost.pivot = new Vector2(0f, 0.5f);
            hud.hpGhostFillImg = hpGhost.GetComponent<Image>();
            hud.hpGhostFillImg.sprite = whiteSq;
            hud.hpGhostFillImg.type = Image.Type.Filled;
            hud.hpGhostFillImg.fillMethod = Image.FillMethod.Horizontal;

            var hpMain = CreateUiPanel("HpMainFill", hpBg, new Color(0.24f, 0.86f, 0.48f, 1f),
                new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(302f, 24f));
            hpMain.pivot = new Vector2(0f, 0.5f);
            hud.hpFillImg = hpMain.GetComponent<Image>();
            hud.hpFillImg.sprite = whiteSq;
            hud.hpFillImg.type = Image.Type.Filled;
            hud.hpFillImg.fillMethod = Image.FillMethod.Horizontal;

            hud.hpNumberText = CreateUiText("HpNumbers", hpBg, font, 20, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290f, 28f));
            hud.hpNumberText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            hud.dashChargeImgs = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var dRt = CreateUiPanel($"DashPip_{i}", topLeft, new Color(0.35f, 0.90f, 1f),
                    new Vector2(0f, 1f), new Vector2(128f + i * 74f, -80f), new Vector2(66f, 10f));
                hud.dashChargeImgs[i] = dRt.GetComponent<Image>();
            }

            // Hero Unique Trait Gauge (Red-Hot Rage / Dwarven Forge)
            var traitBg = CreateUiPanel("TraitBarBg", topLeft, new Color(0.10f, 0.08f, 0.13f, 0.92f),
                new Vector2(0f, 1f), new Vector2(128f, -96f), new Vector2(310f, 22f));
            var traitFill = CreateUiPanel("TraitFill", traitBg, new Color(0.92f, 0.34f, 0.16f, 1f),
                new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(304f, 16f));
            traitFill.pivot = new Vector2(0f, 0.5f);
            hud.traitFillImg = traitFill.GetComponent<Image>();
            hud.traitFillImg.sprite = whiteSq;
            hud.traitFillImg.type = Image.Type.Filled;
            hud.traitFillImg.fillMethod = Image.FillMethod.Horizontal;
            hud.traitLabelText = CreateUiText("TraitLabel", traitBg, font, 15, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 20f));
            hud.traitLabelText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            // Shared Ultimate Gauge
            var ultBg = CreateUiPanel("UltBarBg", topLeft, new Color(0.10f, 0.08f, 0.14f, 0.92f),
                new Vector2(0f, 1f), new Vector2(128f, -124f), new Vector2(310f, 22f));
            var ultFill = CreateUiPanel("UltFill", ultBg, new Color(0.64f, 0.42f, 0.96f, 1f),
                new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(304f, 16f));
            ultFill.pivot = new Vector2(0f, 0.5f);
            hud.ultFillImg = ultFill.GetComponent<Image>();
            hud.ultFillImg.sprite = whiteSq;
            hud.ultFillImg.type = Image.Type.Filled;
            hud.ultFillImg.fillMethod = Image.FillMethod.Horizontal;
            hud.ultLabelText = CreateUiText("UltLabel", ultBg, font, 15, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 20f));
            hud.ultLabelText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            var buddyRoot = CreateUiRect("StandbyPartner", topLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(456f, -8f), new Vector2(92f, 92f));
            buddyRoot.pivot = new Vector2(0f, 1f);

            var chainRingRt = CreateUiRect("ChainPulseRing", buddyRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(114f, 114f));
            hud.chainPulseBorder = chainRingRt.gameObject.AddComponent<Image>();
            hud.chainPulseBorder.sprite = ringSpr;
            hud.chainPulseBorder.color = new Color(1f, 0.85f, 0.18f, 1f);
            hud.chainPulseBorder.raycastTarget = false;

            var buddyImgRt = CreateUiRect("BuddyImg", buddyRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hud.standbyPortraitImg = buddyImgRt.gameObject.AddComponent<Image>();
            hud.standbyPortraitImg.sprite = xiaPort;
            hud.standbyPortraitImg.raycastTarget = false;

            var cdRt = CreateUiRect("CooldownSweep", buddyRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hud.swapCooldownOverlay = cdRt.gameObject.AddComponent<Image>();
            hud.swapCooldownOverlay.sprite = circleSpr;
            hud.swapCooldownOverlay.color = new Color(0.05f, 0.05f, 0.08f, 0.72f);
            hud.swapCooldownOverlay.type = Image.Type.Filled;
            hud.swapCooldownOverlay.fillMethod = Image.FillMethod.Radial360;
            hud.swapCooldownOverlay.raycastTarget = false;

            hud.assistPointImgs = new Image[CombatTuning.MaxAssistPoints];
            for (int i = 0; i < CombatTuning.MaxAssistPoints; i++)
            {
                var apRt = CreateUiPanel($"AssistPip_{i}", topLeft, new Color(1f, 0.82f, 0.24f),
                    new Vector2(0f, 1f), new Vector2(452f + i * 22f, -108f), new Vector2(15f, 15f));
                apRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
                hud.assistPointImgs[i] = apRt.GetComponent<Image>();
            }

            // Top-Center Sub-Stage Label, Boss HP & Poise Banner + Patrol Counter
            hud.subStageText = CreateUiText("SubStageLabel", hudGo, font, 20, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.52f),
                new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(680f, 28f));
            hud.subStageText.rectTransform.pivot = new Vector2(0.5f, 1f);

            hud.enemiesLeftText = CreateUiText("EnemiesRemaining", hudGo, font, 24, TextAnchor.MiddleCenter, new Color(0.95f, 0.92f, 0.85f),
                new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(420f, 36f));
            hud.enemiesLeftText.rectTransform.pivot = new Vector2(0.5f, 1f);

            var bossRoot = CreateUiPanel("BossHudRoot", hudGo, new Color(0.10f, 0.08f, 0.12f, 0.92f),
                new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(540f, 82f));
            bossRoot.pivot = new Vector2(0.5f, 1f);
            hud.bossBarRoot = bossRoot.gameObject;
            hud.bossNameText = CreateUiText("BossName", bossRoot, font, 23, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.30f),
                new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(510f, 28f));
            hud.bossNameText.rectTransform.pivot = new Vector2(0.5f, 1f);

            var bHpRt = CreateUiPanel("BossHpFill", bossRoot, new Color(0.92f, 0.26f, 0.20f, 1f),
                new Vector2(0f, 1f), new Vector2(16f, -38f), new Vector2(508f, 20f));
            bHpRt.pivot = new Vector2(0f, 1f);
            hud.bossHpFillImg = bHpRt.GetComponent<Image>();
            hud.bossHpFillImg.sprite = whiteSq;
            hud.bossHpFillImg.type = Image.Type.Filled;
            hud.bossHpFillImg.fillMethod = Image.FillMethod.Horizontal;

            var bPoiseRt = CreateUiPanel("BossPoiseFill", bossRoot, new Color(1f, 0.82f, 0.22f, 1f),
                new Vector2(0f, 1f), new Vector2(16f, -63f), new Vector2(508f, 10f));
            bPoiseRt.pivot = new Vector2(0f, 1f);
            hud.bossPoiseFillImg = bPoiseRt.GetComponent<Image>();
            hud.bossPoiseFillImg.sprite = whiteSq;
            hud.bossPoiseFillImg.type = Image.Type.Filled;
            hud.bossPoiseFillImg.fillMethod = Image.FillMethod.Horizontal;
            bossRoot.gameObject.SetActive(false);

            // Top-Right Single Weapon Slot + Hero×Weapon Moveset Banner!
            var pauseBtn = CreateMenuButton("BtnPause", hudGo, font, "II", new Vector2(1f, 1f), new Vector2(-8f, -8f),
                new Vector2(140f, 84f), new Color(0.16f, 0.15f, 0.22f, 0.90f));
            ((RectTransform)pauseBtn.transform).pivot = new Vector2(1f, 1f);
            hud.pauseButton = pauseBtn;

            var wpnSlot = CreateUiPanel("SingleWeaponSlot", hudGo, new Color(0.13f, 0.12f, 0.18f, 0.92f),
                new Vector2(1f, 1f), new Vector2(-166f, -8f), new Vector2(210f, 108f));
            wpnSlot.pivot = new Vector2(1f, 1f);

            var wpnIconRt = CreateUiRect("WeaponIcon", wpnSlot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(130f, 68f));
            hud.weaponIconImg = wpnIconRt.gameObject.AddComponent<Image>();
            hud.weaponIconImg.preserveAspect = true;
            hud.weaponIconImg.raycastTarget = false;

            hud.weaponNameText = CreateUiText("WeaponName", wpnSlot, font, 20, TextAnchor.LowerCenter, new Color(1f, 0.88f, 0.45f),
                new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(200f, 28f));
            hud.weaponNameText.rectTransform.pivot = new Vector2(0.5f, 0f);

            var badgeRt = CreateUiPanel("CycleBadge_R", wpnSlot, new Color(0.95f, 0.75f, 0.22f, 0.95f),
                new Vector2(0f, 1f), new Vector2(6f, -6f), new Vector2(40f, 28f));
            var badgeTxt = CreateUiText("RLabel", badgeRt, font, 18, TextAnchor.MiddleCenter, new Color(0.10f, 0.08f, 0.12f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 26f));
            badgeTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            badgeTxt.text = "[R]";
            hud.weaponCycleBadge = badgeRt.gameObject;

            hud.movesetSummaryText = CreateUiText("HeroMovesetBanner", hudGo, font, 19, TextAnchor.UpperRight, new Color(0.88f, 0.94f, 1f),
                new Vector2(1f, 1f), new Vector2(-12f, -122f), new Vector2(560f, 34f));
            hud.movesetSummaryText.rectTransform.pivot = new Vector2(1f, 1f);

            var ammoRoot = CreateUiPanel("AmmoBar", hudGo, new Color(0.10f, 0.10f, 0.15f, 0.88f),
                new Vector2(1f, 1f), new Vector2(-166f, -156f), new Vector2(210f, 30f));
            ammoRoot.pivot = new Vector2(1f, 1f);
            hud.ammoBarRoot = ammoRoot.gameObject;
            hud.ammoCountText = CreateUiText("AmmoText", ammoRoot, font, 19, TextAnchor.MiddleCenter, new Color(0.50f, 0.95f, 1f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 26f));
            hud.ammoCountText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            // Style Rank + Combo Counter + Callout + Bottom Hint
            hud.styleRankText = CreateUiText("StyleRank", hudGo, font, 76, TextAnchor.MiddleRight, new Color(1f, 0.82f, 0.18f),
                new Vector2(1f, 1f), new Vector2(-24f, -195f), new Vector2(240f, 92f));
            hud.styleRankText.rectTransform.pivot = new Vector2(1f, 1f);

            hud.comboText = CreateUiText("ComboCounter", hudGo, font, 42, TextAnchor.MiddleRight, new Color(1f, 0.88f, 0.36f),
                new Vector2(1f, 1f), new Vector2(-24f, -278f), new Vector2(340f, 56f));
            hud.comboText.rectTransform.pivot = new Vector2(1f, 1f);

            hud.calloutText = CreateUiText("CombatCallout", hudGo, font, 44, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.28f),
                new Vector2(0.5f, 1f), new Vector2(0f, -135f), new Vector2(1060f, 64f));
            hud.calloutText.rectTransform.pivot = new Vector2(0.5f, 1f);
            hud.calloutText.gameObject.SetActive(false);

            // Dusk Screen Vignette Overlay (behind HUD, non-blocking)
            Sprite vignetteSpr = LoadSprite("Assets/_Game/Art/UI/ui_vignette.png");
            var vigRt = CreateUiRect("DuskVignette", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            vigRt.SetAsFirstSibling();
            var vigImg = vigRt.gameObject.AddComponent<Image>();
            vigImg.sprite = vignetteSpr;
            vigImg.color = new Color(1f, 1f, 1f, 0.65f);
            vigImg.raycastTarget = false;

            var atm = systemsGo.AddComponent<ImmersionAtmosphereDirector>();
            atm.vignetteOverlay = vigImg;
            atm.moteSprite = circleSpr;
            atm.moteCount = 28;

            // Pooled Crisp Screen-Space Floating Combat Text ("格挡!", "破盾!", damage pops)
            var popRoot = CreateUiRect("FloatingCombatTextRoot", hudGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var popMgr = popRoot.gameObject.AddComponent<FloatingCombatText2D>();
            popMgr.containerRect = popRoot;
            popMgr.font = font;

            // Cinematic Letterbox, RPG Dialogue Banner, Tutorial Card & Parry Freeze Prompt
            var dlgRt = CreateUiRect("DialogueImmersionLayer", safeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dlgView = dlgRt.gameObject.AddComponent<DialogueBannerView>();
            dlgView.luoPortrait = luoPort;
            dlgView.luoRagePortrait = luoRagePort;
            dlgView.xiaPortrait = xiaPort;

            var topBar = CreateUiPanel("LetterboxTop", canvasGo.transform, new Color(0.02f, 0.02f, 0.04f, 0.96f),
                new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.sizeDelta = new Vector2(0f, 0f);
            topBar.SetSiblingIndex(1); // Keep letterbox framing behind HUD text & Boss bar!
            dlgView.topLetterboxBar = topBar;

            var botBar = CreateUiPanel("LetterboxBottom", canvasGo.transform, new Color(0.02f, 0.02f, 0.04f, 0.96f),
                new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            botBar.anchorMin = new Vector2(0f, 0f);
            botBar.anchorMax = new Vector2(1f, 0f);
            botBar.pivot = new Vector2(0.5f, 0f);
            botBar.sizeDelta = new Vector2(0f, 0f);
            botBar.SetSiblingIndex(2);
            dlgView.bottomLetterboxBar = botBar;

            var bossCard = CreateUiPanel("BossIntroCard", dlgRt, new Color(0.08f, 0.04f, 0.10f, 0.88f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(880f, 136f));
            bossCard.pivot = new Vector2(0.5f, 0.5f);
            dlgView.bossCardRoot = bossCard.gameObject;
            dlgView.bossCardTitleText = CreateUiText("BossCardTitle", bossCard, font, 52, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.30f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(840f, 64f));
            dlgView.bossCardTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dlgView.bossCardSubText = CreateUiText("BossCardSub", bossCard, font, 24, TextAnchor.MiddleCenter, new Color(0.95f, 0.65f, 0.78f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(820f, 40f));
            dlgView.bossCardSubText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bossCard.gameObject.SetActive(false);

            var tutCard = CreateUiPanel("TutorialObjectiveCard", dlgRt, new Color(0.09f, 0.08f, 0.14f, 0.88f),
                new Vector2(0f, 1f), new Vector2(12f, -198f), new Vector2(440f, 92f));
            tutCard.pivot = new Vector2(0f, 1f);
            dlgView.tutorialCardRoot = tutCard.gameObject;
            dlgView.tutorialTitleText = CreateUiText("TutTitle", tutCard, font, 21, TextAnchor.UpperLeft, new Color(1f, 0.86f, 0.28f),
                new Vector2(0f, 1f), new Vector2(14f, -10f), new Vector2(412f, 28f));
            dlgView.tutorialBodyText = CreateUiText("TutBody", tutCard, font, 17, TextAnchor.UpperLeft, new Color(0.94f, 0.94f, 0.90f),
                new Vector2(0f, 1f), new Vector2(14f, -40f), new Vector2(412f, 48f));
            tutCard.gameObject.SetActive(false);

            var dlgBox = CreateUiPanel("RpgDialogueBanner", dlgRt, new Color(0.07f, 0.06f, 0.11f, 0.92f),
                new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(980f, 118f));
            dlgBox.pivot = new Vector2(0.5f, 0f);
            dlgView.dialogueRoot = dlgBox.gameObject;
            var spkRt = CreateUiRect("SpeakerPortrait", dlgBox, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(62f, 0f), new Vector2(92f, 92f));
            spkRt.pivot = new Vector2(0.5f, 0.5f);
            dlgView.speakerPortraitImg = spkRt.gameObject.AddComponent<Image>();
            dlgView.speakerPortraitImg.sprite = luoPort;
            dlgView.speakerPortraitImg.raycastTarget = false;
            dlgView.speakerNameText = CreateUiText("SpeakerName", dlgBox, font, 24, TextAnchor.MiddleLeft, new Color(1f, 0.86f, 0.30f),
                new Vector2(0f, 1f), new Vector2(122f, -10f), new Vector2(640f, 30f));
            dlgView.dialogueBodyText = CreateUiText("DialogueBody", dlgBox, font, 21, TextAnchor.UpperLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(122f, -44f), new Vector2(820f, 64f));
            dlgView.dialogueSkipText = CreateUiText("DialogueSkip", dlgBox, font, 16, TextAnchor.LowerRight, new Color(0.75f, 0.82f, 0.90f),
                new Vector2(1f, 0f), new Vector2(-14f, 8f), new Vector2(180f, 24f));
            dlgBox.gameObject.SetActive(false);

            var parryCard = CreateUiPanel("InteractiveParryPrompt", dlgRt, new Color(0.18f, 0.11f, 0.03f, 0.94f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(720f, 108f));
            parryCard.pivot = new Vector2(0.5f, 0.5f);
            dlgView.parryPromptRoot = parryCard.gameObject;
            dlgView.parryPromptTitleText = CreateUiText("ParryPromptTitle", parryCard, font, 32, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.22f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(690f, 40f));
            dlgView.parryPromptTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dlgView.parryPromptBodyText = CreateUiText("ParryPromptBody", parryCard, font, 20, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Vector2(690f, 38f));
            dlgView.parryPromptBodyText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            parryCard.gameObject.SetActive(false);

            var hintPill = CreateUiPanel("HintBanner", hudGo, new Color(0.08f, 0.08f, 0.12f, 0.80f),
                new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(1040f, 44f));
            hintPill.pivot = new Vector2(0.5f, 0f);
            hud.hintText = CreateUiText("HintText", hintPill, font, 20, TextAnchor.MiddleCenter, new Color(0.94f, 0.92f, 0.84f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1010f, 40f));
            hud.hintText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            // Touch Controls Layer
            var touchRoot = CreateUiRect("TouchControlsLayer", safeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var joyZone = CreateUiRect("FloatingJoystickZone", touchRoot, Vector2.zero, new Vector2(0.44f, 0.78f), Vector2.zero, Vector2.zero);
            var joyZoneImg = joyZone.gameObject.AddComponent<Image>();
            joyZoneImg.color = new Color(0f, 0f, 0f, 0.015f);
            joyZoneImg.raycastTarget = true;

            var joyBase = CreateUiRect("JoyBase", touchRoot, Vector2.zero, Vector2.zero, new Vector2(210f, 185f), new Vector2(176f, 176f));
            joyBase.pivot = new Vector2(0.5f, 0.5f);
            var joyBaseImg = joyBase.gameObject.AddComponent<Image>();
            joyBaseImg.sprite = ringSpr;
            joyBaseImg.color = new Color(1f, 0.95f, 0.85f, 0.48f);
            joyBaseImg.raycastTarget = false;

            var joyKnob = CreateUiRect("JoyKnob", joyBase, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(82f, 82f));
            joyKnob.pivot = new Vector2(0.5f, 0.5f);
            var joyKnobImg = joyKnob.gameObject.AddComponent<Image>();
            joyKnobImg.sprite = circleSpr;
            joyKnobImg.color = new Color(1f, 0.84f, 0.28f, 0.85f);
            joyKnobImg.raycastTarget = false;

            var touchCtrl = joyZone.gameObject.AddComponent<TouchControlsView>();
            touchCtrl.touchLayerRoot = touchRoot.gameObject;
            touchCtrl.joystickZoneRect = joyZone;
            touchCtrl.joyBaseRect = joyBase;
            touchCtrl.joyKnobRect = joyKnob;
            touchCtrl.luoPortrait = luoPort;
            touchCtrl.xiaPortrait = xiaPort;

            touchCtrl.attackPad = CreateTouchPadButton("Pad_Attack", touchRoot, circleSpr, font, "ATK",
                new Vector2(-135f, 130f), 172f, new Color(0.86f, 0.28f, 0.22f, 0.88f), out _);
            var atkChargeRt = CreateUiRect("AttackChargeRing", touchCtrl.attackPad.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(194f, 194f));
            atkChargeRt.pivot = new Vector2(0.5f, 0.5f);
            touchCtrl.attackChargeRing = atkChargeRt.gameObject.AddComponent<Image>();
            touchCtrl.attackChargeRing.sprite = ringSpr;
            touchCtrl.attackChargeRing.color = new Color(1f, 0.88f, 0.22f, 0.96f);
            touchCtrl.attackChargeRing.type = Image.Type.Filled;
            touchCtrl.attackChargeRing.fillMethod = Image.FillMethod.Radial360;
            touchCtrl.attackChargeRing.raycastTarget = false;
            touchCtrl.attackChargeRing.enabled = false;

            touchCtrl.jumpPad = CreateTouchPadButton("Pad_Jump", touchRoot, circleSpr, font, "JUMP",
                new Vector2(-325f, 110f), 146f, new Color(0.20f, 0.58f, 0.86f, 0.85f), out _);
            touchCtrl.dashPad = CreateTouchPadButton("Pad_Dash", touchRoot, circleSpr, font, "DASH",
                new Vector2(-305f, 275f), 144f, new Color(0.22f, 0.75f, 0.72f, 0.85f), out _);
            touchCtrl.swapPad = CreateTouchPadButton("Pad_Swap", touchRoot, circleSpr, font, "SWAP",
                new Vector2(-120f, 320f), 148f, new Color(0.88f, 0.66f, 0.16f, 0.90f), out touchCtrl.swapLabelText);
            var swapRingRt = CreateUiRect("SwapHighlightRing", touchCtrl.swapPad.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 170f));
            swapRingRt.pivot = new Vector2(0.5f, 0.5f);
            touchCtrl.swapHighlightRing = swapRingRt.gameObject.AddComponent<Image>();
            touchCtrl.swapHighlightRing.sprite = ringSpr;
            touchCtrl.swapHighlightRing.color = new Color(1f, 0.86f, 0.18f, 0.98f);
            touchCtrl.swapHighlightRing.raycastTarget = false;
            touchCtrl.swapHighlightRing.enabled = false;

            touchCtrl.weaponPad = CreateTouchPadButton("Pad_Weapon", touchRoot, circleSpr, font, "WPN",
                new Vector2(-465f, 215f), 140f, new Color(0.45f, 0.36f, 0.72f, 0.85f), out _);

            touchCtrl.ultPad = CreateTouchPadButton("Pad_Ult", touchRoot, circleSpr, font, "ULT",
                new Vector2(-285f, 420f), 138f, new Color(0.40f, 0.24f, 0.62f, 0.65f), out touchCtrl.ultLabelText);
            var ultRingRt = CreateUiRect("UltReadyRing", touchCtrl.ultPad.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160f, 160f));
            ultRingRt.pivot = new Vector2(0.5f, 0.5f);
            touchCtrl.ultReadyRing = ultRingRt.gameObject.AddComponent<Image>();
            touchCtrl.ultReadyRing.sprite = ringSpr;
            touchCtrl.ultReadyRing.color = new Color(1f, 0.82f, 0.18f, 0.98f);
            touchCtrl.ultReadyRing.raycastTarget = false;
            touchCtrl.ultReadyRing.enabled = false;

            // Menus
            var flow = canvasGo.AddComponent<GameFlowUiController>();
            flow.hudRoot = hudGo.gameObject;
            flow.touchControls = touchCtrl;

            var titlePnl = CreateModalBackdrop("TitleOverlay", canvasGo.transform, new Color(0.06f, 0.06f, 0.10f, 0.68f));
            flow.titlePanel = titlePnl.gameObject;
            flow.titleMainText = CreateUiText("TitleMain", titlePnl, font, 72, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.30f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 215f), new Vector2(1460f, 96f));
            flow.titleMainText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            flow.titleSubText = CreateUiText("TitleSub", titlePnl, font, 34, TextAnchor.MiddleCenter, new Color(0.92f, 0.90f, 0.84f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 138f), new Vector2(1100f, 50f));
            flow.titleSubText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            flow.startNewButton = CreateMenuButton("BtnStartNew", titlePnl, font, "NEW GAME", new Vector2(0.5f, 0.5f),
                new Vector2(0f, 30f), new Vector2(420f, 74f), new Color(0.86f, 0.32f, 0.18f, 0.96f), out flow.startNewBtnText);
            flow.continueButton = CreateMenuButton("BtnContinue", titlePnl, font, "CONTINUE", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -56f), new Vector2(420f, 68f), new Color(0.22f, 0.56f, 0.78f, 0.95f), out flow.continueBtnText);
            flow.titleLangButton = CreateMenuButton("BtnTitleLang", titlePnl, font, "中文 / EN", new Vector2(0.5f, 0.5f),
                new Vector2(-115f, -142f), new Vector2(200f, 62f), new Color(0.22f, 0.22f, 0.30f, 0.95f), out flow.titleLangBtnText);
            flow.titleTouchButton = CreateMenuButton("BtnTitleTouch", titlePnl, font, "TOUCH PAD", new Vector2(0.5f, 0.5f),
                new Vector2(115f, -142f), new Vector2(220f, 62f), new Color(0.22f, 0.22f, 0.30f, 0.95f), out flow.titleTouchBtnText);
            flow.titleQuitButton = CreateMenuButton("BtnTitleQuit", titlePnl, font, "QUIT", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -226f), new Vector2(260f, 58f), new Color(0.16f, 0.15f, 0.20f, 0.92f), out flow.titleQuitBtnText);

            var pausePnl = CreateModalBackdrop("PauseOverlay", canvasGo.transform, new Color(0.05f, 0.05f, 0.09f, 0.78f));
            flow.pausePanel = pausePnl.gameObject;
            flow.pauseTitleText = CreateUiText("PauseTitle", pausePnl, font, 58, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.30f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 195f), new Vector2(600f, 80f));
            flow.pauseTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.resumeButton = CreateMenuButton("BtnResume", pausePnl, font, "RESUME", new Vector2(0.5f, 0.5f),
                new Vector2(0f, 82f), new Vector2(390f, 68f), new Color(0.24f, 0.68f, 0.42f, 0.95f), out flow.resumeBtnText);
            flow.pauseRestartButton = CreateMenuButton("BtnPauseRestart", pausePnl, font, "RESTART", new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0f), new Vector2(390f, 64f), new Color(0.78f, 0.38f, 0.20f, 0.95f), out flow.pauseRestartBtnText);
            flow.pauseLangButton = CreateMenuButton("BtnPauseLang", pausePnl, font, "中文 / EN", new Vector2(0.5f, 0.5f),
                new Vector2(-105f, -82f), new Vector2(185f, 60f), new Color(0.22f, 0.22f, 0.30f, 0.95f), out flow.pauseLangBtnText);
            flow.pauseTouchButton = CreateMenuButton("BtnPauseTouch", pausePnl, font, "TOUCH", new Vector2(0.5f, 0.5f),
                new Vector2(105f, -82f), new Vector2(205f, 60f), new Color(0.22f, 0.22f, 0.30f, 0.95f), out flow.pauseTouchBtnText);
            flow.pauseQuitButton = CreateMenuButton("BtnPauseQuit", pausePnl, font, "QUIT", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -165f), new Vector2(280f, 58f), new Color(0.16f, 0.15f, 0.20f, 0.92f), out flow.pauseQuitBtnText);

            var defeatPnl = CreateModalBackdrop("DefeatOverlay", canvasGo.transform, new Color(0.14f, 0.04f, 0.05f, 0.82f));
            flow.defeatPanel = defeatPnl.gameObject;
            flow.defeatTitleText = CreateUiText("DefeatTitle", defeatPnl, font, 62, TextAnchor.MiddleCenter, new Color(1f, 0.38f, 0.35f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(820f, 84f));
            flow.defeatTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.respawnBellButton = CreateMenuButton("BtnRespawnBell", defeatPnl, font, "RESPAWN", new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0f), new Vector2(420f, 72f), new Color(0.86f, 0.62f, 0.18f, 0.95f), out flow.respawnBellBtnText);
            flow.defeatRestartButton = CreateMenuButton("BtnDefeatRestart", defeatPnl, font, "RESTART", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -88f), new Vector2(420f, 66f), new Color(0.24f, 0.24f, 0.32f, 0.95f), out flow.defeatRestartBtnText);

            var vicPnl = CreateModalBackdrop("VictoryOverlay", canvasGo.transform, new Color(0.06f, 0.08f, 0.14f, 0.84f));
            flow.victoryPanel = vicPnl.gameObject;
            flow.victoryTitleText = CreateUiText("VictoryTitle", vicPnl, font, 64, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.28f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 145f), new Vector2(1100f, 88f));
            flow.victoryTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.victoryDescText = CreateUiText("VictoryDesc", vicPnl, font, 28, TextAnchor.MiddleCenter, new Color(0.94f, 0.92f, 0.86f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1150f, 150f));
            flow.victoryDescText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.victoryReplayButton = CreateMenuButton("BtnVictoryReplay", vicPnl, font, "REPLAY", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -130f), new Vector2(420f, 72f), new Color(0.86f, 0.34f, 0.18f, 0.96f), out flow.victoryReplayBtnText);

            var verifier = systemsGo.AddComponent<AutoSmokeVerifier>();
            verifier.flowUi = flow;
            verifier.touchView = touchCtrl;
        }

        private static RectTransform CreateUiRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        private static RectTransform CreateUiPanel(string name, Transform parent, Color color,
            Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = CreateUiRect(name, parent, anchor, anchor, pos, size);
            rt.pivot = anchor;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static RectTransform CreateModalBackdrop(string name, Transform parent, Color color)
        {
            var rt = CreateUiRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return rt;
        }

        private static Text CreateUiText(string name, Transform parent, Font font, int fontSize, TextAnchor align,
            Color color, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = CreateUiRect(name, parent, anchor, anchor, pos, size);
            rt.pivot = anchor;
            var txt = rt.gameObject.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            var shadow = rt.gameObject.AddComponent<Outline>();
            shadow.effectColor = new Color(0.04f, 0.03f, 0.06f, 0.92f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return txt;
        }

        private static Button CreateMenuButton(string name, Transform parent, Font font, string label,
            Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor)
        {
            return CreateMenuButton(name, parent, font, label, anchor, pos, size, bgColor, out _);
        }

        private static Button CreateMenuButton(string name, Transform parent, Font font, string label,
            Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor, out Text labelOut)
        {
            var rt = CreateUiRect(name, parent, anchor, anchor, pos, size);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            labelOut = CreateUiText("Label", rt, font, 28, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(16f, 8f));
            labelOut.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            labelOut.text = label;
            return btn;
        }

        private static ActionPadButton CreateTouchPadButton(string name, Transform parent, Sprite circleSpr, Font font,
            string label, Vector2 anchoredFromBottomRight, float diameterPx, Color baseColor, out Text labelOut)
        {
            var rt = CreateUiRect(name, parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                anchoredFromBottomRight, new Vector2(diameterPx, diameterPx));
            rt.pivot = new Vector2(0.5f, 0.5f);

            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = circleSpr;
            img.color = baseColor;
            img.raycastTarget = true;

            var pad = rt.gameObject.AddComponent<ActionPadButton>();
            pad.backgroundImg = img;
            pad.idleColor = baseColor;
            pad.pressedColor = new Color(1f, 0.88f, 0.30f, 0.98f);

            labelOut = CreateUiText("Label", rt, font, 28, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(diameterPx - 16f, 44f));
            labelOut.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            labelOut.text = label;
            return pad;
        }
    }
}
