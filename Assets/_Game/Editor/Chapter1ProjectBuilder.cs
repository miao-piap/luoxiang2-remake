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
            Sprite parryGlintSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_parry_star.png");
            Sprite softGlowSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_soft_glow.png");
            Sprite sparkStreakSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_spark_streak.png");
            Sprite impactStarSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_impact_star.png");
            Sprite shockWaveSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_shock_wave.png");
            Sprite smokePuffSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_smoke_puff.png");
            Sprite flameWispSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_flame_wisp.png");
            Sprite muzzleFlashSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_muzzle_flash.png");
            Sprite electricArcSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_electric_arc.png");
            Sprite scorchCrackSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_scorch_crack.png");
            Sprite bloodSplatSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_blood_splat.png");
            Sprite slashLightSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_comic_slash_light.png");
            Sprite slashHeavySpr = LoadSprite("Assets/_Game/Art/VFX/vfx_comic_slash_heavy.png");
            Sprite slashSpinSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_comic_slash_spin.png");
            Sprite impactBurstSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_comic_impact_burst.png");
            Sprite dustRingSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_comic_dust_ring.png");
            Sprite pickupGlintSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_pickup_glint.png");
            Sprite oilPuddleSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_oil_puddle.png");
            Sprite bossRuneSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_boss_rune_circle.png");
            Sprite rhythmAuraSpr = LoadSprite("Assets/_Game/Art/VFX/vfx_rhythm_aura.png");

            Material additiveVfxMat = CreateOrLoadAdditiveVfxMaterial();

            // 1. Save 4-phase stride Enemy + Tiefling Mini-Boss Wu Shurui Prefabs
            GameObject dancerPrefab = CreateEnemyPrefab("Enemy_Dancer", EnemyId.Dancer, "Dancer", shadowSpr, circleSpr, shockWaveSpr, mealBoxSpr, nailSpr, bellIntactSpr, bellShatterSpr, parryGlintSpr, null, additiveVfxMat);
            GameObject guardPrefab = CreateEnemyPrefab("Enemy_Guard", EnemyId.Guard, "Guard", shadowSpr, circleSpr, shockWaveSpr, mealBoxSpr, nailSpr, bellIntactSpr, bellShatterSpr, parryGlintSpr, null, additiveVfxMat);
            GameObject deliveryPrefab = CreateEnemyPrefab("Enemy_Delivery", EnemyId.Delivery, "Delivery", shadowSpr, circleSpr, shockWaveSpr, mealBoxSpr, nailSpr, bellIntactSpr, bellShatterSpr, parryGlintSpr, null, additiveVfxMat);
            GameObject wuShuruiPrefab = CreateEnemyPrefab("Boss_WuShurui", EnemyId.WuShuruiTieflingBoss, "WuShurui", shadowSpr, circleSpr, shockWaveSpr, mealBoxSpr, nailSpr, bellIntactSpr, bellShatterSpr, parryGlintSpr, hellfireOrbSpr, additiveVfxMat);
            GameObject grandpaPrefab = CreateEnemyPrefab("Enemy_GuardGrandpa", EnemyId.GuardGrandpa, "GuardGrandpa", shadowSpr, circleSpr, shockWaveSpr, mealBoxSpr, nailSpr, bellIntactSpr, bellShatterSpr, parryGlintSpr, null, additiveVfxMat);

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
            feel.additiveVfxMaterial = additiveVfxMat;
            feel.softGlowSprite = softGlowSpr;
            feel.sparkStreakSprite = sparkStreakSpr;
            feel.impactStarSprite = impactStarSpr;
            feel.shockWaveSprite = shockWaveSpr;
            feel.smokePuffSprite = smokePuffSpr;
            feel.flameWispSprite = flameWispSpr;
            feel.muzzleFlashSprite = muzzleFlashSpr;
            feel.electricArcSprite = electricArcSpr;
            feel.scorchCrackSprite = scorchCrackSpr;
            feel.bloodSplatSprite = bloodSplatSpr;
            feel.slashLightSprite = slashLightSpr;
            feel.slashHeavySprite = slashHeavySpr;
            feel.slashSpinSprite = slashSpinSpr;
            feel.impactBurstSprite = impactBurstSpr;
            feel.dustRingSprite = dustRingSpr;
            feel.oilPuddleSprite = oilPuddleSpr;
            feel.bossRuneCircleSprite = bossRuneSpr;
            feel.rhythmAuraSprite = rhythmAuraSpr;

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

            var party = systemsGo.AddComponent<HeroPartyDirector>();
            party.luoHero = luoInst.GetComponent<HeroController2D>();
            party.xiaHero = xiaInst.GetComponent<HeroController2D>();
            party.hammerSprite = LoadSprite("Assets/_Game/Art/Weapons/wpn_hammer.png");
            party.wrenchSprite = LoadSprite("Assets/_Game/Art/Weapons/wpn_wrench.png");
            party.pistolSprite = LoadSprite("Assets/_Game/Art/Weapons/wpn_pistol.png");
            party.nailProjSprite = nailSpr;
            party.runeBoltSprite = LoadSprite("Assets/_Game/Art/Weapons/proj_rune_bolt.png");

            var interactablesRoot = new GameObject("StageInteractables").transform;
            // Exterior Compound Entrance Gate (电动伸缩门 + 道闸起落杆 aligned flush inside AI archway -5.92..-2.55!)
            Sprite retractSpr = LoadSprite("Assets/_Game/Art/Props/prop_retractable_gate.png");
            Sprite barrierArmSpr = LoadSprite("Assets/_Game/Art/Props/prop_barrier_arm.png");
            Sprite barrierBoxSpr = LoadSprite("Assets/_Game/Art/Props/prop_barrier_box.png");
            HegangVillageGate2D entranceGate = CreateCompoundGate("HegangVillageGate", retractSpr, barrierArmSpr, barrierBoxSpr, softGlowSpr, additiveVfxMat,
                new Vector3(-2.55f, -2.72f, 0f), interactablesRoot);

            // V15 Clean Street: ALL shared weapon pickups REMOVED per client spec!
            var bellSpr = LoadSprite("Assets/_Game/Art/Props/prop_bell_shrine.png");
            var bellCp1 = CreateCheckpointShrine("BellShrine_Checkpoint1", 1, bellSpr, softGlowSpr, additiveVfxMat,
                new Vector3(68.0f, -3.18f, 0f), interactablesRoot);
            var bellCp2 = CreateCheckpointShrine("BellShrine_Checkpoint2", 2, bellSpr, softGlowSpr, additiveVfxMat,
                new Vector3(142.0f, -3.18f, 0f), interactablesRoot);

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
            stage.enemyPrefabs = new[] { dancerPrefab, guardPrefab, deliveryPrefab, wuShuruiPrefab, grandpaPrefab };
            stage.weaponPickups = new WeaponPickup2D[0];
            stage.checkpoints = new[] { bellCp1, bellCp2 };
            stage.breakables = crates;
            stage.streetHazards = new StreetHazard2D[0];
            stage.entranceGate = entranceGate;
            stage.bossTriggerX = 192.0f;
            stage.bossSpawnX = 204.0f;
            stage.waveZones = new[]
            {
                // Zone 1-1: Dusk Street (0..74) — starts cleanly inside Hegang Village past the compound gate!
                new WaveZoneSpec
                {
                    subStage = 1, triggerX = 14f, lockMinX = 4f, lockMaxX = 36f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer, worldX = 23.0f, worldY = -3.30f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,  worldX = 27.0f, worldY = -3.95f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer, worldX = 31.0f, worldY = -3.65f, subStage = 1 }
                    }
                },
                new WaveZoneSpec
                {
                    subStage = 1, triggerX = 44f, lockMinX = 36f, lockMaxX = 66f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,  worldX = 52.0f, worldY = -3.55f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer, worldX = 56.0f, worldY = -3.25f, subStage = 1 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,  worldX = 60.0f, worldY = -4.35f, subStage = 1 }
                    }
                },
                // Zone 1-2: Neon Night Market (74..148)
                new WaveZoneSpec
                {
                    subStage = 2, triggerX = 84f, lockMinX = 76f, lockMaxX = 108f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 95.0f,  worldY = -3.30f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 98.5f,  worldY = -4.00f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer,   worldX = 102.0f, worldY = -3.60f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 105.0f, worldY = -4.40f, subStage = 2 }
                    }
                },
                new WaveZoneSpec
                {
                    subStage = 2, triggerX = 118f, lockMinX = 110f, lockMaxX = 142f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 128.0f, worldY = -3.35f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 132.5f, worldY = -4.25f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer,   worldX = 136.0f, worldY = -3.25f, subStage = 2 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 139.0f, worldY = -3.90f, subStage = 2 }
                    }
                },
                // Zone 1-3: Hegang Plaza Elite Wave (148..220)
                new WaveZoneSpec
                {
                    subStage = 3, triggerX = 160f, lockMinX = 152f, lockMaxX = 184f,
                    spawns = new[]
                    {
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 170.0f, worldY = -3.30f, subStage = 3 },
                        new EnemySpawnPoint { enemyId = EnemyId.Delivery, worldX = 174.0f, worldY = -4.35f, subStage = 3 },
                        new EnemySpawnPoint { enemyId = EnemyId.Dancer,   worldX = 177.5f, worldY = -3.70f, subStage = 3 },
                        new EnemySpawnPoint { enemyId = EnemyId.Guard,    worldX = 180.5f, worldY = -4.10f, subStage = 3 }
                    }
                }
            };
            stage.spawnTable = new EnemySpawnPoint[0];

            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/Fonts/SmileySans-Oblique.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            BuildAdaptiveCanvasUi(systemsGo, font, circleSpr, ringSpr, softGlowSpr, additiveVfxMat, party);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Chapter1ProjectBuilder] V21 Scene & Prefabs built cleanly: " + ScenePath);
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
            PlayerSettings.bundleVersion = "21.0.0";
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
                bool isCutscene = path.Contains("/Cutscenes/");
                bool isBottomProp = path.Contains("prop_bell_shrine") || path.Contains("prop_crate")
                                    || path.Contains("prop_hegang_gate")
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
                else if (fname == "vfx_pickup_glint.png")
                {
                    pivot = new Vector2(0.5f, 0.12f);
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
                settings.spriteBorder = border;
                imp.SetTextureSettings(settings);

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.spriteBorder = border;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = isCutscene ? 2048 : 4096;
                imp.SaveAndReimport();
            }
            AssetDatabase.Refresh();
        }

        private static Material CreateOrLoadAdditiveVfxMaterial()
        {
            const string matPath = "Assets/_Game/Art/VFX/Mat_AdditiveVfx.mat";
            Shader sh = Shader.Find("Luo2/AdditiveVfx");
            if (sh == null)
            {
                Debug.LogWarning("[Chapter1ProjectBuilder] Shader Luo2/AdditiveVfx not found; falling back to Sprites/Default.");
                sh = Shader.Find("Sprites/Default");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = sh;
            }
            if (mat.HasProperty("_Intensity")) mat.SetFloat("_Intensity", 1.35f);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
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
            float speed, float jumpVel, Sprite shadowSpr, string anchorJson)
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
                // V16 Integrated Form Support: if LuoHammer 8-frame sheet is imported, use it directly (no cutout arm!)
                string hammerPrefix = "Assets/_Game/Art/Characters/LuoHammer/luohammer";
                Sprite hammerIdle = LoadSprite($"{hammerPrefix}_idle.png");
                if (hammerIdle != null)
                {
                    anim.idleSprite = hammerIdle;
                    anim.runFrames = new[]
                    {
                        LoadSprite($"{hammerPrefix}_run0.png"),
                        LoadSprite($"{hammerPrefix}_run1.png"),
                        LoadSprite($"{hammerPrefix}_run2.png"),
                        LoadSprite($"{hammerPrefix}_run3.png")
                    };
                    anim.attackSprite = LoadSprite($"{hammerPrefix}_attack.png");
                    anim.attack2Sprite = LoadSprite($"{hammerPrefix}_attack2.png");
                    anim.hurtSprite = LoadSprite($"{hammerPrefix}_hurt.png");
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
            ctrl.jumpVelocity = jumpVel;

            string outPath = $"{PrefabDir}/{prefabName}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, outPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateEnemyPrefab(string prefabName, EnemyId id, string folder,
            Sprite shadowSpr, Sprite circleSpr, Sprite ringSpr, Sprite mealBoxSpr, Sprite nailSpr,
            Sprite bellIntactSpr, Sprite bellShatterSpr, Sprite parryGlintSpr, Sprite hellfireOrbSpr, Material additiveVfxMat)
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
            if (id == EnemyId.Guard)
            {
                string brokenPrefix = "Assets/_Game/Art/Characters/GuardBroken/guardbroken";
                Sprite brkIdle = LoadSprite($"{brokenPrefix}_idle.png");
                if (brkIdle != null)
                {
                    anim.altIdleSprite = brkIdle;
                    anim.altRunFrames = new[]
                    {
                        LoadSprite($"{brokenPrefix}_run0.png"),
                        LoadSprite($"{brokenPrefix}_run1.png"),
                        LoadSprite($"{brokenPrefix}_run2.png"),
                        LoadSprite($"{brokenPrefix}_run3.png")
                    };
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
                case EnemyId.Dancer:
                    anim.strideBobHeight = 0.065f;
                    anim.runForwardLeanDeg = 2.5f;
                    anim.strideRateMultiplier = 1.35f;
                    break;
                case EnemyId.Guard:
                    anim.strideBobHeight = 0.03f;
                    anim.runForwardLeanDeg = 2.0f;
                    anim.strideRateMultiplier = 1.20f;
                    break;
                case EnemyId.Delivery:
                    anim.strideBobHeight = 0.05f;
                    anim.runForwardLeanDeg = 6.5f;
                    anim.strideRateMultiplier = 1.35f;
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
            actor.mealBoxSprite = mealBoxSpr;
            actor.nailStuckSprite = nailSpr;
            actor.bellIntactSprite = bellIntactSpr;
            actor.bellShatterSprite = bellShatterSpr;
            actor.parryGlintSprite = parryGlintSpr;
            actor.attackAlertSprite = LoadSprite("Assets/_Game/Art/VFX/vfx_attack_alert.png");
            actor.hellfireOrbSprite = hellfireOrbSpr;
            actor.additiveVfxMaterial = additiveVfxMat;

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

        private static WeaponPickup2D CreateWeaponPickup(string name, WeaponId id, Sprite iconSpr, Sprite glowSpr, Material additiveMat,
            Vector3 pos, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var glowGo = new GameObject("GlowHalo");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, -0.64f, 0f);
            glowGo.transform.localScale = new Vector3(0.68f, 0.56f, 1f);
            var glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = glowSpr;
            if (additiveMat != null) glowSr.sharedMaterial = additiveMat;
            glowSr.color = new Color(1f, 0.86f, 0.36f, 0.38f);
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

        private static CheckpointBell2D CreateCheckpointShrine(string name, int index, Sprite shrineSpr, Sprite glowSpr, Material additiveMat,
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
            haloGo.transform.localScale = Vector3.one * 0.68f;
            var haloSr = haloGo.AddComponent<SpriteRenderer>();
            haloSr.sprite = glowSpr;
            if (additiveMat != null) haloSr.sharedMaterial = additiveMat;
            haloSr.color = new Color(1f, 0.86f, 0.34f, 0f);
            haloSr.sortingOrder = SortingOrder.StageProps - 1;

            var cp = go.AddComponent<CheckpointBell2D>();
            cp.checkpointIndex = index;
            cp.haloRenderer = haloSr;
            return cp;
        }

        private static HegangVillageGate2D CreateCompoundGate(string name, Sprite retractSpr, Sprite barrierArmSpr, Sprite barrierBoxSpr,
            Sprite glowSpr, Material additiveMat, Vector3 pos, Transform parent)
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

            var barrierGo = new GameObject("LockBarrierGlow");
            barrierGo.transform.SetParent(go.transform, false);
            barrierGo.transform.localPosition = new Vector3(-3.15f, 1.48f, 0f);
            barrierGo.transform.localScale = new Vector3(0.28f, 0.20f, 1f);
            var bSr = barrierGo.AddComponent<SpriteRenderer>();
            bSr.sprite = glowSpr;
            if (additiveMat != null) bSr.sharedMaterial = additiveMat;
            bSr.color = new Color(1f, 0.34f, 0.24f, 0.36f);
            bSr.sortingOrder = SortingOrder.StageProps + 7;

            var gate = go.AddComponent<HegangVillageGate2D>();
            gate.gateRenderer = rSr;
            gate.retractableGatePivot = retractGo.transform;
            gate.barrierArmPivot = armGo.transform;
            gate.barrierGlowRenderer = bSr;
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
                MakeEntry(SfxId.CrateBreak, 0.85f, "BreakablesCollectibles/sfx_break_cardboard_break_01.wav"),
                MakeEntry(SfxId.WrenchHit, 0.92f, "Weapons/sfx_pipe_hit_01.wav", "Weapons/sfx_pipe_hit_02.wav", "Weapons/sfx_pipe_hit_03.wav"),
                MakeEntry(SfxId.HammerHit, 0.96f, "Weapons/sfx_roadsign_slam_01.wav", "Weapons/sfx_roadsign_slam_02.wav", "Weapons/sfx_roadsign_slam_03.wav"),
                MakeEntry(SfxId.PistolFire, 0.88f, "Weapons/sfx_pistol_fire_01.wav", "Weapons/sfx_pistol_fire_02.wav"),
                MakeEntry(SfxId.DoorLocked, 0.92f, "Door/sfx_door_locked_rattle_01.wav", "Door/sfx_door_locked_rattle_02.wav"),
                MakeEntry(SfxId.DoorOpen, 0.96f, "Door/sfx_door_creak_open_01.wav", "Door/sfx_door_open_bump_01.wav"),
                MakeEntry(SfxId.GuardRage, 0.95f, "Telegraph/sfx_guard_rage_start_01.wav", "Telegraph/sfx_guard_rage_start_02.wav")
            };
        }

        private static void BuildAdaptiveCanvasUi(GameObject systemsGo, Font font, Sprite circleSpr, Sprite ringSpr, Sprite softGlowSpr, Material additiveVfxMat, HeroPartyDirector party)
        {
            Sprite luoPort = LoadSprite("Assets/_Game/Art/UI/portrait_luo.png");
            Sprite luoRagePort = LoadSprite("Assets/_Game/Art/UI/portrait_luo_rage.png");
            Sprite xiaPort = LoadSprite("Assets/_Game/Art/UI/portrait_xia.png");
            Sprite wuPort = LoadSprite("Assets/_Game/Art/UI/portrait_wushurui.png");
            Sprite tricksterPort = LoadSprite("Assets/_Game/Art/UI/portrait_trickster.png");
            Sprite guardPort = LoadSprite("Assets/_Game/Art/UI/portrait_guard.png");
            Sprite framePanelSpr = LoadSprite("Assets/_Game/Art/UI/ui_frame_panel.png");
            Sprite barBgSpr = LoadSprite("Assets/_Game/Art/UI/ui_bar_bg.png");
            Sprite barFillSpr = LoadSprite("Assets/_Game/Art/UI/ui_bar_fill.png");
            Sprite wpnSlotSpr = LoadSprite("Assets/_Game/Art/UI/ui_slot_weapon.png");
            Sprite touchGlassSpr = LoadSprite("Assets/_Game/Art/UI/ui_touch_glass.png");
            Sprite portFrameSpr = LoadSprite("Assets/_Game/Art/UI/ui_portrait_frame.png");
            Sprite iconFists = LoadSprite("Assets/_Game/Art/UI/icon_fists.png");
            Sprite iconPause = LoadSprite("Assets/_Game/Art/UI/icon_pause.png");
            Sprite iconAtk = LoadSprite("Assets/_Game/Art/UI/icon_atk.png");
            Sprite iconJump = LoadSprite("Assets/_Game/Art/UI/icon_jump.png");
            Sprite iconDash = LoadSprite("Assets/_Game/Art/UI/icon_dash.png");
            Sprite iconSwap = LoadSprite("Assets/_Game/Art/UI/icon_swap.png");
            Sprite iconUlt = LoadSprite("Assets/_Game/Art/UI/icon_ult.png");
            Sprite iconWpn = LoadSprite("Assets/_Game/Art/UI/icon_wpn.png");
            Sprite iconPotion = LoadSprite("Assets/_Game/Art/UI/icon_potion.png");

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
            hud.fistsIconSprite = iconFists;

            // Top-Left Active Hero Cluster (strict 8px grid, chamfered brass bevel frames)
            var topLeft = CreateUiRect("TopLeftParty", hudGo, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(544f, 152f));
            topLeft.pivot = new Vector2(0f, 1f);

            var activePortRoot = CreateUiRect("ActivePortrait", topLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(104f, 104f));
            activePortRoot.pivot = new Vector2(0f, 1f);
            var activePortBg = CreateUiPanel("PortBg", activePortRoot, new Color(0.10f, 0.08f, 0.14f, 0.94f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(94f, 94f));
            activePortBg.pivot = new Vector2(0.5f, 0.5f);
            var activePortImgRt = CreateUiRect("Img", activePortRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90f, 90f));
            activePortImgRt.pivot = new Vector2(0.5f, 0.5f);
            hud.activePortraitImg = activePortImgRt.gameObject.AddComponent<Image>();
            hud.activePortraitImg.sprite = luoPort;
            hud.activePortraitImg.preserveAspect = true;
            hud.activePortraitImg.raycastTarget = false;
            var activeFrameRt = CreateUiRect("BrassFrame", activePortRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var activeFrameImg = activeFrameRt.gameObject.AddComponent<Image>();
            activeFrameImg.sprite = portFrameSpr;
            activeFrameImg.raycastTarget = false;

            hud.activeHeroNameText = CreateUiText("HeroName", topLeft, font, 24, TextAnchor.MiddleLeft, new Color(1f, 0.94f, 0.78f),
                new Vector2(0f, 1f), new Vector2(120f, -2f), new Vector2(280f, 30f));

            var hpBg = CreateBeveledPanel("HpBarBg", topLeft, barBgSpr, Color.white,
                new Vector2(0f, 1f), new Vector2(120f, -36f), new Vector2(288f, 26f), sliced: true);
            var hpGhost = CreateUiPanel("HpGhostFill", hpBg, new Color(1f, 0.96f, 0.88f, 0.85f),
                new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(276f, 16f));
            hpGhost.pivot = new Vector2(0f, 0.5f);
            hud.hpGhostFillImg = hpGhost.GetComponent<Image>();
            hud.hpGhostFillImg.sprite = barFillSpr;
            hud.hpGhostFillImg.type = Image.Type.Filled;
            hud.hpGhostFillImg.fillMethod = Image.FillMethod.Horizontal;

            var hpMain = CreateUiPanel("HpMainFill", hpBg, new Color(0.24f, 0.88f, 0.50f, 1f),
                new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(276f, 16f));
            hpMain.pivot = new Vector2(0f, 0.5f);
            hud.hpFillImg = hpMain.GetComponent<Image>();
            hud.hpFillImg.sprite = barFillSpr;
            hud.hpFillImg.type = Image.Type.Filled;
            hud.hpFillImg.fillMethod = Image.FillMethod.Horizontal;

            var hpNumRt = CreateUiRect("HpNumbers", hpBg, Vector2.zero, Vector2.one, new Vector2(0f, -2f), Vector2.zero);
            hud.hpNumberText = hpNumRt.gameObject.AddComponent<Text>();
            hud.hpNumberText.font = font;
            hud.hpNumberText.fontSize = 15;
            hud.hpNumberText.alignment = TextAnchor.MiddleCenter;
            hud.hpNumberText.color = Color.white;
            hud.hpNumberText.raycastTarget = false;
            var hpOl = hpNumRt.gameObject.AddComponent<Outline>();
            hpOl.effectColor = new Color(0.04f, 0.03f, 0.06f, 0.92f);
            hpOl.effectDistance = new Vector2(1.5f, -1.5f);

            // V15 Single nerfed short-dodge charge bar
            hud.dashChargeImgs = new Image[1];
            var dRt = CreateBeveledPanel("DashPip_0", topLeft, barFillSpr, new Color(0.35f, 0.92f, 1f),
                new Vector2(0f, 1f), new Vector2(120f, -68f), new Vector2(88f, 9f), sliced: false);
            hud.dashChargeImgs[0] = dRt.GetComponent<Image>();

            // Hero Unique Trait Gauge (Red-Hot Rage / Dwarven Forge)
            var traitBg = CreateBeveledPanel("TraitBarBg", topLeft, barBgSpr, Color.white,
                new Vector2(0f, 1f), new Vector2(120f, -84f), new Vector2(248f, 22f), sliced: true);
            var traitFill = CreateUiPanel("TraitFill", traitBg, new Color(0.95f, 0.36f, 0.16f, 1f),
                new Vector2(0f, 0.5f), new Vector2(5f, 0f), new Vector2(238f, 14f));
            traitFill.pivot = new Vector2(0f, 0.5f);
            hud.traitFillImg = traitFill.GetComponent<Image>();
            hud.traitFillImg.sprite = barFillSpr;
            hud.traitFillImg.type = Image.Type.Filled;
            hud.traitFillImg.fillMethod = Image.FillMethod.Horizontal;
            hud.traitBarRoot = traitBg.gameObject;
            var tLblRt = CreateUiRect("TraitLabel", traitBg, Vector2.zero, Vector2.one, new Vector2(0f, -2f), Vector2.zero);
            hud.traitLabelText = tLblRt.gameObject.AddComponent<Text>();
            hud.traitLabelText.font = font;
            hud.traitLabelText.fontSize = 13;
            hud.traitLabelText.alignment = TextAnchor.MiddleCenter;
            hud.traitLabelText.color = Color.white;
            hud.traitLabelText.raycastTarget = false;
            var tOl = tLblRt.gameObject.AddComponent<Outline>();
            tOl.effectColor = new Color(0.04f, 0.03f, 0.06f, 0.92f);
            tOl.effectDistance = new Vector2(1.5f, -1.5f);

            // Shared Ultimate Gauge
            var ultBg = CreateBeveledPanel("UltBarBg", topLeft, barBgSpr, Color.white,
                new Vector2(0f, 1f), new Vector2(120f, -112f), new Vector2(248f, 22f), sliced: true);
            var ultFill = CreateUiPanel("UltFill", ultBg, new Color(0.68f, 0.44f, 0.98f, 1f),
                new Vector2(0f, 0.5f), new Vector2(5f, 0f), new Vector2(238f, 14f));
            ultFill.pivot = new Vector2(0f, 0.5f);
            hud.ultFillImg = ultFill.GetComponent<Image>();
            hud.ultFillImg.sprite = barFillSpr;
            hud.ultFillImg.type = Image.Type.Filled;
            hud.ultFillImg.fillMethod = Image.FillMethod.Horizontal;
            hud.ultBarRoot = ultBg.gameObject;
            var uLblRt = CreateUiRect("UltLabel", ultBg, Vector2.zero, Vector2.one, new Vector2(0f, -2f), Vector2.zero);
            hud.ultLabelText = uLblRt.gameObject.AddComponent<Text>();
            hud.ultLabelText.font = font;
            hud.ultLabelText.fontSize = 13;
            hud.ultLabelText.alignment = TextAnchor.MiddleCenter;
            hud.ultLabelText.color = Color.white;
            hud.ultLabelText.raycastTarget = false;
            var uOl = uLblRt.gameObject.AddComponent<Outline>();
            uOl.effectColor = new Color(0.04f, 0.03f, 0.06f, 0.92f);
            uOl.effectDistance = new Vector2(1.5f, -1.5f);

            // Standby Partner framed socket + diamond Assist pips
            var buddyRoot = CreateUiRect("StandbyPartner", topLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(424f, -12f), new Vector2(76f, 76f));
            buddyRoot.pivot = new Vector2(0f, 1f);
            hud.standbyPartnerRoot = buddyRoot.gameObject;

            var chainRingRt = CreateUiRect("ChainPulseRing", buddyRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f));
            hud.chainPulseBorder = chainRingRt.gameObject.AddComponent<Image>();
            hud.chainPulseBorder.sprite = ringSpr;
            hud.chainPulseBorder.color = new Color(1f, 0.85f, 0.18f, 1f);
            hud.chainPulseBorder.raycastTarget = false;

            var buddyBg = CreateUiPanel("BuddyBg", buddyRoot, new Color(0.10f, 0.08f, 0.14f, 0.92f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));
            buddyBg.pivot = new Vector2(0.5f, 0.5f);

            var buddyImgRt = CreateUiRect("BuddyImg", buddyRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            buddyImgRt.pivot = new Vector2(0.5f, 0.5f);
            hud.standbyPortraitImg = buddyImgRt.gameObject.AddComponent<Image>();
            hud.standbyPortraitImg.sprite = xiaPort;
            hud.standbyPortraitImg.preserveAspect = true;
            hud.standbyPortraitImg.raycastTarget = false;

            var cdRt = CreateUiRect("CooldownSweep", buddyRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hud.swapCooldownOverlay = cdRt.gameObject.AddComponent<Image>();
            hud.swapCooldownOverlay.sprite = circleSpr;
            hud.swapCooldownOverlay.color = new Color(0.05f, 0.05f, 0.08f, 0.72f);
            hud.swapCooldownOverlay.type = Image.Type.Filled;
            hud.swapCooldownOverlay.fillMethod = Image.FillMethod.Radial360;
            hud.swapCooldownOverlay.raycastTarget = false;

            var buddyFrameRt = CreateUiRect("BuddyFrame", buddyRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var buddyFrameImg = buddyFrameRt.gameObject.AddComponent<Image>();
            buddyFrameImg.sprite = portFrameSpr;
            buddyFrameImg.raycastTarget = false;

            hud.assistPointImgs = new Image[CombatTuning.MaxAssistPoints];
            for (int i = 0; i < CombatTuning.MaxAssistPoints; i++)
            {
                var apRt = CreateUiPanel($"AssistPip_{i}", topLeft, new Color(1f, 0.82f, 0.24f),
                    new Vector2(0f, 1f), new Vector2(432f + i * 20f, -96f), new Vector2(12f, 12f));
                apRt.pivot = new Vector2(0.5f, 0.5f);
                apRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
                hud.assistPointImgs[i] = apRt.GetComponent<Image>();
            }

            // Top-Center Sub-Stage Label, Patrol Pill & 9-Sliced Boss HP/Poise Bar
            hud.subStageText = CreateUiText("SubStageLabel", hudGo, font, 20, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.56f),
                new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(680f, 26f));
            hud.subStageText.rectTransform.pivot = new Vector2(0.5f, 1f);
            hud.subStageText.gameObject.SetActive(false);

            var patrolPill = CreateBeveledPanel("PatrolCounterPill", hudGo, barBgSpr, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(260f, 38f), sliced: true);
            patrolPill.pivot = new Vector2(0.5f, 1f);
            hud.patrolCounterRoot = patrolPill.gameObject;
            hud.enemiesLeftText = CreateUiText("EnemiesRemaining", patrolPill, font, 20, TextAnchor.MiddleCenter, new Color(0.98f, 0.95f, 0.86f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(236f, 32f));
            hud.enemiesLeftText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            patrolPill.gameObject.SetActive(false);

            var bossRoot = CreateBeveledPanel("BossHudRoot", hudGo, framePanelSpr, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(560f, 104f), sliced: true);
            bossRoot.pivot = new Vector2(0.5f, 1f);
            hud.bossBarRoot = bossRoot.gameObject;
            var bossNameRt = CreateUiRect("BossName", bossRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-48f, 26f));
            bossNameRt.pivot = new Vector2(0.5f, 1f);
            bossNameRt.anchoredPosition = new Vector2(0f, -18f);
            hud.bossNameText = bossNameRt.gameObject.AddComponent<Text>();
            hud.bossNameText.font = font;
            hud.bossNameText.fontSize = 18;
            hud.bossNameText.alignment = TextAnchor.MiddleCenter;
            hud.bossNameText.color = new Color(1f, 0.86f, 0.34f);
            hud.bossNameText.raycastTarget = false;
            var bnOl = bossNameRt.gameObject.AddComponent<Outline>();
            bnOl.effectColor = new Color(0.04f, 0.03f, 0.06f, 0.92f);
            bnOl.effectDistance = new Vector2(1.5f, -1.5f);

            var bHpBg = CreateBeveledPanel("BossHpBg", bossRoot, barBgSpr, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(516f, 22f), sliced: true);
            bHpBg.pivot = new Vector2(0.5f, 1f);
            var bHpRt = CreateUiPanel("BossHpFill", bHpBg, new Color(0.94f, 0.24f, 0.20f, 1f),
                new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(504f, 14f));
            bHpRt.pivot = new Vector2(0f, 0.5f);
            hud.bossHpFillImg = bHpRt.GetComponent<Image>();
            hud.bossHpFillImg.sprite = barFillSpr;
            hud.bossHpFillImg.type = Image.Type.Filled;
            hud.bossHpFillImg.fillMethod = Image.FillMethod.Horizontal;

            var bPoiseBg = CreateBeveledPanel("BossPoiseBg", bossRoot, barBgSpr, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(516f, 14f), sliced: true);
            bPoiseBg.pivot = new Vector2(0.5f, 1f);
            var bPoiseRt = CreateUiPanel("BossPoiseFill", bPoiseBg, new Color(1f, 0.82f, 0.22f, 1f),
                new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(504f, 7f));
            bPoiseRt.pivot = new Vector2(0f, 0.5f);
            hud.bossPoiseFillImg = bPoiseRt.GetComponent<Image>();
            hud.bossPoiseFillImg.sprite = barFillSpr;
            hud.bossPoiseFillImg.type = Image.Type.Filled;
            hud.bossPoiseFillImg.fillMethod = Image.FillMethod.Horizontal;
            bPoiseBg.gameObject.SetActive(false); // Stun/Poise removed in V16
            bossRoot.gameObject.SetActive(false);

            // Top-Right Clean Weapon Socket (116x116, shows icon_fists when unarmed!) + Glass Pause Button (68x68)
            // NOTE: Messy wrapping HeroMovesetBanner & duplicate bottom HintBanner REMOVED in V7!
            var pauseRt = CreateUiRect("BtnPause", hudGo, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(68f, 68f));
            pauseRt.pivot = new Vector2(1f, 1f);
            var pauseImg = pauseRt.gameObject.AddComponent<Image>();
            pauseImg.sprite = touchGlassSpr;
            pauseImg.color = new Color(0.28f, 0.26f, 0.36f, 0.90f);
            pauseImg.raycastTarget = true;
            var pauseBtn = pauseRt.gameObject.AddComponent<Button>();
            pauseBtn.targetGraphic = pauseImg;
            var pauseIconRt = CreateUiRect("PauseIcon", pauseRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
            pauseIconRt.pivot = new Vector2(0.5f, 0.5f);
            var pauseIconImg = pauseIconRt.gameObject.AddComponent<Image>();
            pauseIconImg.sprite = iconPause;
            pauseIconImg.preserveAspect = true;
            pauseIconImg.raycastTarget = false;
            hud.pauseButton = pauseBtn;

            var wpnSlot = CreateBeveledPanel("SingleWeaponSlot", hudGo, wpnSlotSpr, Color.white,
                new Vector2(1f, 1f), new Vector2(-100f, -16f), new Vector2(116f, 116f), sliced: false);
            wpnSlot.pivot = new Vector2(1f, 1f);
            hud.weaponSlotRoot = wpnSlot.gameObject;
            wpnSlot.gameObject.SetActive(false);

            // V15 Clean Potion Counter Slot next to Pause (visible only once unlocked!)
            var potSlot = CreateBeveledPanel("PotionSlot", hudGo, wpnSlotSpr, Color.white,
                new Vector2(1f, 1f), new Vector2(-100f, -16f), new Vector2(104f, 104f), sliced: false);
            potSlot.pivot = new Vector2(1f, 1f);
            var potSlotImg = potSlot.GetComponent<Image>();
            potSlotImg.raycastTarget = true;
            var potBtn = potSlot.gameObject.AddComponent<Button>();
            potBtn.targetGraphic = potSlotImg;
            hud.potionSlotRoot = potSlot.gameObject;
            hud.potionHudButton = potBtn;

            var potIconRt = CreateUiRect("PotionIcon", potSlot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(58f, 58f));
            potIconRt.pivot = new Vector2(0.5f, 0.5f);
            hud.potionIconImg = potIconRt.gameObject.AddComponent<Image>();
            hud.potionIconImg.sprite = iconPotion;
            hud.potionIconImg.preserveAspect = true;
            hud.potionIconImg.raycastTarget = false;

            hud.potionCountText = CreateUiText("PotionCount", potSlot, font, 16, TextAnchor.LowerCenter, new Color(0.56f, 1f, 0.68f),
                new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(92f, 22f));
            hud.potionCountText.rectTransform.pivot = new Vector2(0.5f, 0f);
            hud.potionCountText.text = "[Q] x3";
            potSlot.gameObject.SetActive(false);

            var wpnIconRt = CreateUiRect("WeaponIcon", wpnSlot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 11f), new Vector2(68f, 68f));
            wpnIconRt.pivot = new Vector2(0.5f, 0.5f);
            hud.weaponIconImg = wpnIconRt.gameObject.AddComponent<Image>();
            hud.weaponIconImg.sprite = iconFists;
            hud.weaponIconImg.preserveAspect = true;
            hud.weaponIconImg.raycastTarget = false;

            hud.weaponNameText = CreateUiText("WeaponName", wpnSlot, font, 14, TextAnchor.LowerCenter, new Color(1f, 0.90f, 0.52f),
                new Vector2(0.5f, 0f), new Vector2(0f, 15f), new Vector2(96f, 20f));
            hud.weaponNameText.rectTransform.pivot = new Vector2(0.5f, 0f);
            hud.weaponNameText.resizeTextForBestFit = true;
            hud.weaponNameText.resizeTextMinSize = 10;
            hud.weaponNameText.resizeTextMaxSize = 14;
            hud.weaponNameText.verticalOverflow = VerticalWrapMode.Truncate;

            var badgeRt = CreateUiPanel("CycleBadge_R", wpnSlot, new Color(0.95f, 0.76f, 0.22f, 0.96f),
                new Vector2(0f, 1f), new Vector2(-6f, 4f), new Vector2(36f, 24f));
            var badgeTxt = CreateUiText("RLabel", badgeRt, font, 14, TextAnchor.MiddleCenter, new Color(0.10f, 0.08f, 0.12f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 22f));
            badgeTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            badgeTxt.text = "[R]";
            hud.weaponCycleBadge = badgeRt.gameObject;

            var ammoRoot = CreateBeveledPanel("AmmoBar", hudGo, barBgSpr, Color.white,
                new Vector2(1f, 1f), new Vector2(-100f, -140f), new Vector2(116f, 30f), sliced: true);
            ammoRoot.pivot = new Vector2(1f, 1f);
            hud.ammoBarRoot = ammoRoot.gameObject;
            hud.ammoCountText = CreateUiText("AmmoText", ammoRoot, font, 16, TextAnchor.MiddleCenter, new Color(0.52f, 0.96f, 1f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104f, 24f));
            hud.ammoCountText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            // Style Rank + Combo Counter + Callout
            hud.styleRankText = CreateUiText("StyleRank", hudGo, font, 76, TextAnchor.MiddleRight, new Color(1f, 0.82f, 0.18f),
                new Vector2(1f, 1f), new Vector2(-24f, -184f), new Vector2(240f, 92f));
            hud.styleRankText.rectTransform.pivot = new Vector2(1f, 1f);

            hud.comboText = CreateUiText("ComboCounter", hudGo, font, 40, TextAnchor.MiddleRight, new Color(1f, 0.88f, 0.36f),
                new Vector2(1f, 1f), new Vector2(-24f, -268f), new Vector2(340f, 52f));
            hud.comboText.rectTransform.pivot = new Vector2(1f, 1f);
            hud.comboText.gameObject.SetActive(false);

            hud.calloutText = CreateUiText("CombatCallout", hudGo, font, 44, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.28f),
                new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(1060f, 64f));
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
            atm.moteSprite = softGlowSpr;
            atm.moteMaterial = additiveVfxMat;
            atm.moteCount = 28;

            // Pooled Crisp Screen-Space Floating Combat Text ("格挡!", "破盾!", damage pops)
            var popRoot = CreateUiRect("FloatingCombatTextRoot", hudGo, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var popMgr = popRoot.gameObject.AddComponent<FloatingCombatText2D>();
            popMgr.containerRect = popRoot;
            popMgr.font = font;

            // Cinematic Letterbox, 9-Sliced RPG Dialogue Banner, Tutorial Card & Parry Freeze Prompt
            var dlgRt = CreateUiRect("DialogueImmersionLayer", safeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dlgView = dlgRt.gameObject.AddComponent<DialogueBannerView>();
            dlgView.luoPortrait = luoPort;
            dlgView.luoRagePortrait = luoRagePort;
            dlgView.xiaPortrait = xiaPort;
            dlgView.wuShuruiPortrait = wuPort;
            dlgView.tricksterPortrait = tricksterPort;
            dlgView.guardPortrait = guardPort;

            var topBar = CreateUiPanel("LetterboxTop", canvasGo.transform, new Color(0.02f, 0.02f, 0.04f, 0.96f),
                new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.sizeDelta = new Vector2(0f, 0f);
            topBar.SetSiblingIndex(1);
            dlgView.topLetterboxBar = topBar;

            var botBar = CreateUiPanel("LetterboxBottom", canvasGo.transform, new Color(0.02f, 0.02f, 0.04f, 0.96f),
                new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            botBar.anchorMin = new Vector2(0f, 0f);
            botBar.anchorMax = new Vector2(1f, 0f);
            botBar.pivot = new Vector2(0.5f, 0f);
            botBar.sizeDelta = new Vector2(0f, 0f);
            botBar.SetSiblingIndex(2);
            dlgView.bottomLetterboxBar = botBar;

            var bossCard = CreateBeveledPanel("BossIntroCard", dlgRt, framePanelSpr, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(900f, 144f), sliced: true);
            bossCard.pivot = new Vector2(0.5f, 0.5f);
            dlgView.bossCardRoot = bossCard.gameObject;
            dlgView.bossCardTitleText = CreateUiText("BossCardTitle", bossCard, font, 48, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.30f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(840f, 62f));
            dlgView.bossCardTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dlgView.bossCardSubText = CreateUiText("BossCardSub", bossCard, font, 23, TextAnchor.MiddleCenter, new Color(0.96f, 0.68f, 0.80f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -32f), new Vector2(820f, 38f));
            dlgView.bossCardSubText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bossCard.gameObject.SetActive(false);

            var tutCard = CreateBeveledPanel("TutorialObjectiveCard", dlgRt, framePanelSpr, Color.white,
                new Vector2(0f, 1f), new Vector2(16f, -134f), new Vector2(448f, 120f), sliced: true);
            tutCard.pivot = new Vector2(0f, 1f);
            dlgView.tutorialCardRoot = tutCard.gameObject;
            dlgView.tutorialTitleText = CreateUiText("TutTitle", tutCard, font, 20, TextAnchor.UpperLeft, new Color(1f, 0.86f, 0.30f),
                new Vector2(0f, 1f), new Vector2(36f, -24f), new Vector2(380f, 26f));
            dlgView.tutorialBodyText = CreateUiText("TutBody", tutCard, font, 17, TextAnchor.UpperLeft, new Color(0.94f, 0.94f, 0.90f),
                new Vector2(0f, 1f), new Vector2(36f, -54f), new Vector2(380f, 52f));
            dlgView.tutorialBodyText.lineSpacing = 1.18f;
            tutCard.gameObject.SetActive(false);

            var tutClickRt = CreateUiRect("TutorialClickCatcher", dlgRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var tutClickImg = tutClickRt.gameObject.AddComponent<Image>();
            tutClickImg.color = new Color(0f, 0f, 0f, 0.08f);
            tutClickImg.raycastTarget = true;
            var tutClickBtn = tutClickRt.gameObject.AddComponent<Button>();
            tutClickBtn.transition = Selectable.Transition.None;
            tutClickRt.gameObject.SetActive(false);
            dlgView.tutorialClickCatcherButton = tutClickBtn;

            var dlgBox = CreateBeveledPanel("RpgDialogueBanner", dlgRt, framePanelSpr, Color.white,
                new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(960f, 124f), sliced: true);
            dlgBox.pivot = new Vector2(0.5f, 0f);
            dlgView.dialogueRoot = dlgBox.gameObject;
            var spkBg = CreateUiRect("SpeakerFrameRoot", dlgBox, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(74f, 0f), new Vector2(82f, 82f));
            spkBg.pivot = new Vector2(0.5f, 0.5f);
            var spkRt = CreateUiRect("SpeakerPortrait", spkBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f));
            spkRt.pivot = new Vector2(0.5f, 0.5f);
            dlgView.speakerPortraitImg = spkRt.gameObject.AddComponent<Image>();
            dlgView.speakerPortraitImg.sprite = luoPort;
            dlgView.speakerPortraitImg.preserveAspect = true;
            dlgView.speakerPortraitImg.raycastTarget = false;
            var spkFrame = CreateUiRect("SpeakerBrassFrame", spkBg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var spkFrameImg = spkFrame.gameObject.AddComponent<Image>();
            spkFrameImg.sprite = portFrameSpr;
            spkFrameImg.raycastTarget = false;

            dlgView.speakerNameText = CreateUiText("SpeakerName", dlgBox, font, 23, TextAnchor.MiddleLeft, new Color(1f, 0.86f, 0.30f),
                new Vector2(0f, 1f), new Vector2(132f, -20f), new Vector2(640f, 28f));
            dlgView.dialogueBodyText = CreateUiText("DialogueBody", dlgBox, font, 20, TextAnchor.UpperLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(132f, -52f), new Vector2(790f, 56f));
            dlgView.dialogueSkipText = CreateUiText("DialogueSkip", dlgBox, font, 15, TextAnchor.LowerRight, new Color(0.80f, 0.84f, 0.92f),
                new Vector2(1f, 0f), new Vector2(-28f, 18f), new Vector2(180f, 22f));
            dlgBox.gameObject.SetActive(false);

            var parryCard = CreateBeveledPanel("InteractiveParryPrompt", dlgRt, framePanelSpr, new Color(1f, 0.94f, 0.82f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(720f, 112f), sliced: true);
            parryCard.pivot = new Vector2(0.5f, 0.5f);
            dlgView.parryPromptRoot = parryCard.gameObject;
            dlgView.parryPromptTitleText = CreateUiText("ParryPromptTitle", parryCard, font, 30, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.22f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(676f, 38f));
            dlgView.parryPromptTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dlgView.parryPromptBodyText = CreateUiText("ParryPromptBody", parryCard, font, 19, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Vector2(676f, 36f));
            dlgView.parryPromptBodyText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            parryCard.gameObject.SetActive(false);

            // Full-screen fade-to-black doorway transition overlay (prevents exterior/interior seam ever showing!)
            var fadeRt = CreateUiRect("ScreenFadeOverlay", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fadeRt.SetAsLastSibling();
            var fadeImg = fadeRt.gameObject.AddComponent<Image>();
            fadeImg.color = new Color(0f, 0f, 0f, 0f);
            fadeImg.raycastTarget = false;
            fadeRt.gameObject.SetActive(false);
            dlgView.screenFadeOverlay = fadeImg;

            // Glass Action Touch Controls Layer (Translucent dark obsidian glass + crisp white comic icons!)
            var touchRoot = CreateUiRect("TouchControlsLayer", safeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var joyZone = CreateUiRect("FloatingJoystickZone", touchRoot, Vector2.zero, new Vector2(0.44f, 0.78f), Vector2.zero, Vector2.zero);
            var joyZoneImg = joyZone.gameObject.AddComponent<Image>();
            joyZoneImg.color = new Color(0f, 0f, 0f, 0.015f);
            joyZoneImg.raycastTarget = true;

            var joyBase = CreateUiRect("JoyBase", touchRoot, Vector2.zero, Vector2.zero, new Vector2(210f, 185f), new Vector2(180f, 180f));
            joyBase.pivot = new Vector2(0.5f, 0.5f);
            var joyBaseImg = joyBase.gameObject.AddComponent<Image>();
            joyBaseImg.sprite = touchGlassSpr;
            joyBaseImg.color = new Color(0.22f, 0.22f, 0.30f, 0.56f);
            joyBaseImg.raycastTarget = false;

            var joyKnob = CreateUiRect("JoyKnob", joyBase, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78f, 78f));
            joyKnob.pivot = new Vector2(0.5f, 0.5f);
            var joyKnobImg = joyKnob.gameObject.AddComponent<Image>();
            joyKnobImg.sprite = touchGlassSpr;
            joyKnobImg.color = new Color(1f, 0.84f, 0.32f, 0.90f);
            joyKnobImg.raycastTarget = false;

            var touchCtrl = joyZone.gameObject.AddComponent<TouchControlsView>();
            touchCtrl.touchLayerRoot = touchRoot.gameObject;
            touchCtrl.joystickZoneRect = joyZone;
            touchCtrl.joyBaseRect = joyBase;
            touchCtrl.joyKnobRect = joyKnob;
            touchCtrl.luoPortrait = luoPort;
            touchCtrl.xiaPortrait = xiaPort;

            touchCtrl.attackPad = CreateTouchPadButton("Pad_Attack", touchRoot, touchGlassSpr, iconAtk, font, "ATK",
                new Vector2(-130f, 130f), 164f, new Color(0.76f, 0.24f, 0.20f, 0.84f), out _);
            var atkChargeRt = CreateUiRect("AttackChargeRing", touchCtrl.attackPad.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(186f, 186f));
            atkChargeRt.pivot = new Vector2(0.5f, 0.5f);
            touchCtrl.attackChargeRing = atkChargeRt.gameObject.AddComponent<Image>();
            touchCtrl.attackChargeRing.sprite = ringSpr;
            touchCtrl.attackChargeRing.color = new Color(1f, 0.88f, 0.22f, 0.96f);
            touchCtrl.attackChargeRing.type = Image.Type.Filled;
            touchCtrl.attackChargeRing.fillMethod = Image.FillMethod.Radial360;
            touchCtrl.attackChargeRing.raycastTarget = false;
            touchCtrl.attackChargeRing.enabled = false;

            touchCtrl.jumpPad = CreateTouchPadButton("Pad_Jump", touchRoot, touchGlassSpr, iconJump, font, "JUMP",
                new Vector2(-312f, 108f), 132f, new Color(0.20f, 0.52f, 0.78f, 0.82f), out _);
            touchCtrl.dashPad = CreateTouchPadButton("Pad_Dash", touchRoot, touchGlassSpr, iconDash, font, "DASH",
                new Vector2(-296f, 260f), 128f, new Color(0.18f, 0.68f, 0.66f, 0.82f), out _);
            touchCtrl.swapPad = CreateTouchPadButton("Pad_Swap", touchRoot, touchGlassSpr, iconSwap, font, "SWAP",
                new Vector2(-116f, 308f), 136f, new Color(0.84f, 0.62f, 0.16f, 0.88f), out touchCtrl.swapLabelText);
            var swapRingRt = CreateUiRect("SwapHighlightRing", touchCtrl.swapPad.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(158f, 158f));
            swapRingRt.pivot = new Vector2(0.5f, 0.5f);
            touchCtrl.swapHighlightRing = swapRingRt.gameObject.AddComponent<Image>();
            touchCtrl.swapHighlightRing.sprite = ringSpr;
            touchCtrl.swapHighlightRing.color = new Color(1f, 0.86f, 0.18f, 0.98f);
            touchCtrl.swapHighlightRing.raycastTarget = false;
            touchCtrl.swapHighlightRing.enabled = false;

            touchCtrl.weaponPad = CreateTouchPadButton("Pad_Weapon", touchRoot, touchGlassSpr, iconWpn, font, "WPN",
                new Vector2(-444f, 200f), 120f, new Color(0.40f, 0.36f, 0.64f, 0.82f), out _);

            touchCtrl.ultPad = CreateTouchPadButton("Pad_Ult", touchRoot, touchGlassSpr, iconUlt, font, "ULT",
                new Vector2(-264f, 404f), 128f, new Color(0.46f, 0.30f, 0.68f, 0.76f), out touchCtrl.ultLabelText);
            var ultRingRt = CreateUiRect("UltReadyRing", touchCtrl.ultPad.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 150f));
            ultRingRt.pivot = new Vector2(0.5f, 0.5f);
            touchCtrl.ultReadyRing = ultRingRt.gameObject.AddComponent<Image>();
            touchCtrl.ultReadyRing.sprite = ringSpr;
            touchCtrl.ultReadyRing.color = new Color(1f, 0.82f, 0.18f, 0.98f);
            touchCtrl.ultReadyRing.raycastTarget = false;
            touchCtrl.ultReadyRing.enabled = false;
            touchCtrl.weaponPad.gameObject.SetActive(false);
            touchCtrl.ultPad.gameObject.SetActive(false);

            touchCtrl.potionPad = CreateTouchPadButton("Pad_Potion", touchRoot, touchGlassSpr, iconPotion, font, "喝药",
                new Vector2(-438f, 188f), 122f, new Color(0.18f, 0.66f, 0.36f, 0.86f), out touchCtrl.potionLabelText);
            touchCtrl.potionPad.gameObject.SetActive(false);

            // Menus (9-sliced brass-bevel comic buttons!)
            var flow = canvasGo.AddComponent<GameFlowUiController>();
            flow.hudRoot = hudGo.gameObject;
            flow.touchControls = touchCtrl;

            var cutView = BuildOpeningCutsceneOverlay(canvasGo.transform, font, framePanelSpr, portFrameSpr,
                luoPort, xiaPort, tricksterPort, guardPort);
            flow.openingCutscene = cutView;

            var titlePnl = CreateModalBackdrop("TitleOverlay", canvasGo.transform, new Color(0.06f, 0.06f, 0.10f, 0.68f));
            flow.titlePanel = titlePnl.gameObject;
            flow.titleMainText = CreateUiText("TitleMain", titlePnl, font, 72, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.30f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 215f), new Vector2(1460f, 96f));
            flow.titleMainText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            flow.titleSubText = CreateUiText("TitleSub", titlePnl, font, 34, TextAnchor.MiddleCenter, new Color(0.92f, 0.90f, 0.84f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 138f), new Vector2(1100f, 50f));
            flow.titleSubText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            flow.startNewButton = CreateMenuButton("BtnStartNew", titlePnl, framePanelSpr, font, "NEW GAME", new Vector2(0.5f, 0.5f),
                new Vector2(0f, 30f), new Vector2(420f, 76f), new Color(1f, 0.66f, 0.44f, 0.98f), out flow.startNewBtnText);
            flow.continueButton = CreateMenuButton("BtnContinue", titlePnl, framePanelSpr, font, "CONTINUE", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -56f), new Vector2(420f, 70f), new Color(0.62f, 0.84f, 1f, 0.96f), out flow.continueBtnText);
            flow.titleSettingsButton = CreateMenuButton("BtnTitleSettings", titlePnl, framePanelSpr, font, "设置", new Vector2(0.5f, 0.5f),
                new Vector2(-108f, -142f), new Vector2(204f, 64f), Color.white, out flow.titleSettingsBtnText);
            flow.titleSaveButton = CreateMenuButton("BtnTitleSaves", titlePnl, framePanelSpr, font, "存档", new Vector2(0.5f, 0.5f),
                new Vector2(108f, -142f), new Vector2(204f, 64f), Color.white, out flow.titleSaveBtnText);
            flow.titleQuitButton = CreateMenuButton("BtnTitleQuit", titlePnl, framePanelSpr, font, "QUIT", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -226f), new Vector2(260f, 60f), new Color(0.82f, 0.80f, 0.88f, 0.94f), out flow.titleQuitBtnText);

            var pausePnl = CreateModalBackdrop("PauseOverlay", canvasGo.transform, new Color(0.05f, 0.05f, 0.09f, 0.78f));
            flow.pausePanel = pausePnl.gameObject;
            flow.pauseTitleText = CreateUiText("PauseTitle", pausePnl, font, 58, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.30f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 195f), new Vector2(600f, 80f));
            flow.pauseTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.resumeButton = CreateMenuButton("BtnResume", pausePnl, framePanelSpr, font, "RESUME", new Vector2(0.5f, 0.5f),
                new Vector2(0f, 82f), new Vector2(390f, 70f), new Color(0.64f, 1f, 0.76f, 0.96f), out flow.resumeBtnText);
            flow.pauseRestartButton = CreateMenuButton("BtnPauseRestart", pausePnl, framePanelSpr, font, "RESTART", new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0f), new Vector2(390f, 66f), new Color(1f, 0.72f, 0.52f, 0.96f), out flow.pauseRestartBtnText);
            flow.pauseSettingsButton = CreateMenuButton("BtnPauseSettings", pausePnl, framePanelSpr, font, "设置", new Vector2(0.5f, 0.5f),
                new Vector2(-102f, -82f), new Vector2(190f, 62f), Color.white, out flow.pauseSettingsBtnText);
            flow.pauseSaveButton = CreateMenuButton("BtnPauseSaves", pausePnl, framePanelSpr, font, "存档", new Vector2(0.5f, 0.5f),
                new Vector2(102f, -82f), new Vector2(190f, 62f), Color.white, out flow.pauseSaveBtnText);
            flow.pauseQuitButton = CreateMenuButton("BtnPauseQuit", pausePnl, framePanelSpr, font, "QUIT", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -165f), new Vector2(280f, 60f), new Color(0.82f, 0.80f, 0.88f, 0.94f), out flow.pauseQuitBtnText);

            // V21 Settings Modal Panel
            var setBackdrop = CreateModalBackdrop("SettingsOverlay", canvasGo.transform, new Color(0.05f, 0.05f, 0.09f, 0.82f));
            flow.settingsPanel = setBackdrop.gameObject;
            var setBox = CreateBeveledPanel("SettingsBox", setBackdrop, framePanelSpr, new Color(0.96f, 0.96f, 1f, 0.98f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 520f), sliced: true);
            setBox.pivot = new Vector2(0.5f, 0.5f);
            flow.settingsTitleText = CreateUiText("SettingsTitle", setBox, font, 44, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.30f),
                new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(560f, 56f));
            flow.settingsTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.bgmVolButton = CreateMenuButton("BtnBgmVol", setBox, framePanelSpr, font, "背景音乐：100%", new Vector2(0.5f, 0.5f),
                new Vector2(0f, 110f), new Vector2(460f, 64f), Color.white, out flow.bgmVolBtnText);
            flow.sfxVolButton = CreateMenuButton("BtnSfxVol", setBox, framePanelSpr, font, "游戏音效：100%", new Vector2(0.5f, 0.5f),
                new Vector2(0f, 34f), new Vector2(460f, 64f), Color.white, out flow.sfxVolBtnText);
            flow.displayModeButton = CreateMenuButton("BtnDisplayMode", setBox, framePanelSpr, font, "显示模式：窗口", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -42f), new Vector2(460f, 64f), Color.white, out flow.displayModeBtnText);
            flow.settingsTouchButton = CreateMenuButton("BtnSettingsTouch", setBox, framePanelSpr, font, "触屏按键：关", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -118f), new Vector2(460f, 64f), Color.white, out flow.settingsTouchBtnText);
            flow.settingsBackButton = CreateMenuButton("BtnSettingsBack", setBox, framePanelSpr, font, "返回", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -200f), new Vector2(260f, 58f), new Color(0.84f, 0.80f, 0.88f, 0.96f), out flow.settingsBackBtnText);
            setBackdrop.gameObject.SetActive(false);

            // V21 3-Slot Save/Load Modal Panel
            var savBackdrop = CreateModalBackdrop("SaveSlotsOverlay", canvasGo.transform, new Color(0.05f, 0.05f, 0.09f, 0.82f));
            flow.saveSlotsPanel = savBackdrop.gameObject;
            var savBox = CreateBeveledPanel("SaveSlotsBox", savBackdrop, framePanelSpr, new Color(0.96f, 0.96f, 1f, 0.98f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 540f), sliced: true);
            savBox.pivot = new Vector2(0.5f, 0.5f);
            flow.saveSlotsTitleText = CreateUiText("SaveSlotsTitle", savBox, font, 44, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.30f),
                new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(680f, 56f));
            flow.saveSlotsTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            flow.slotSummaryTexts = new Text[3];
            flow.slotSaveButtons = new Button[3];
            flow.slotSaveBtnTexts = new Text[3];
            flow.slotLoadButtons = new Button[3];
            flow.slotLoadBtnTexts = new Text[3];
            flow.slotDelButtons = new Button[3];
            flow.slotDelBtnTexts = new Text[3];

            for (int i = 0; i < 3; i++)
            {
                float rowY = 104f - i * 108f;
                var rowBg = CreateBeveledPanel($"SlotRow_{i}", savBox, framePanelSpr, new Color(0.18f, 0.16f, 0.24f, 0.92f),
                    new Vector2(0.5f, 0.5f), new Vector2(0f, rowY), new Vector2(840f, 92f), sliced: true);
                rowBg.pivot = new Vector2(0.5f, 0.5f);

                var sumTxt = CreateUiText($"SlotSummary_{i}", rowBg, font, 21, TextAnchor.MiddleLeft, new Color(0.96f, 0.94f, 0.88f),
                    new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(420f, 64f));
                sumTxt.rectTransform.pivot = new Vector2(0f, 0.5f);
                sumTxt.lineSpacing = 1.22f;
                flow.slotSummaryTexts[i] = sumTxt;

                flow.slotSaveButtons[i] = CreateMenuButton($"BtnSlotSave_{i}", rowBg, framePanelSpr, font, "保存",
                    new Vector2(1f, 0.5f), new Vector2(-288f, 0f), new Vector2(106f, 56f),
                    new Color(0.60f, 0.96f, 0.72f, 0.96f), out flow.slotSaveBtnTexts[i]);
                flow.slotLoadButtons[i] = CreateMenuButton($"BtnSlotLoad_{i}", rowBg, framePanelSpr, font, "读取",
                    new Vector2(1f, 0.5f), new Vector2(-174f, 0f), new Vector2(106f, 56f),
                    new Color(0.62f, 0.84f, 1f, 0.96f), out flow.slotLoadBtnTexts[i]);
                flow.slotDelButtons[i] = CreateMenuButton($"BtnSlotDel_{i}", rowBg, framePanelSpr, font, "删除",
                    new Vector2(1f, 0.5f), new Vector2(-60f, 0f), new Vector2(102f, 56f),
                    new Color(0.96f, 0.56f, 0.52f, 0.94f), out flow.slotDelBtnTexts[i]);
            }

            flow.saveSlotsBackButton = CreateMenuButton("BtnSaveSlotsBack", savBox, framePanelSpr, font, "返回", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -210f), new Vector2(260f, 58f), new Color(0.84f, 0.80f, 0.88f, 0.96f), out flow.saveSlotsBackBtnText);
            savBackdrop.gameObject.SetActive(false);

            var defeatPnl = CreateModalBackdrop("DefeatOverlay", canvasGo.transform, new Color(0.14f, 0.04f, 0.05f, 0.82f));
            flow.defeatPanel = defeatPnl.gameObject;
            flow.defeatTitleText = CreateUiText("DefeatTitle", defeatPnl, font, 62, TextAnchor.MiddleCenter, new Color(1f, 0.38f, 0.35f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(820f, 84f));
            flow.defeatTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.respawnBellButton = CreateMenuButton("BtnRespawnBell", defeatPnl, framePanelSpr, font, "RESPAWN", new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0f), new Vector2(420f, 74f), new Color(1f, 0.84f, 0.52f, 0.96f), out flow.respawnBellBtnText);
            flow.defeatRestartButton = CreateMenuButton("BtnDefeatRestart", defeatPnl, framePanelSpr, font, "RESTART", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -88f), new Vector2(420f, 68f), Color.white, out flow.defeatRestartBtnText);

            var vicPnl = CreateModalBackdrop("VictoryOverlay", canvasGo.transform, new Color(0.06f, 0.08f, 0.14f, 0.84f));
            flow.victoryPanel = vicPnl.gameObject;
            flow.victoryTitleText = CreateUiText("VictoryTitle", vicPnl, font, 64, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.28f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 145f), new Vector2(1100f, 88f));
            flow.victoryTitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.victoryDescText = CreateUiText("VictoryDesc", vicPnl, font, 28, TextAnchor.MiddleCenter, new Color(0.94f, 0.92f, 0.86f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1150f, 150f));
            flow.victoryDescText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flow.victoryReplayButton = CreateMenuButton("BtnVictoryReplay", vicPnl, framePanelSpr, font, "REPLAY", new Vector2(0.5f, 0.5f),
                new Vector2(0f, -130f), new Vector2(420f, 74f), new Color(1f, 0.72f, 0.48f, 0.98f), out flow.victoryReplayBtnText);

            var verifier = systemsGo.AddComponent<AutoSmokeVerifier>();
            verifier.flowUi = flow;
            verifier.touchView = touchCtrl;
        }

        private static OpeningCutsceneView BuildOpeningCutsceneOverlay(Transform canvasTransform, Font font,
            Sprite framePanelSpr, Sprite portFrameSpr, Sprite luoPort, Sprite xiaPort, Sprite tricksterPort, Sprite guardPort)
        {
            var root = CreateUiRect("OpeningCutsceneOverlay", canvasTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.03f, 0.06f, 1f);
            bg.raycastTarget = true;

            var shakeRoot = CreateUiRect("PanelShakeRoot", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cgRt = CreateUiRect("CgImage", shakeRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cgImg = cgRt.gameObject.AddComponent<Image>();
            cgImg.color = Color.white;
            cgImg.preserveAspect = true;
            cgImg.raycastTarget = false;

            var glitchARt = CreateUiRect("GlitchStripA", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 20f));
            glitchARt.pivot = new Vector2(0.5f, 0.5f);
            var glitchA = glitchARt.gameObject.AddComponent<Image>();
            glitchA.color = new Color(0.18f, 0.96f, 1f, 0.30f);
            glitchA.raycastTarget = false;
            glitchA.enabled = false;

            var glitchBRt = CreateUiRect("GlitchStripB", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 16f));
            glitchBRt.pivot = new Vector2(0.5f, 0.5f);
            var glitchB = glitchBRt.gameObject.AddComponent<Image>();
            glitchB.color = new Color(1f, 0.22f, 0.80f, 0.28f);
            glitchB.raycastTarget = false;
            glitchB.enabled = false;

            var flashRt = CreateUiRect("FlashOverlay", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var flashImg = flashRt.gameObject.AddComponent<Image>();
            flashImg.color = new Color(1f, 1f, 1f, 0f);
            flashImg.raycastTarget = false;
            flashImg.enabled = false;

            // Full-screen click-to-advance invisible button behind Skip & Dialogue box text
            var advRt = CreateUiRect("AdvanceClickArea", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var advImg = advRt.gameObject.AddComponent<Image>();
            advImg.color = new Color(0f, 0f, 0f, 0f);
            advImg.raycastTarget = true;
            var advBtn = advRt.gameObject.AddComponent<Button>();
            advBtn.transition = Selectable.Transition.None;

            // Top-left Act badge & progress counter
            var actBadge = CreateBeveledPanel("ActBadge", root, framePanelSpr, new Color(0.18f, 0.14f, 0.26f, 0.92f),
                new Vector2(0f, 1f), new Vector2(36f, -26f), new Vector2(340f, 54f), sliced: true);
            actBadge.pivot = new Vector2(0f, 1f);
            var actTxt = CreateUiText("ActBadgeText", actBadge, font, 21, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.34f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), new Vector2(300f, 34f));
            actTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            var progTxt = CreateUiText("PanelProgress", root, font, 20, TextAnchor.MiddleLeft, new Color(0.90f, 0.92f, 0.98f),
                new Vector2(0f, 1f), new Vector2(392f, -36f), new Vector2(140f, 34f));
            progTxt.rectTransform.pivot = new Vector2(0f, 1f);

            // Top-right Skip Button
            var skipBtn = CreateMenuButton("BtnSkipCutscene", root, framePanelSpr, font, "SKIP >>",
                new Vector2(1f, 1f), new Vector2(-132f, -54f), new Vector2(196f, 58f),
                new Color(0.88f, 0.42f, 0.34f, 0.94f), out Text skipTxt);

            // Bottom 9-slice comic subtitle box (padded >=22px inside sliced 36px brass frame!)
            var dlgPanel = CreateBeveledPanel("CutsceneDialogueBox", root, framePanelSpr, new Color(0.96f, 0.96f, 1f, 0.98f),
                new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(1480f, 184f), sliced: true);
            dlgPanel.pivot = new Vector2(0.5f, 0f);

            var spkFrame = CreateUiRect("SpeakerFrameRoot", dlgPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96f, 0f), new Vector2(116f, 116f));
            spkFrame.pivot = new Vector2(0.5f, 0.5f);
            var spkBg = CreateUiPanel("SpkBg", spkFrame, new Color(0.08f, 0.07f, 0.12f, 0.95f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(104f, 104f));
            spkBg.pivot = new Vector2(0.5f, 0.5f);
            var spkImgRt = CreateUiRect("Portrait", spkFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            spkImgRt.pivot = new Vector2(0.5f, 0.5f);
            var spkImg = spkImgRt.gameObject.AddComponent<Image>();
            spkImg.preserveAspect = true;
            spkImg.raycastTarget = false;
            var spkRingRt = CreateUiRect("Ring", spkFrame, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var spkRing = spkRingRt.gameObject.AddComponent<Image>();
            spkRing.sprite = portFrameSpr;
            spkRing.raycastTarget = false;

            var spkName = CreateUiText("SpeakerName", dlgPanel, font, 28, TextAnchor.MiddleLeft, new Color(1f, 0.86f, 0.34f),
                new Vector2(0f, 1f), new Vector2(174f, -24f), new Vector2(980f, 36f));
            var bodyTxt = CreateUiText("CutsceneBody", dlgPanel, font, 26, TextAnchor.UpperLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(174f, -66f), new Vector2(1240f, 82f));
            bodyTxt.lineSpacing = 1.24f;
            var nextTxt = CreateUiText("ContinuePrompt", dlgPanel, font, 19, TextAnchor.LowerRight, new Color(1f, 0.90f, 0.52f),
                new Vector2(1f, 0f), new Vector2(-34f, 22f), new Vector2(280f, 28f));

            var view = root.gameObject.AddComponent<OpeningCutsceneView>();
            view.overlayRoot = root.gameObject;
            view.panelShakeRoot = shakeRoot;
            view.cgImage = cgImg;
            view.flashOverlay = flashImg;
            view.glitchStripA = glitchA;
            view.glitchStripB = glitchB;
            view.actBadgeText = actTxt;
            view.panelProgressText = progTxt;
            view.advanceButton = advBtn;
            view.skipButton = skipBtn;
            view.skipButtonText = skipTxt;
            view.dialoguePanel = dlgPanel.gameObject;
            view.speakerFrameRoot = spkFrame.gameObject;
            view.speakerPortraitImg = spkImg;
            view.speakerNameText = spkName;
            view.bodyText = bodyTxt;
            view.continuePromptText = nextTxt;
            view.luoPortrait = luoPort;
            view.xiaPortrait = xiaPort;
            view.tricksterPortrait = tricksterPort;
            view.guardPortrait = guardPort;
            view.cgPanels = new[]
            {
                LoadSprite("Assets/_Game/Art/Cutscenes/cg_01_bus_isekai.png"),
                LoadSprite("Assets/_Game/Art/Cutscenes/cg_02_loop_deaths.png"),
                LoadSprite("Assets/_Game/Art/Cutscenes/cg_03_return_home.png"),
                LoadSprite("Assets/_Game/Art/Cutscenes/cg_04_genshin_home.png"),
                LoadSprite("Assets/_Game/Art/Cutscenes/cg_05_transform_glitch.png"),
                LoadSprite("Assets/_Game/Art/Cutscenes/cg_06_hegang_gate.png")
            };

            root.gameObject.SetActive(false);
            return view;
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

        private static RectTransform CreateBeveledPanel(string name, Transform parent, Sprite sprite, Color color,
            Vector2 anchor, Vector2 pos, Vector2 size, bool sliced)
        {
            var rt = CreateUiRect(name, parent, anchor, anchor, pos, size);
            rt.pivot = anchor;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = (sprite != null && sliced) ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static Button CreateMenuButton(string name, Transform parent, Sprite frameSpr, Font font, string label,
            Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor, out Text labelOut)
        {
            var rt = CreateUiRect(name, parent, anchor, anchor, pos, size);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = frameSpr;
            img.type = frameSpr != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            labelOut = CreateUiText("Label", rt, font, 26, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(28f, 12f));
            labelOut.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            labelOut.text = label;
            return btn;
        }

        private static ActionPadButton CreateTouchPadButton(string name, Transform parent, Sprite glassSpr, Sprite iconSpr, Font font,
            string label, Vector2 anchoredFromBottomRight, float diameterPx, Color baseColor, out Text labelOut)
        {
            var rt = CreateUiRect(name, parent, new Vector2(1f, 0f), new Vector2(1f, 0f),
                anchoredFromBottomRight, new Vector2(diameterPx, diameterPx));
            rt.pivot = new Vector2(0.5f, 0.5f);

            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = glassSpr;
            img.color = baseColor;
            img.raycastTarget = true;

            var pad = rt.gameObject.AddComponent<ActionPadButton>();
            pad.backgroundImg = img;
            pad.idleColor = baseColor;
            pad.pressedColor = new Color(1f, 0.88f, 0.30f, 0.98f);

            if (iconSpr != null)
            {
                float iconSize = diameterPx * 0.44f;
                var icRt = CreateUiRect("Icon", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, diameterPx * 0.11f), new Vector2(iconSize, iconSize));
                icRt.pivot = new Vector2(0.5f, 0.5f);
                var icImg = icRt.gameObject.AddComponent<Image>();
                icImg.sprite = iconSpr;
                icImg.preserveAspect = true;
                icImg.color = new Color(1f, 0.98f, 0.92f, 0.95f);
                icImg.raycastTarget = false;
            }

            labelOut = CreateUiText("Label", rt, font, Mathf.RoundToInt(Mathf.Clamp(diameterPx * 0.15f, 17f, 22f)),
                TextAnchor.MiddleCenter, new Color(1f, 0.97f, 0.90f, 0.95f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -diameterPx * 0.25f), new Vector2(diameterPx - 14f, 28f));
            labelOut.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            labelOut.text = label;
            return pad;
        }
    }
}
