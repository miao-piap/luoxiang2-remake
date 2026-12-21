using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    [Serializable]
    public struct EnemySpawnPoint
    {
        public EnemyId enemyId;
        public float worldX;
        public float worldY;
        public int subStage; // 1 = Dusk Block, 2 = Neon Market, 3 = Boss Plaza
    }

    [Serializable]
    public struct WaveZoneSpec
    {
        public int subStage;
        public float triggerX;
        public float lockMinX;
        public float lockMaxX;
        public EnemySpawnPoint[] spawns;
    }

    /// <summary>
    /// V11 Seamless 220-Unit Backtrackable Chapter 1 Director (2.5D XY Belt-Scroller):
    /// - Zone 1-1 (0..74, Dusk Street): Basic Move & Attack + Wrench pickup. Guard reveals Heavy Charge!
    /// - Zone 1-2 (74..148, Neon Night Market): Xia Weisong joins! Unlocks Partner Swap & Gold Parry!
    /// - Zone 1-3 (148..220, Hegang Plaza): Unlocks Trait Gauge; Boss Wu Shurui unlocks Ultimate!
    /// - TRUE FREE BACKTRACKING: whenever no wave lock is active, left boundary ALWAYS opens to x=0!
    /// </summary>
    public enum GateTutorialPhase
    {
        None = 0,
        ApproachGrandpa = 1,
        FightGrandpa = 2,
        FightShieldGuardWait60Hp = 3,
        TeachPotion = 4,
        TeachSwapAndBreakShield = 5,
        Completed = 6
    }

    public sealed class Chapter1StageDirector : MonoBehaviour
    {
        public static Chapter1StageDirector Instance { get; private set; }

        public ParallaxCameraRig2D cameraRig;
        public float fullStageMinX = StreetBounds.EntranceMinX;
        public float fullStageMaxX = StreetBounds.WorldLength;
        public float streetFloorY = StreetBounds.DefaultLaneY;

        public GameObject[] enemyPrefabs; // 0 Dancer, 1 Guard, 2 Delivery, 3 WuShuruiTieflingBoss, 4 GuardGrandpa
        public WaveZoneSpec[] waveZones;
        public EnemySpawnPoint[] spawnTable;
        public float bossTriggerX = 192.0f;
        public float bossSpawnX = 204.0f;

        public WeaponPickup2D[] weaponPickups;
        public CheckpointBell2D[] checkpoints;
        public BreakableProp2D[] breakables;
        public StreetHazard2D[] streetHazards;
        public HegangVillageGate2D entranceGate;

        public int CurrentSubStage { get; private set; } = 1;
        public int TutorialStep { get; private set; }
        public int ActiveWaveIndex { get; private set; } = -1;
        public int ClearedWaveCount { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool IsChapterCleared { get; private set; }
        public bool IsBossActive => ActiveBoss != null && !ActiveBoss.IsDead;
        public EnemyActor2D ActiveBoss { get; private set; }
        public EnemyActor2D GateTutorialGuard { get; private set; }
        public EnemyActor2D TutorialShieldGuard { get; private set; }
        public GateTutorialPhase TutorialPhase { get; private set; } = GateTutorialPhase.None;
        public bool IsGateTutorialActive { get; private set; }
        public bool GateGuardTriggered { get; private set; }
        public bool ShouldProtectXiaForPotionLesson =>
            IsGateTutorialActive && (TutorialPhase == GateTutorialPhase.FightShieldGuardWait60Hp || TutorialPhase == GateTutorialPhase.TeachPotion);
        public bool InExteriorGateZone { get; private set; }
        public bool IsStorySequenceActive { get; private set; }
        public bool PostGateWuIntroPlayed { get; private set; }
        public EnemyActor2D CutsceneWuPuppet => _cutsceneWuPuppet;
        public bool IsEntranceGateOpen => entranceGate == null || !entranceGate.IsLocked;
        public int TotalEnemiesRemaining => _spawnedEnemies.Count;
        public float CurrentMinX => _currentMinX;
        public float CurrentMaxX => _unlockedMaxX;
        public bool IsArenaLocked => _arenaLocked;
        public string CurrentHintKey { get; private set; } = "tut_1_move_pickup";

        public event Action OnChapterVictory;

        private readonly List<EnemyActor2D> _spawnedEnemies = new List<EnemyActor2D>();
        private readonly HashSet<int> _triggeredWaves = new HashSet<int>();
        private bool _bossSpawnedThisStage;
        private bool _guidedParrySlowMoShown;
        private bool _shieldWarnDialogueShown;
        private bool _zone2DialogueShown;
        private bool _zone3DialogueShown;
        private bool _arenaLocked;
        private bool _isTransitioningZone;
        private float _zoneTransitionCooldown;
        private float _unlockedMaxX = StreetBounds.WorldLength;
        private float _currentMinX = 0f;
        private Coroutine _gateTutDialogueRoutine;
        private Coroutine _postGateStoryRoutine;
        private EnemyActor2D _cutsceneWuPuppet;
        private HeroController2D _storyStandbyHero;
        private bool _waitingDialogueDismiss;

        private void Awake()
        {
            Instance = this;
            GameplayUiEvents.OnDialogueDismissed += HandleDialogueDismissed;
        }

        private void OnDestroy()
        {
            GameplayUiEvents.OnDialogueDismissed -= HandleDialogueDismissed;
            CleanupPostGateStory();
            if (HeroPartyDirector.Instance != null)
                HeroPartyDirector.Instance.OnPotionDrunk -= HandlePotionDrunk;
        }

        private void HandleDialogueDismissed()
        {
            _waitingDialogueDismiss = false;
        }

        private void CleanupPostGateStory()
        {
            if (_postGateStoryRoutine != null)
            {
                StopCoroutine(_postGateStoryRoutine);
                _postGateStoryRoutine = null;
            }
            if (_cutsceneWuPuppet != null)
            {
                Destroy(_cutsceneWuPuppet.gameObject);
                _cutsceneWuPuppet = null;
            }
            if (_storyStandbyHero != null)
            {
                _storyStandbyHero.enabled = true;
                var active = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
                if (_storyStandbyHero != active)
                    _storyStandbyHero.gameObject.SetActive(false);
                _storyStandbyHero = null;
            }
            _waitingDialogueDismiss = false;
            IsStorySequenceActive = false;
        }

        private void EnsurePotionSubscription()
        {
            var party = HeroPartyDirector.Instance;
            if (party == null) return;
            party.OnPotionDrunk -= HandlePotionDrunk;
            party.OnPotionDrunk += HandlePotionDrunk;
        }

        public void BeginNewGame()
        {
            SaveService.ResetRunProgress(saveToDisk: true);
            IsChapterCleared = false;
            IsPlaying = true;
            _guidedParrySlowMoShown = false;
            _shieldWarnDialogueShown = false;
            _zone2DialogueShown = false;
            _zone3DialogueShown = false;
            _bossSpawnedThisStage = false;
            _arenaLocked = false;
            TutorialStep = 0;
            _triggeredWaves.Clear();
            ActiveWaveIndex = -1;
            ClearedWaveCount = 0;
            CombatTokenPool.ResetAll();

            if (weaponPickups != null) foreach (var p in weaponPickups) if (p != null) p.ResetForNewRun();
            if (checkpoints != null) foreach (var c in checkpoints) if (c != null) c.ResetForNewRun();
            if (breakables != null) foreach (var b in breakables) if (b != null) b.ResetForNewRun();

            ClearSpawnedEnemies();
            ClearGroundZones();
            EnsurePotionSubscription();
            CleanupPostGateStory();
            PostGateWuIntroPlayed = false;
            if (_gateTutDialogueRoutine != null)
            {
                StopCoroutine(_gateTutDialogueRoutine);
                _gateTutDialogueRoutine = null;
            }
            TutorialShieldGuard = null;
            if (entranceGate != null)
            {
                InExteriorGateZone = true;
                _isTransitioningZone = false;
                _zoneTransitionCooldown = 0f;
                CurrentSubStage = 0;
                entranceGate.ResetLocked();
                _currentMinX = StreetBounds.EntranceMinX;
                _unlockedMaxX = -5.5f;
                ApplyArenaBounds(_currentMinX, _unlockedMaxX, camMaxXOverride: 0.0f);
                HeroPartyDirector.Instance?.ResetForNewRun(new Vector3(-16.8f, StreetBounds.DefaultLaneY, 0f));
                IsGateTutorialActive = true;
                GateGuardTriggered = false;
                TutorialPhase = GateTutorialPhase.ApproachGrandpa;
                GateTutorialGuard = SpawnSingleEnemy(EnemyId.GuardGrandpa, -6.90f, StreetBounds.DefaultLaneY);
                GateTutorialGuard?.SetPacifiedNpc(true, customMaxHp: 70f);
            }
            else
            {
                InExteriorGateZone = false;
                _isTransitioningZone = false;
                _zoneTransitionCooldown = 0f;
                CurrentSubStage = 1;
                _currentMinX = 0f;
                _unlockedMaxX = fullStageMaxX;
                ApplyArenaBounds(_currentMinX, _unlockedMaxX);
                HeroPartyDirector.Instance?.ResetForNewRun(new Vector3(2.4f, StreetBounds.DefaultLaneY, 0f));
                HeroPartyDirector.Instance?.UnlockCombatBasics();
                IsGateTutorialActive = false;
                GateGuardTriggered = true;
                TutorialPhase = GateTutorialPhase.Completed;
                GateTutorialGuard = null;
            }
            cameraRig?.SnapToHero();

            GameFeelDirector.Instance?.SetTutorialPause(false);
            GameFeelDirector.Instance?.SetMenuPause(false);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = true;

            GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo),
                Loc.Get(IsGateTutorialActive ? "dlg_gate_arrive" : "dlg_open_luo"), 4.2f, isMandatory: IsGateTutorialActive);

            CheckZoneAndWaveTriggers();
        }

        public void ContinueFromCheckpoint()
        {
            IsChapterCleared = false;
            IsPlaying = true;
            CombatTokenPool.ResetAll();

            int resumeStage = SaveService.Data.checkpointIndex >= 2 ? 3
                : (SaveService.Data.checkpointIndex == 1 ? 2 : Mathf.Clamp(CurrentSubStage, 1, 3));
            HeroPartyDirector.Instance?.SyncFromSave();
            LoadSubStage(resumeStage, repositionHero: true);

            GameFeelDirector.Instance?.SetMenuPause(false);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = true;
        }

        public SaveSlotEntry CaptureCurrentSlot()
        {
            var party = HeroPartyDirector.Instance;
            var hero = party != null ? party.ActiveHero : null;
            return new SaveSlotEntry
            {
                occupied = true,
                timestamp = DateTime.Now.ToString("MM-dd HH:mm"),
                locationLabel = Loc.Get(InExteriorGateZone ? "loc_gate_out" : "loc_village_in"),
                inExteriorGate = InExteriorGateZone,
                subStage = CurrentSubStage,
                gateOpened = IsEntranceGateOpen,
                activeHeroId = party != null ? (int)party.ActiveHeroId : (int)HeroId.Xia,
                heroX = hero != null ? hero.transform.position.x : 2.4f,
                heroY = hero != null ? hero.transform.position.y : StreetBounds.DefaultLaneY,
                luoHp = party != null ? party.LuoHp : 220f,
                xiaHp = party != null ? party.XiaHp : 180f,
                potionCount = party != null ? party.PotionCount : 3,
                attackUnlocked = party != null && party.AttackAndDodgeUnlocked,
                potionUnlocked = party != null && party.PotionUnlocked,
                swapUnlocked = party != null && party.PartnerSwapUnlocked,
                postGateWuIntroPlayed = PostGateWuIntroPlayed
            };
        }

        public void LoadFromSaveSlot(SaveSlotEntry slot)
        {
            if (slot == null || !slot.occupied) return;
            if (slot.inExteriorGate && !slot.gateOpened)
            {
                BeginNewGame();
                return;
            }

            IsChapterCleared = false;
            IsPlaying = true;
            _arenaLocked = false;
            ActiveWaveIndex = -1;
            ActiveBoss = null;
            _bossSpawnedThisStage = false;
            _isTransitioningZone = false;
            _zoneTransitionCooldown = 0.5f;
            CombatTokenPool.ResetAll();
            ClearSpawnedEnemies();
            ClearGroundZones();
            EnsurePotionSubscription();
            CleanupPostGateStory();
            PostGateWuIntroPlayed = slot.postGateWuIntroPlayed || !slot.inExteriorGate;

            if (_gateTutDialogueRoutine != null)
            {
                StopCoroutine(_gateTutDialogueRoutine);
                _gateTutDialogueRoutine = null;
            }
            IsGateTutorialActive = false;
            GateGuardTriggered = true;
            TutorialPhase = GateTutorialPhase.Completed;
            GateTutorialGuard = null;
            TutorialShieldGuard = null;
            entranceGate?.UnlockAndOpen(silent: true);

            InExteriorGateZone = slot.inExteriorGate;
            CurrentSubStage = slot.inExteriorGate ? 0 : Mathf.Clamp(slot.subStage, 1, 3);
            if (slot.inExteriorGate)
            {
                _currentMinX = StreetBounds.EntranceMinX;
                _unlockedMaxX = -2.2f;
                ApplyArenaBounds(_currentMinX, _unlockedMaxX, camMaxXOverride: 0.0f);
            }
            else
            {
                _currentMinX = 0f;
                _unlockedMaxX = fullStageMaxX;
                ApplyArenaBounds(_currentMinX, _unlockedMaxX);
            }

            _triggeredWaves.Clear();
            if (waveZones != null)
            {
                for (int i = 0; i < waveZones.Length; i++)
                    if (waveZones[i].subStage < CurrentSubStage)
                        _triggeredWaves.Add(i);
            }

            HeroPartyDirector.Instance?.RestoreFromSlot(slot);
            cameraRig?.SnapToHero();

            GameFeelDirector.Instance?.SetTutorialPause(false);
            GameFeelDirector.Instance?.SetMenuPause(false);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = true;
        }

        public void LoadSubStage(int subStage, bool repositionHero)
        {
            CurrentSubStage = Mathf.Clamp(subStage, 1, 3);
            _bossSpawnedThisStage = false;
            ActiveBoss = null;
            _arenaLocked = false;
            ActiveWaveIndex = -1;
            ClearSpawnedEnemies();
            ClearGroundZones();
            CleanupPostGateStory();
            PostGateWuIntroPlayed = true;

            float startX = CurrentSubStage == 1 ? 3.5f : (CurrentSubStage == 2 ? 75.0f : 150.0f);
            InExteriorGateZone = false;
            _isTransitioningZone = false;
            _zoneTransitionCooldown = 0.5f;
            if (CurrentSubStage >= 2)
            {
                IsGateTutorialActive = false;
                GateGuardTriggered = true;
                GateTutorialGuard = null;
                entranceGate?.UnlockAndOpen(silent: true);
            }
            _currentMinX = 0f; // Interior zones strictly clamp left at x=0 (fade to go back outside!)
            _unlockedMaxX = fullStageMaxX;

            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                if (CurrentSubStage >= 1)
                {
                    party.UnlockCombatBasics();
                    party.UnlockPotion();
                    party.UnlockPartnerSwap();
                }
                if (repositionHero)
                    party.RespawnAtCheckpoint(new Vector3(startX, StreetBounds.DefaultLaneY, 0f));
            }

            _triggeredWaves.Clear();
            if (waveZones != null)
            {
                for (int i = 0; i < waveZones.Length; i++)
                    if (waveZones[i].subStage < CurrentSubStage)
                        _triggeredWaves.Add(i);
            }

            ApplyArenaBounds(_currentMinX, _unlockedMaxX);
            cameraRig?.SnapToHero();
        }

        private void ClearSpawnedEnemies()
        {
            for (int i = _spawnedEnemies.Count - 1; i >= 0; i--)
                if (_spawnedEnemies[i] != null) Destroy(_spawnedEnemies[i].gameObject);
            _spawnedEnemies.Clear();
        }

        private static void ClearGroundZones()
        {
            var zones = UnityEngine.Object.FindObjectsByType<StreetGroundHazard2D>(FindObjectsSortMode.None);
            foreach (var z in zones)
                if (z != null) Destroy(z.gameObject);
        }

        private void ApplyArenaBounds(float minX, float maxX, float camMaxXOverride = -9999f)
        {
            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                party.luoHero?.ConfigureBounds(minX + 0.9f, maxX - 0.9f, streetFloorY);
                party.xiaHero?.ConfigureBounds(minX + 0.9f, maxX - 0.9f, streetFloorY);
            }
            cameraRig?.SetStageBounds(minX, camMaxXOverride > -9000f ? camMaxXOverride : maxX);
        }

        private void ActivateWave(int idx)
        {
            if (waveZones == null || idx < 0 || idx >= waveZones.Length) return;
            _triggeredWaves.Add(idx);
            ActiveWaveIndex = idx;
            _arenaLocked = true;

            var wz = waveZones[idx];
            _currentMinX = wz.lockMinX;
            _unlockedMaxX = wz.lockMaxX;
            ApplyArenaBounds(_currentMinX, _unlockedMaxX);

            if (wz.spawns != null)
            {
                foreach (var sp in wz.spawns)
                {
                    float y = (sp.worldY <= StreetBounds.LaneMaxY && sp.worldY >= StreetBounds.LaneMinY)
                        ? sp.worldY : StreetBounds.DefaultLaneY;
                    SpawnSingleEnemy(sp.enemyId, sp.worldX, y);
                }
            }
        }

        public EnemyActor2D SpawnSingleEnemy(EnemyId id, float worldX, float worldY = StreetBounds.DefaultLaneY)
        {
            int prefabIdx = (int)id;
            if (enemyPrefabs == null || prefabIdx < 0 || prefabIdx >= enemyPrefabs.Length || enemyPrefabs[prefabIdx] == null)
                return null;

            float cy = Mathf.Clamp(worldY, StreetBounds.LaneMinY, StreetBounds.LaneMaxY);
            var go = Instantiate(enemyPrefabs[prefabIdx], new Vector3(worldX, cy, 0f), Quaternion.identity, transform);
            go.SetActive(true);
            var actor = go.GetComponent<EnemyActor2D>();
            if (actor != null)
            {
                actor.OnEnteredDaze += HandleEnemyDazed;
                actor.OnDefeated += HandleEnemyDefeated;
                _spawnedEnemies.Add(actor);
            }
            return actor;
        }

        public void SpawnBossEncounter()
        {
            if (_bossSpawnedThisStage) return;
            _bossSpawnedThisStage = true;
            _arenaLocked = true;
            CurrentSubStage = 3;
            _currentMinX = 184.0f;
            _unlockedMaxX = fullStageMaxX;
            ApplyArenaBounds(_currentMinX, _unlockedMaxX);

            ActiveBoss = SpawnSingleEnemy(EnemyId.WuShuruiTieflingBoss, bossSpawnX, StreetBounds.DefaultLaneY);
            if (ActiveBoss != null)
            {
                AudioDirector.Instance?.Play(SfxId.CheckpointBell, 0.05f);
                GameFeelDirector.Instance?.TriggerShake(0.26f, 0.28f);
                cameraRig?.TriggerFocusZoom(-0.55f, 1.4f);
                GameplayUiEvents.EmitBossIntro(
                    Loc.Get("boss_intro_title"),
                    Loc.Get("boss_intro_sub"),
                    Loc.Get("boss_taunt_1"));
            }
        }

        public void SpawnBossReinforcements()
        {
            if (!IsPlaying || IsChapterCleared) return;
            float leftX = Mathf.Max(_currentMinX + 2.5f, bossSpawnX - 11.0f);
            float rightX = Mathf.Min(_unlockedMaxX - 2.0f, bossSpawnX + 4.0f);
            SpawnSingleEnemy(EnemyId.Guard, leftX, -3.25f);
            SpawnSingleEnemy(EnemyId.Guard, rightX, -4.25f);
            HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_boss_summon"), new Color(1f, 0.52f, 0.68f));
        }

        public void TriggerGateGuardEncounter()
        {
            if (GateGuardTriggered || !IsGateTutorialActive) return;
            GateGuardTriggered = true;
            TutorialPhase = GateTutorialPhase.FightGrandpa;

            if (GateTutorialGuard != null)
            {
                GateTutorialGuard.SetPacifiedNpc(false);
                Vector3 gp = GateTutorialGuard.transform.position;
                GameFeelDirector.Instance?.SpawnShockwaveRing(gp + Vector3.up * 1.15f,
                    new Color(0.82f, 0.34f, 1f, 0.92f), 2.8f, 0.32f);
            }
            AudioDirector.Instance?.Play(SfxId.GuardRage, 0.05f);
            GameFeelDirector.Instance?.TriggerShake(0.20f, 0.18f);
            GameplayUiEvents.EmitDialogue(null, Loc.Get("spk_guard"), Loc.Get("dlg_gate_guard_snap"), 1.8f);

            if (_gateTutDialogueRoutine != null) StopCoroutine(_gateTutDialogueRoutine);
            _gateTutDialogueRoutine = StartCoroutine(DelayedGateGuardTutorialTip());
        }

        private IEnumerator DelayedGateGuardTutorialTip()
        {
            yield return new WaitForSeconds(0.9f);
            _gateTutDialogueRoutine = null;
            if (IsGateTutorialActive && TutorialPhase == GateTutorialPhase.FightGrandpa && GateTutorialGuard != null && !GateTutorialGuard.IsDead)
            {
                HeroPartyDirector.Instance?.UnlockCombatBasics();
                GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_gate_guard_tut"), 5.0f, isMandatory: true);
            }
        }

        private void HandlePotionDrunk()
        {
            if (!IsGateTutorialActive || TutorialPhase != GateTutorialPhase.TeachPotion) return;
            TutorialPhase = GateTutorialPhase.TeachSwapAndBreakShield;
            HeroPartyDirector.Instance?.UnlockPartnerSwap();
            GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_teach_swap"), 5.5f, isMandatory: true);
        }

        public void NotifyShieldBlockedHero()
        {
            // Handled via Xia <= 60% HP potion tutorial flow in V15
        }

        public void NotifyShieldBroken()
        {
            if (TutorialStep < 3) TutorialStep = 3;
        }

        public void NotifyEnemyWindupStarted(EnemyActor2D attacker)
        {
            // Parry freeze disabled in V15
        }

        private void HandleEnemyDazed(EnemyActor2D enemy)
        {
            // Chain window disabled in V15
        }

        private void HandleEnemyDefeated(EnemyActor2D enemy)
        {
            _spawnedEnemies.Remove(enemy);
            if (!IsPlaying || IsChapterCleared) return;

            if (IsGateTutorialActive && enemy == GateTutorialGuard)
            {
                GateTutorialGuard = null;
                TutorialStep = 1;
                if (_gateTutDialogueRoutine != null)
                {
                    StopCoroutine(_gateTutDialogueRoutine);
                    _gateTutDialogueRoutine = null;
                }
                // Spawn Riot-Shield Guard right at the gate; gate remains LOCKED until he falls!
                TutorialPhase = GateTutorialPhase.FightShieldGuardWait60Hp;
                _currentMinX = StreetBounds.EntranceMinX;
                _unlockedMaxX = -5.5f;
                ApplyArenaBounds(_currentMinX, _unlockedMaxX, camMaxXOverride: 0.0f);

                TutorialShieldGuard = SpawnSingleEnemy(EnemyId.Guard, -6.20f, StreetBounds.DefaultLaneY);
                if (TutorialShieldGuard != null)
                {
                    TutorialShieldGuard.ConfigureAsTutorialShieldGuard(100f);
                    TutorialShieldGuard.anim?.SetFacing(-1);
                }
                AudioDirector.Instance?.Play(SfxId.GuardRage, -0.05f);
                GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_shield_guard_enter"), 3.8f, isMandatory: true);
                return;
            }

            if (IsGateTutorialActive && enemy == TutorialShieldGuard)
            {
                TutorialShieldGuard = null;
                TutorialPhase = GateTutorialPhase.Completed;
                IsGateTutorialActive = false;
                TutorialStep = 2;
                entranceGate?.UnlockAndOpen();
                _currentMinX = StreetBounds.EntranceMinX;
                _unlockedMaxX = -2.2f;
                ApplyArenaBounds(_currentMinX, _unlockedMaxX, camMaxXOverride: 0.0f);
                HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_gate_open"), new Color(0.45f, 0.96f, 0.65f));
                GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_gate_all_clear"), 3.8f);
                return;
            }

            if (_spawnedEnemies.Count == 0)
            {
                if (_bossSpawnedThisStage)
                {
                    IsChapterCleared = true;
                    IsPlaying = false;
                    OnChapterVictory?.Invoke();
                    return;
                }

                if (_arenaLocked)
                {
                    _arenaLocked = false;
                    ClearedWaveCount++;
                    // TRUE FREE BACKTRACKING inside the village: left wall re-opens to x=0!
                    _currentMinX = 0f;
                    _unlockedMaxX = fullStageMaxX;
                    ApplyArenaBounds(_currentMinX, _unlockedMaxX);
                    HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_go_next"), new Color(0.45f, 0.96f, 0.65f));
                }
            }
        }

        private int FindNextPendingWaveIndex()
        {
            if (waveZones == null) return -1;
            for (int i = 0; i < waveZones.Length; i++)
                if (!_triggeredWaves.Contains(i)) return i;
            return -1;
        }

        private void CheckZoneAndWaveTriggers()
        {
            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero == null) return;
            var party = HeroPartyDirector.Instance;
            float hx = hero.transform.position.x;

            // Seamless atmospheric zone tracking (works walking BOTH forward & backward, NO stage banners!)
            int zone = hx < 0f ? 0 : (hx >= 148f ? 3 : (hx >= 74f ? 2 : 1));
            if (zone != CurrentSubStage)
                CurrentSubStage = zone;

            if (IsGateTutorialActive)
            {
                if (TutorialPhase == GateTutorialPhase.ApproachGrandpa && !GateGuardTriggered && hx >= -10.2f)
                    TriggerGateGuardEncounter();
                if (TutorialPhase == GateTutorialPhase.FightShieldGuardWait60Hp && party != null
                    && party.XiaHp <= party.XiaMaxHp * 0.60f + 0.01f)
                {
                    TutorialPhase = GateTutorialPhase.TeachPotion;
                    party.UnlockPotion();
                    GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_teach_potion"), 5.5f, isMandatory: true);
                }
                return;
            }

            if (IsStorySequenceActive) return;
            if (_arenaLocked) return;

            if (waveZones != null)
            {
                for (int i = 0; i < waveZones.Length; i++)
                {
                    if (_triggeredWaves.Contains(i)) continue;
                    if (hx >= waveZones[i].triggerX)
                    {
                        ActivateWave(i);
                        return;
                    }
                }
            }

            if (!_bossSpawnedThisStage && FindNextPendingWaveIndex() < 0 && hx >= bossTriggerX)
                SpawnBossEncounter();
        }

        private void EnterInteriorVillage()
        {
            InExteriorGateZone = false;
            CurrentSubStage = 1;
            _currentMinX = 0f;
            _unlockedMaxX = fullStageMaxX;
            ApplyArenaBounds(0f, fullStageMaxX);
            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero != null)
            {
                hero.TeleportTo(new Vector3(2.4f, StreetBounds.DefaultLaneY, 0f));
                hero.anim?.SetFacing(1);
            }
            cameraRig?.SnapToHero();
            _isTransitioningZone = false;
            if (!PostGateWuIntroPlayed)
            {
                PostGateWuIntroPlayed = true;
                CleanupPostGateStory();
                _postGateStoryRoutine = StartCoroutine(RunPostGateWuConfrontation());
            }
        }

        private IEnumerator RunPostGateWuConfrontation()
        {
            IsStorySequenceActive = true;
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = false;
            GameplayUiEvents.EmitTutorialCard(false, "", "");

            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                party.FreezeHeroForTutorial();
                var active = party.ActiveHero;
                if (active != null)
                {
                    active.TeleportTo(new Vector3(4.6f, StreetBounds.DefaultLaneY, 0f));
                    active.anim?.SetFacing(1);
                    active.anim?.TickLocomotion(0f, 5f, true, 0.02f);
                }

                var standby = party.StandbyHero;
                if (standby != null && standby != active)
                {
                    _storyStandbyHero = standby;
                    standby.gameObject.SetActive(true);
                    standby.enabled = false;
                    var sRb = standby.GetComponent<Rigidbody2D>();
                    if (sRb != null) sRb.linearVelocity = Vector2.zero;
                    float sy = StreetBounds.DefaultLaneY + 0.22f;
                    standby.transform.position = new Vector3(3.1f, sy, 0f);
                    standby.anim?.SetGroundReferenceY(sy);
                    standby.anim?.SetFacing(1);
                    standby.anim?.TickLocomotion(0f, 5f, true, 0.02f);
                }
            }
            cameraRig?.SnapToHero();

            // Wait for screen fade-in to finish revealing Hegang Village Street
            yield return new WaitForSecondsRealtime(0.34f);

            // Spawn Tiefling Wu Shurui cutscene puppet & walk in from the right
            int wuIdx = (int)EnemyId.WuShuruiTieflingBoss;
            if (enemyPrefabs != null && wuIdx >= 0 && wuIdx < enemyPrefabs.Length && enemyPrefabs[wuIdx] != null)
            {
                var wuGo = Instantiate(enemyPrefabs[wuIdx], new Vector3(15.8f, StreetBounds.DefaultLaneY, 0f), Quaternion.identity, transform);
                wuGo.SetActive(true);
                _cutsceneWuPuppet = wuGo.GetComponent<EnemyActor2D>();
                if (_cutsceneWuPuppet != null)
                {
                    _cutsceneWuPuppet.SetCutscenePuppet(true);
                    _cutsceneWuPuppet.anim?.SetGroundReferenceY(StreetBounds.DefaultLaneY);
                    _cutsceneWuPuppet.anim?.SetFacing(-1);
                }

                float wuX = 15.8f;
                const float stopX = 10.6f;
                while (wuX > stopX && _cutsceneWuPuppet != null)
                {
                    float udt = Time.unscaledDeltaTime;
                    wuX = Mathf.Max(stopX, wuX - 6.2f * udt);
                    _cutsceneWuPuppet.transform.position = new Vector3(wuX, StreetBounds.DefaultLaneY, 0f);
                    _cutsceneWuPuppet.anim?.SetFacing(-1);
                    _cutsceneWuPuppet.anim?.TickLocomotion(-6.2f, 4.0f, true, udt);
                    yield return null;
                }
                _cutsceneWuPuppet?.anim?.TickLocomotion(0f, 4.0f, true, 0.02f);
            }

            yield return new WaitForSecondsRealtime(0.18f);

            // 5-beat mandatory confrontation dialogue (player clicks/presses Space to advance each line)
            yield return ShowMandatoryLineAndWait(null, Loc.Get("spk_tiefling"), Loc.Get("dlg_wu_intro_1"));
            yield return ShowMandatoryLineAndWait(HeroId.Xia, Loc.HeroName(HeroId.Xia), Loc.Get("dlg_wu_intro_2"));
            yield return ShowMandatoryLineAndWait(null, Loc.Get("spk_wushurui"), Loc.Get("dlg_wu_intro_3"));
            yield return ShowMandatoryLineAndWait(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_wu_intro_4"));
            yield return ShowMandatoryLineAndWait(null, Loc.Get("spk_wushurui"), Loc.Get("dlg_wu_intro_5"));

            // Wu turns and sprints off-screen right
            if (_cutsceneWuPuppet != null)
            {
                float wuX = _cutsceneWuPuppet.transform.position.x;
                _cutsceneWuPuppet.anim?.SetFacing(1);
                while (wuX < 21.8f && _cutsceneWuPuppet != null)
                {
                    float udt = Time.unscaledDeltaTime;
                    wuX += 9.2f * udt;
                    _cutsceneWuPuppet.transform.position = new Vector3(wuX, StreetBounds.DefaultLaneY, 0f);
                    _cutsceneWuPuppet.anim?.SetFacing(1);
                    _cutsceneWuPuppet.anim?.TickLocomotion(9.2f, 4.5f, true, udt);
                    yield return null;
                }
                if (_cutsceneWuPuppet != null)
                {
                    Destroy(_cutsceneWuPuppet.gameObject);
                    _cutsceneWuPuppet = null;
                }
            }

            // Restore standby hero & unlock controls
            if (_storyStandbyHero != null)
            {
                _storyStandbyHero.enabled = true;
                var active = party != null ? party.ActiveHero : null;
                if (_storyStandbyHero != active)
                    _storyStandbyHero.gameObject.SetActive(false);
                _storyStandbyHero = null;
            }

            _postGateStoryRoutine = null;
            IsStorySequenceActive = false;
            var feel = GameFeelDirector.Instance;
            if (InputIntentSource.Instance != null && (feel == null || !feel.IsPaused))
                InputIntentSource.Instance.ControlsEnabled = true;

            UpdateTutorialObjectiveCard();
        }

        private IEnumerator ShowMandatoryLineAndWait(HeroId? speakerHero, string speakerName, string body)
        {
            _waitingDialogueDismiss = true;
            GameplayUiEvents.EmitDialogue(speakerHero, speakerName, body, 6.0f, isMandatory: true);
            while (_waitingDialogueDismiss)
                yield return null;
            yield return new WaitForSecondsRealtime(0.08f);
        }

        private void ReturnToExteriorGate()
        {
            InExteriorGateZone = true;
            CurrentSubStage = 0;
            _currentMinX = StreetBounds.EntranceMinX;
            _unlockedMaxX = -2.2f;
            ApplyArenaBounds(_currentMinX, _unlockedMaxX, camMaxXOverride: 0.0f);
            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero != null)
            {
                hero.TeleportTo(new Vector3(-4.8f, StreetBounds.DefaultLaneY, 0f));
                hero.anim?.SetFacing(-1);
            }
            cameraRig?.SnapToHero();
            _isTransitioningZone = false;
        }

        private void Update()
        {
            if (!IsPlaying || IsChapterCleared) return;
            if (_zoneTransitionCooldown > 0f) _zoneTransitionCooldown -= Time.unscaledDeltaTime;

            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (!IsStorySequenceActive && hero != null && !_isTransitioningZone && _zoneTransitionCooldown <= 0f)
            {
                float hx = hero.transform.position.x;
                if (InExteriorGateZone && IsEntranceGateOpen && hx >= -3.8f)
                {
                    _isTransitioningZone = true;
                    _zoneTransitionCooldown = 1.0f;
                    GameplayUiEvents.EmitScreenFadeTransition(0.28f, 0.28f, EnterInteriorVillage);
                    return;
                }
                if (!InExteriorGateZone && !_arenaLocked && hx <= 0.65f)
                {
                    _isTransitioningZone = true;
                    _zoneTransitionCooldown = 1.0f;
                    GameplayUiEvents.EmitScreenFadeTransition(0.28f, 0.28f, ReturnToExteriorGate);
                    return;
                }
            }

            CheckZoneAndWaveTriggers();
            UpdateTutorialObjectiveCard();
        }

        private void UpdateTutorialObjectiveCard()
        {
            if (IsStorySequenceActive || IsChapterCleared)
            {
                GameplayUiEvents.EmitTutorialCard(false, "", "");
                return;
            }

            if (!InExteriorGateZone)
            {
                if (IsBossActive)
                    GameplayUiEvents.EmitTutorialCard(true, Loc.Get("obj_defeat_wu_t"), Loc.Get("obj_defeat_wu_b"));
                else if (PostGateWuIntroPlayed)
                    GameplayUiEvents.EmitTutorialCard(true, Loc.Get("obj_chase_wu_t"), Loc.Get("obj_chase_wu_b"));
                else
                    GameplayUiEvents.EmitTutorialCard(false, "", "");
                return;
            }

            string tKey;
            string bKey;
            if (IsEntranceGateOpen || TutorialPhase == GateTutorialPhase.Completed)
            {
                tKey = "tut_obj_enter_t";
                bKey = "tut_obj_enter_b";
            }
            else
            {
                switch (TutorialPhase)
                {
                    case GateTutorialPhase.ApproachGrandpa:
                        tKey = "tut_obj_approach_t";
                        bKey = "tut_obj_approach_b";
                        break;
                    case GateTutorialPhase.FightGrandpa:
                        tKey = "tut_obj_grandpa_t";
                        bKey = "tut_obj_grandpa_b";
                        break;
                    case GateTutorialPhase.FightShieldGuardWait60Hp:
                        tKey = "tut_obj_shield_wait_t";
                        bKey = "tut_obj_shield_wait_b";
                        break;
                    case GateTutorialPhase.TeachPotion:
                        tKey = "tut_obj_potion_t";
                        bKey = "tut_obj_potion_b";
                        break;
                    case GateTutorialPhase.TeachSwapAndBreakShield:
                        var party = HeroPartyDirector.Instance;
                        if (party != null && party.ActiveHeroId != HeroId.Luo)
                        {
                            tKey = "tut_obj_swap_t";
                            bKey = "tut_obj_swap_b";
                        }
                        else if (TutorialShieldGuard != null && TutorialShieldGuard.ShieldIntact)
                        {
                            tKey = "tut_obj_break_t";
                            bKey = "tut_obj_break_b";
                        }
                        else
                        {
                            tKey = "tut_obj_finish_guard_t";
                            bKey = "tut_obj_finish_guard_b";
                        }
                        break;
                    default:
                        GameplayUiEvents.EmitTutorialCard(false, "", "");
                        return;
                }
            }

            GameplayUiEvents.EmitTutorialCard(true, Loc.Get(tKey), Loc.Get(bKey));
        }
    }
}
