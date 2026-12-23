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

    public enum PostAmbushTutorialPhase
    {
        None = 0,
        LootDialogue = 1,
        PickupCrystals = 2,
        RevealMouseAndOpenShop = 3,
        BuyXiaWind = 4,
        ZhuoJoinStory = 5,
        OpenTeamAndConfigure = 6,
        Completed = 7
    }

    public sealed class Chapter1StageDirector : MonoBehaviour
    {
        public static Chapter1StageDirector Instance { get; private set; }

        public ParallaxCameraRig2D cameraRig;
        public float fullStageMinX = StreetBounds.EntranceMinX;
        public float fullStageMaxX = StreetBounds.WorldLength;
        public float streetFloorY = StreetBounds.DefaultLaneY;

        public GameObject[] enemyPrefabs; // 0 Guard, 1 WuShuruiTieflingBoss, 2 GuardGrandpa
        public WaveZoneSpec[] waveZones;
        public EnemySpawnPoint[] spawnTable;
        public bool allowAutoBossSpawn = false;
        public float bossTriggerX = 192.0f;
        public float bossSpawnX = 204.0f;

        public WeaponPickup2D[] weaponPickups;
        public BreakableProp2D[] breakables;
        public StreetHazard2D[] streetHazards;
        public HegangVillageGate2D entranceGate;

        [Header("V27 Loot Drop Sprites")]
        public Sprite magicCrystalDropSprite;
        public Sprite potionDropSprite;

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
        public bool PostGateAmbushActive { get; private set; }
        public bool PostGateAmbushCleared { get; private set; }
        public bool HasCastLuoSkillInAmbush { get; private set; }
        public PostAmbushTutorialPhase PostAmbushPhase { get; private set; } = PostAmbushTutorialPhase.None;
        public int PostGateAmbushEnemyCount => _spawnedEnemies.Count;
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
        private bool _zhuoJoinStoryPlayed;
        private bool _enteredGateOnce;
        private bool _waitingDialogueDismiss;

        // v49 anti-softlock state.
        // Encounter-critical spawns retry a bounded number of times;
        // if they still fail, the encounter completes by fallback
        // (watchdog / tutorial advance) instead of locking forever.
        private sealed class PendingSpawn
        {
            public EnemyId Id;
            public float X;
            public float Y;
            public int AttemptsLeft;
            public double NextRetryAtRealtime;
            public int Generation;
            public Action<EnemyActor2D> OnSpawned;
            public Action OnFailed;
        }

        private const int SpawnRetryAttempts = 5;
        private const float SpawnRetryIntervalSec = 0.5f;
        private const float EncounterGraceSec = 1.0f;
        private const float ZoneTransitionTimeoutSec = 3.0f;
        private const float DialogueWaitTimeoutSec = 90f;

        private readonly List<PendingSpawn> _pendingSpawns = new List<PendingSpawn>();
        private int _spawnGeneration;
        private bool _gateGuardSpawnPending;
        private bool _shieldGuardSpawnPending;
        private double _encounterGraceUntilRealtime;

        private Action _pendingZoneTransition;
        private int _zoneTransitionGeneration;
        private double _zoneTransitionDeadlineRealtime;

        private void Awake()
        {
            Instance = this;
            GameplayUiEvents.OnDialogueDismissed += HandleDialogueDismissed;
        }

        private void OnDestroy()
        {
            GameplayUiEvents.OnDialogueDismissed -= HandleDialogueDismissed;
            CleanupPostGateStory();
            LootDrop2D.ClearAll();
            if (HeroPartyDirector.Instance != null)
            {
                HeroPartyDirector.Instance.OnPotionDrunk -= HandlePotionDrunk;
                HeroPartyDirector.Instance.OnLuoSkillCast -= HandleLuoSkillCast;
            }
        }

        private void HandleDialogueDismissed()
        {
            _waitingDialogueDismiss = false;
        }

        /// <summary>
        /// Wait for the mandatory dialogue just emitted to be
        /// dismissed, with a hard realtime cap. The banner normally
        /// dismisses (tap/key, or its own 75s cap) and raises the
        /// event; this cap only fires if the event is lost or the
        /// dialogue never appeared, in which case the dialogue is
        /// force-cleared (restoring pause/controls) and the story
        /// sequence proceeds instead of hanging forever.
        /// Caller sets _waitingDialogueDismiss = true BEFORE emitting,
        /// so a synchronous dismiss cannot be missed.
        /// </summary>
        private IEnumerator WaitForDialogueDismissedOrTimeout()
        {
            double deadline = Time.realtimeSinceStartupAsDouble + DialogueWaitTimeoutSec;
            while (_waitingDialogueDismiss && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            if (_waitingDialogueDismiss)
            {
                Debug.LogError("[Chapter1StageDirector] Dialogue dismiss wait timed out; force-clearing dialogue and continuing story sequence.");
                GameplayUiEvents.EmitClearDialogue();
                _waitingDialogueDismiss = false;
            }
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
            party.OnLuoSkillCast -= HandleLuoSkillCast;
            party.OnLuoSkillCast += HandleLuoSkillCast;
        }

        private void HandleLuoSkillCast()
        {
            if (PostGateAmbushActive)
                HasCastLuoSkillInAmbush = true;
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

            // Every mechanism back to its initial state for the new run
            // (gate locked, hazards/breakables restored, pickups per save).
            ResetStageMechanisms(gateOpen: false);

            ClearSpawnedEnemies();
            ClearGroundZones();
            LootDrop2D.ClearAll();
            EnsurePotionSubscription();
            CleanupPostGateStory();
            PostGateWuIntroPlayed = false;
            PostGateAmbushActive = false;
            PostGateAmbushCleared = false;
            HasCastLuoSkillInAmbush = false;
            _zhuoJoinStoryPlayed = false;
            PostAmbushPhase = PostAmbushTutorialPhase.None;
            _enteredGateOnce = false;
            if (_gateTutDialogueRoutine != null)
            {
                StopCoroutine(_gateTutDialogueRoutine);
                _gateTutDialogueRoutine = null;
            }
            TutorialShieldGuard = null;
            if (entranceGate != null)
            {
                InExteriorGateZone = true;
                CancelZoneTransition();
                _zoneTransitionCooldown = 0f;
                CurrentSubStage = 0;
                _currentMinX = StreetBounds.EntranceMinX;
                _unlockedMaxX = -5.5f;
                ApplyArenaBounds(_currentMinX, _unlockedMaxX, camMaxXOverride: 0.0f);
                HeroPartyDirector.Instance?.ResetForNewRun(new Vector3(-16.8f, StreetBounds.DefaultLaneY, 0f));
                IsGateTutorialActive = true;
                GateGuardTriggered = false;
                TutorialPhase = GateTutorialPhase.ApproachGrandpa;
                GateTutorialGuard = null;
                _gateGuardSpawnPending = true;
                SpawnWithRetry(EnemyId.GuardGrandpa, -6.90f, StreetBounds.DefaultLaneY,
                    actor =>
                    {
                        _gateGuardSpawnPending = false;
                        GateTutorialGuard = actor;
                        // If the player already triggered the fight while
                        // the spawn was retrying, he arrives hostile.
                        bool fightStarted = TutorialPhase != GateTutorialPhase.ApproachGrandpa;
                        actor.SetPacifiedNpc(!fightStarted, customMaxHp: 70f);
                    },
                    () =>
                    {
                        _gateGuardSpawnPending = false;
                        AdvanceGateTutorialAfterGrandpaDefeated();
                    });
            }
            else
            {
                InExteriorGateZone = false;
                CancelZoneTransition();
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

            GameFeelDirector.Instance?.ClearAllPauses();
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = true;

            AudioDirector.Instance?.TransitionMusic(MusicState.Explore, 0.8f);
            GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo),
                Loc.Get(IsGateTutorialActive ? "dlg_gate_arrive" : "dlg_open_luo"), 4.2f, voiceKey: IsGateTutorialActive ? "dlg_gate_arrive" : null,
                isMandatory: IsGateTutorialActive);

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

            GameFeelDirector.Instance?.ReleaseMenuPauses();
            AudioDirector.Instance?.TransitionMusic(resumeStage >= 3 ? MusicState.Boss : MusicState.Explore, 0.8f);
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
                zhuoHp = party != null ? party.ZhuoHp : 190f,
                partySlot0 = party != null ? (int)party.PartySlots[0] : (int)CharacterFormId.None,
                partySlot1 = party != null ? (int)party.PartySlots[1] : (int)CharacterFormId.LuoClassic,
                partySlot2 = party != null ? (int)party.PartySlots[2] : 0,
                activeSlotIndex = party != null ? party.ActiveSlotIndex : -1,
                potionCount = party != null ? party.PotionCount : 3,
                attackUnlocked = party != null && party.AttackAndDodgeUnlocked,
                potionUnlocked = party != null && party.PotionUnlocked,
                swapUnlocked = party != null && party.PartnerSwapUnlocked,
                luoSkillUnlocked = party != null && party.LuoSkillUnlocked,
                postGateWuIntroPlayed = PostGateWuIntroPlayed,
                postGateAmbushCleared = PostGateAmbushCleared,
                magicCrystals = party != null ? party.MagicCrystals : 0,
                shopUnlocked = party != null && party.ShopUnlocked,
                xiaWindUnlocked = party != null && party.XiaWindUnlocked,
                teamUnlocked = party != null && party.TeamUnlocked,
                zhuoUnlocked = party != null && party.ZhuoUnlocked,
                zhuoStoryDone = _zhuoJoinStoryPlayed,
                postAmbushTutorialDone = PostAmbushPhase == PostAmbushTutorialPhase.Completed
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
            CancelZoneTransition();
            _zoneTransitionCooldown = 0.5f;
            CombatTokenPool.ResetAll();
            ClearSpawnedEnemies();
            ClearGroundZones();
            LootDrop2D.ClearAll();
            EnsurePotionSubscription();
            CleanupPostGateStory();
            PostGateWuIntroPlayed = slot.postGateWuIntroPlayed || !slot.inExteriorGate;
            PostGateAmbushActive = false;
            HasCastLuoSkillInAmbush = false;
            PostGateAmbushCleared = slot.postGateAmbushCleared || !slot.inExteriorGate;
            _zhuoJoinStoryPlayed = slot.zhuoStoryDone || slot.postAmbushTutorialDone;
            PostAmbushPhase = slot.postAmbushTutorialDone
                ? PostAmbushTutorialPhase.Completed
                : (slot.teamUnlocked ? PostAmbushTutorialPhase.OpenTeamAndConfigure
                    : (slot.shopUnlocked ? PostAmbushTutorialPhase.RevealMouseAndOpenShop : PostAmbushTutorialPhase.None));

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
            // Mechanisms to the loaded state's initial condition: gate
            // open (slot is at/inside an opened gate), hazards and
            // breakables restored, pickups per save.
            ResetStageMechanisms(gateOpen: true);
            GameplayUiEvents.EmitClearDialogue();

            InExteriorGateZone = slot.inExteriorGate;
            _enteredGateOnce = !slot.inExteriorGate;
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
            AudioDirector.Instance?.TransitionMusic(MusicState.Explore, 0.8f);

            GameFeelDirector.Instance?.ClearAllPauses();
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
            LootDrop2D.ClearAll();
            CleanupPostGateStory();
            PostGateWuIntroPlayed = true;
            PostGateAmbushActive = false;
            PostGateAmbushCleared = true;
            HasCastLuoSkillInAmbush = false;
            PostAmbushPhase = PostAmbushTutorialPhase.Completed;

            float startX = CurrentSubStage == 1 ? 3.5f : (CurrentSubStage == 2 ? 75.0f : 150.0f);
            InExteriorGateZone = false;
            CancelZoneTransition();
            _zoneTransitionCooldown = 0.5f;
            IsGateTutorialActive = false;
            GateGuardTriggered = true;
            GateTutorialGuard = null;
            TutorialShieldGuard = null;
            TutorialPhase = GateTutorialPhase.Completed;
            // Interior respawn: the gate behind the hero is open at
            // every sub-stage (previously stage 1 left it in whatever
            // state the last run ended in, which could seal the hero
            // outside on backtrack), and street mechanisms reset.
            ResetStageMechanisms(gateOpen: true);
            GameplayUiEvents.EmitClearDialogue();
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
                    party.UnlockLuoSkill();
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
            // Pending retries belong to the encounter being torn down;
            // the generation bump also invalidates their callbacks.
            _pendingSpawns.Clear();
            _spawnGeneration++;
            _gateGuardSpawnPending = false;
            _shieldGuardSpawnPending = false;
        }

        /// <summary>
        /// Reset every stage mechanism to its initial state for the
        /// entry path being taken (new game / load / continue / debug
        /// jump): gate locked or open, street hazards and breakables
        /// restored, weapon pickups refreshed from save. Previously
        /// hazards were never reset and several entry paths skipped
        /// mechanisms entirely, leaking state across runs.
        /// </summary>
        private void ResetStageMechanisms(bool gateOpen)
        {
            if (weaponPickups != null)
                foreach (var pickup in weaponPickups)
                    if (pickup != null) pickup.RefreshFromSave();
            if (breakables != null)
                foreach (var b in breakables)
                    if (b != null) b.ResetForNewRun();
            if (streetHazards != null)
                foreach (var h in streetHazards)
                    if (h != null) h.ResetForNewRun();
            if (entranceGate != null)
            {
                if (gateOpen) entranceGate.UnlockAndOpen(silent: true);
                else entranceGate.ResetLocked();
            }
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
                party.zhuoHero?.ConfigureBounds(minX + 0.9f, maxX - 0.9f, streetFloorY);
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
            _encounterGraceUntilRealtime = Time.realtimeSinceStartupAsDouble + EncounterGraceSec;

            if (wz.spawns != null)
            {
                foreach (var sp in wz.spawns)
                {
                    float y = (sp.worldY <= StreetBounds.LaneMaxY && sp.worldY >= StreetBounds.LaneMinY)
                        ? sp.worldY : StreetBounds.DefaultLaneY;
                    // Retry, then fallback-complete via the watchdog:
                    // a wave whose spawns all fail must not lock the
                    // arena forever waiting for a defeat event.
                    SpawnWithRetry(sp.enemyId, sp.worldX, y);
                }
            }
        }

        public EnemyActor2D SpawnSingleEnemy(EnemyId id, float worldX, float worldY = StreetBounds.DefaultLaneY)
        {
            int prefabIdx = (int)id;
            if (enemyPrefabs == null || prefabIdx < 0 || prefabIdx >= enemyPrefabs.Length || enemyPrefabs[prefabIdx] == null)
            {
                Debug.LogError($"[Chapter1StageDirector] No enemy prefab for {id} (index {prefabIdx}); spawn failed.");
                return null;
            }

            float cy = Mathf.Clamp(worldY, StreetBounds.LaneMinY, StreetBounds.LaneMaxY);
            var go = Instantiate(enemyPrefabs[prefabIdx], new Vector3(worldX, cy, 0f), Quaternion.identity, transform);
            go.SetActive(true);
            var actor = go.GetComponent<EnemyActor2D>();
            if (actor == null)
            {
                // A prefab without its actor would stand in the street
                // forever, unkillable and untracked. Fail the spawn
                // instead so retry/fallback logic can take over.
                Debug.LogError($"[Chapter1StageDirector] Enemy prefab for {id} has no EnemyActor2D; spawn failed.");
                Destroy(go);
                return null;
            }
            actor.OnEnteredDaze += HandleEnemyDazed;
            actor.OnDefeated += HandleEnemyDefeated;
            _spawnedEnemies.Add(actor);
            return actor;
        }

        /// <summary>
        /// Spawn an encounter-critical enemy with bounded retries.
        /// Success (immediate or retried) runs <paramref name="onSpawned"/>;
        /// exhausting retries runs <paramref name="onFailed"/> so the
        /// encounter can advance by fallback instead of soft-locking.
        /// Pending retries are cancelled by any run reset.
        /// </summary>
        private void SpawnWithRetry(EnemyId id, float worldX, float worldY,
            Action<EnemyActor2D> onSpawned = null, Action onFailed = null)
        {
            var actor = SpawnSingleEnemy(id, worldX, worldY);
            if (actor != null)
            {
                onSpawned?.Invoke(actor);
                return;
            }
            _pendingSpawns.Add(new PendingSpawn
            {
                Id = id,
                X = worldX,
                Y = worldY,
                AttemptsLeft = SpawnRetryAttempts,
                NextRetryAtRealtime = Time.realtimeSinceStartupAsDouble + SpawnRetryIntervalSec,
                Generation = _spawnGeneration,
                OnSpawned = onSpawned,
                OnFailed = onFailed
            });
        }

        private void ProcessPendingSpawns()
        {
            if (_pendingSpawns.Count == 0) return;
            double now = Time.realtimeSinceStartupAsDouble;
            for (int i = _pendingSpawns.Count - 1; i >= 0; i--)
            {
                var pending = _pendingSpawns[i];
                if (pending.Generation != _spawnGeneration)
                {
                    _pendingSpawns.RemoveAt(i);
                    continue;
                }
                if (now < pending.NextRetryAtRealtime) continue;

                var actor = SpawnSingleEnemy(pending.Id, pending.X, pending.Y);
                if (actor != null)
                {
                    _pendingSpawns.RemoveAt(i);
                    pending.OnSpawned?.Invoke(actor);
                }
                else if (--pending.AttemptsLeft <= 0)
                {
                    _pendingSpawns.RemoveAt(i);
                    Debug.LogError($"[Chapter1StageDirector] Spawn of {pending.Id} failed after retries; encounter will advance by fallback.");
                    pending.OnFailed?.Invoke();
                }
                else
                {
                    pending.NextRetryAtRealtime = now + SpawnRetryIntervalSec;
                }
            }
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
            _encounterGraceUntilRealtime = Time.realtimeSinceStartupAsDouble + EncounterGraceSec;

            ActiveBoss = null;
            SpawnWithRetry(EnemyId.WuShuruiTieflingBoss, bossSpawnX, StreetBounds.DefaultLaneY,
                actor =>
                {
                    ActiveBoss = actor;
                    AudioDirector.Instance?.TransitionMusic(MusicState.Boss, 0.7f);
                    AudioDirector.Instance?.Play(SfxId.CheckpointBell, 0.05f);
                    GameFeelDirector.Instance?.TriggerShake(0.26f, 0.28f);
                    cameraRig?.TriggerFocusZoom(-0.55f, 1.4f);
                    GameplayUiEvents.EmitBossIntro(
                        Loc.Get("boss_intro_title"),
                        Loc.Get("boss_intro_sub"),
                        Loc.Get("boss_taunt_1"));
                });
            // If every retry fails, the encounter watchdog completes
            // the chapter by fallback instead of sealing the arena.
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
            }
            AudioDirector.Instance?.TransitionMusic(MusicState.Combat, 0.6f);
            AudioDirector.Instance?.Play(SfxId.GuardRage, 0.05f);
            GameFeelDirector.Instance?.TriggerShake(0.20f, 0.18f);
            GameplayUiEvents.EmitDialogue(null, Loc.Get("spk_guard"), Loc.Get("dlg_gate_guard_snap"), 1.8f, voiceKey: "dlg_gate_guard_snap");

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
                GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_gate_guard_tut"), 5.0f, isMandatory: true, voiceKey: "dlg_gate_guard_tut");
            }
        }

        private void HandlePotionDrunk()
        {
            if (!IsGateTutorialActive || TutorialPhase != GateTutorialPhase.TeachPotion) return;
            TutorialPhase = GateTutorialPhase.TeachSwapAndBreakShield;
            HeroPartyDirector.Instance?.UnlockPartnerSwap();
            GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_teach_swap"), 5.5f, isMandatory: true, voiceKey: "dlg_teach_swap");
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
            PruneSpawnedEnemies();
            if (!IsPlaying || IsChapterCleared) return;

            // V27 Chapter 1 enemy loot drops: 10 Magic Crystals (guaranteed) + 5% Potion chance!
            if (!IsGateTutorialActive && enemy != null && !enemy.IsCutscenePuppet)
            {
                Vector3 dropPos = enemy.transform.position;
                if (magicCrystalDropSprite != null)
                    LootDrop2D.Spawn(LootKind.MagicCrystal, 10, dropPos, magicCrystalDropSprite, transform);
                if (potionDropSprite != null && UnityEngine.Random.value < 0.05f)
                    LootDrop2D.Spawn(LootKind.Potion, 1, dropPos + new Vector3(0.45f, -0.10f, 0f), potionDropSprite, transform);
            }

            if (IsGateTutorialActive && enemy == GateTutorialGuard)
            {
                AdvanceGateTutorialAfterGrandpaDefeated();
                return;
            }

            if (IsGateTutorialActive && enemy == TutorialShieldGuard)
            {
                AdvanceGateTutorialAfterShieldGuardDefeated();
                return;
            }

            CompleteEncounterIfCleared();
        }

        private void PruneSpawnedEnemies()
        {
            _spawnedEnemies.RemoveAll(e => e == null || e.IsDead || e.IsCutscenePuppet);
        }

        /// <summary>
        /// Grandpa is down (or his spawn failed for good): bring in the
        /// riot-shield guard; the gate stays locked until he falls.
        /// </summary>
        private void AdvanceGateTutorialAfterGrandpaDefeated()
        {
            if (!IsGateTutorialActive) return;
            if (TutorialPhase != GateTutorialPhase.ApproachGrandpa
                && TutorialPhase != GateTutorialPhase.FightGrandpa)
                return;
            GateTutorialGuard = null;
            TutorialStep = 1;
            if (_gateTutDialogueRoutine != null)
            {
                StopCoroutine(_gateTutDialogueRoutine);
                _gateTutDialogueRoutine = null;
            }
            TutorialPhase = GateTutorialPhase.FightShieldGuardWait60Hp;
            _currentMinX = StreetBounds.EntranceMinX;
            _unlockedMaxX = -5.5f;
            ApplyArenaBounds(_currentMinX, _unlockedMaxX, camMaxXOverride: 0.0f);

            TutorialShieldGuard = null;
            _shieldGuardSpawnPending = true;
            SpawnWithRetry(EnemyId.Guard, -6.20f, StreetBounds.DefaultLaneY,
                actor =>
                {
                    _shieldGuardSpawnPending = false;
                    TutorialShieldGuard = actor;
                    actor.ConfigureAsTutorialShieldGuard(100f);
                    actor.anim?.SetFacing(-1);
                },
                () =>
                {
                    _shieldGuardSpawnPending = false;
                    AdvanceGateTutorialAfterShieldGuardDefeated();
                });
            AudioDirector.Instance?.Play(SfxId.GuardRage, -0.05f);
            GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_shield_guard_enter"), 3.8f, isMandatory: true, voiceKey: "dlg_shield_guard_enter");
        }

        /// <summary>
        /// Shield guard is down (or his spawn failed for good): the
        /// gate opens and the tutorial completes.
        /// </summary>
        private void AdvanceGateTutorialAfterShieldGuardDefeated()
        {
            if (!IsGateTutorialActive) return;
            TutorialShieldGuard = null;
            TutorialPhase = GateTutorialPhase.Completed;
            IsGateTutorialActive = false;
            TutorialStep = 2;
            entranceGate?.UnlockAndOpen();
            _currentMinX = StreetBounds.EntranceMinX;
            _unlockedMaxX = -2.2f;
            ApplyArenaBounds(_currentMinX, _unlockedMaxX, camMaxXOverride: 0.0f);
            AudioDirector.Instance?.TransitionMusic(MusicState.Explore, 0.8f);
            HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_gate_open"), new Color(0.45f, 0.96f, 0.65f));
            GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_gate_all_clear"), 3.8f, voiceKey: "dlg_gate_all_clear");
        }

        /// <summary>
        /// Single encounter-completion path, driven by defeat events
        /// and by the watchdog. Completion is state-based (no live
        /// tracked enemies, no spawn retries outstanding), so a lost
        /// defeat event or a failed spawn cannot seal an arena.
        /// </summary>
        private void CompleteEncounterIfCleared()
        {
            if (!IsPlaying || IsChapterCleared) return;
            if (_pendingSpawns.Count > 0) return;
            PruneSpawnedEnemies();
            if (_spawnedEnemies.Count > 0) return;

            if (PostGateAmbushActive)
            {
                PostGateAmbushActive = false;
                PostGateAmbushCleared = true;
                _arenaLocked = false;
                _currentMinX = 0f;
                _unlockedMaxX = fullStageMaxX;
                ApplyArenaBounds(_currentMinX, _unlockedMaxX);
                AudioDirector.Instance?.TransitionMusic(MusicState.Explore, 0.9f);
                if (_postGateStoryRoutine != null) StopCoroutine(_postGateStoryRoutine);
                _postGateStoryRoutine = StartCoroutine(StartPostAmbushLootTutorialRoutine());
                return;
            }

            if (_bossSpawnedThisStage)
            {
                IsChapterCleared = true;
                IsPlaying = false;
                _arenaLocked = false;
                OnChapterVictory?.Invoke();
                return;
            }

            if (_arenaLocked)
            {
                _arenaLocked = false;
                ActiveWaveIndex = -1;
                ClearedWaveCount++;
                // TRUE FREE BACKTRACKING inside the village: left wall re-opens to x=0!
                _currentMinX = 0f;
                _unlockedMaxX = fullStageMaxX;
                ApplyArenaBounds(_currentMinX, _unlockedMaxX);
                AudioDirector.Instance?.TransitionMusic(MusicState.Explore, 0.9f);
                HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_go_next"), new Color(0.45f, 0.96f, 0.65f));
            }
        }

        /// <summary>
        /// Watchdog for every state that waits on enemies: gate
        /// tutorial guards, wave arena, ambush and boss. If the awaited
        /// enemies are gone without a defeat event (spawn failure,
        /// external destroy, lost event), advance by fallback. Story
        /// sequences and the post-lock grace period are respected so
        /// this never fires mid-dialogue or before spawns register.
        /// </summary>
        private void WatchdogStuckEncounters()
        {
            if (!IsPlaying || IsChapterCleared) return;

            if (IsGateTutorialActive)
            {
                if ((TutorialPhase == GateTutorialPhase.ApproachGrandpa
                     || TutorialPhase == GateTutorialPhase.FightGrandpa)
                    && GateTutorialGuard == null && !_gateGuardSpawnPending)
                {
                    Debug.LogError("[Chapter1StageDirector] Gate tutorial guard missing; advancing tutorial by fallback.");
                    AdvanceGateTutorialAfterGrandpaDefeated();
                }
                else if ((TutorialPhase == GateTutorialPhase.FightShieldGuardWait60Hp
                          || TutorialPhase == GateTutorialPhase.TeachPotion
                          || TutorialPhase == GateTutorialPhase.TeachSwapAndBreakShield)
                         && TutorialShieldGuard == null && !_shieldGuardSpawnPending)
                {
                    Debug.LogError("[Chapter1StageDirector] Tutorial shield guard missing; opening gate by fallback.");
                    AdvanceGateTutorialAfterShieldGuardDefeated();
                }
                return;
            }

            if (IsStorySequenceActive) return;
            if (!PostGateAmbushActive && !_bossSpawnedThisStage && !_arenaLocked) return;
            if (Time.realtimeSinceStartupAsDouble < _encounterGraceUntilRealtime) return;
            CompleteEncounterIfCleared();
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
                    GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_teach_potion"), 5.5f, isMandatory: true, voiceKey: "dlg_teach_potion");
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

            if (allowAutoBossSpawn && !_bossSpawnedThisStage && FindNextPendingWaveIndex() < 0 && hx >= bossTriggerX)
                SpawnBossEncounter();
        }

        private void EnterInteriorVillage()
        {
            _enteredGateOnce = true;
            InExteriorGateZone = false;
            CurrentSubStage = 1;
            _currentMinX = 0f;
            _unlockedMaxX = fullStageMaxX;
            ApplyArenaBounds(0f, fullStageMaxX);
            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero != null)
            {
                hero.TeleportTo(new Vector3(3.2f, StreetBounds.DefaultLaneY, 0f));
                hero.anim?.SetFacing(1);
            }
            cameraRig?.SnapToHero();
            if (!PostGateWuIntroPlayed)
            {
                PostGateWuIntroPlayed = true;
                IsStorySequenceActive = true;
                if (InputIntentSource.Instance != null)
                    InputIntentSource.Instance.ControlsEnabled = false;
                GameplayUiEvents.EmitTutorialCard(false, "", "");
                GameplayUiEvents.EmitClearDialogue();
                if (_postGateStoryRoutine != null) StopCoroutine(_postGateStoryRoutine);
                _postGateStoryRoutine = StartCoroutine(RunPreCgWuWalkInRoutine());
            }
        }

        private IEnumerator RunPreCgWuWalkInRoutine()
        {
            var party = HeroPartyDirector.Instance;
            var activeHero = party != null ? party.ActiveHero : null;
            if (activeHero != null)
            {
                activeHero.TeleportTo(new Vector3(4.2f, StreetBounds.DefaultLaneY, 0f));
                activeHero.anim?.SetFacing(1);
            }
            if (party != null)
            {
                _storyStandbyHero = party.ActiveHeroId == HeroId.Xia ? party.luoHero : party.xiaHero;
                if (_storyStandbyHero != null)
                {
                    _storyStandbyHero.gameObject.SetActive(true);
                    _storyStandbyHero.enabled = false;
                    _storyStandbyHero.TeleportTo(new Vector3(2.7f, StreetBounds.DefaultLaneY + 0.22f, 0f));
                    _storyStandbyHero.anim?.SetFacing(1);
                }
            }
            cameraRig?.SnapToHero();

            // Wait for screen fade-in to reveal both heroes standing inside the empty village street
            float waitFade = 0f;
            while (waitFade < 0.34f)
            {
                waitFade += Time.unscaledDeltaTime;
                yield return null;
            }

            // Spawn Wu Shurui live puppet and walk him in from the right before the anime CG begins
            _cutsceneWuPuppet = SpawnSingleEnemy(EnemyId.WuShuruiTieflingBoss, 15.8f, StreetBounds.DefaultLaneY);
            if (_cutsceneWuPuppet != null)
            {
                _spawnedEnemies.Remove(_cutsceneWuPuppet);
                _cutsceneWuPuppet.SetCutscenePuppet(true);
                _cutsceneWuPuppet.anim?.SetFacing(-1);

                const float targetX = 10.6f;
                const float walkSpeed = 6.2f;
                while (_cutsceneWuPuppet != null && _cutsceneWuPuppet.transform.position.x > targetX)
                {
                    float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                    Vector3 p = _cutsceneWuPuppet.transform.position;
                    p.x = Mathf.Max(targetX, p.x - walkSpeed * dt);
                    _cutsceneWuPuppet.transform.position = p;
                    _cutsceneWuPuppet.anim?.TickLocomotion(-walkSpeed, walkSpeed, grounded: true, dt: dt);
                    yield return null;
                }
                float pauseT = 0f;
                while (pauseT < 0.26f)
                {
                    float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                    pauseT += dt;
                    _cutsceneWuPuppet?.anim?.TickLocomotion(0f, walkSpeed, grounded: true, dt: dt);
                    yield return null;
                }
            }

            _postGateStoryRoutine = null;
            GameplayUiEvents.EmitPlayStoryCutscene("post_gate_wu", OnPostGateWuCutsceneFinished);
        }

        private void OnPostGateWuCutsceneFinished()
        {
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

            if (!PostGateAmbushCleared && !PostGateAmbushActive)
            {
                IsStorySequenceActive = true;
                if (_postGateStoryRoutine != null) StopCoroutine(_postGateStoryRoutine);
                _postGateStoryRoutine = StartCoroutine(StartPostGateAmbushRoutine());
                return;
            }

            IsStorySequenceActive = false;
            var feel = GameFeelDirector.Instance;
            if (InputIntentSource.Instance != null && (feel == null || !feel.IsPaused))
                InputIntentSource.Instance.ControlsEnabled = true;
            UpdateTutorialObjectiveCard();
        }

        private IEnumerator StartPostGateAmbushRoutine()
        {
            var party = HeroPartyDirector.Instance;
            party?.EnsureHeroActiveForTutorial(HeroId.Luo);
            var luo = party != null ? party.ActiveHero : null;
            if (luo != null)
            {
                luo.TeleportTo(new Vector3(4.2f, StreetBounds.DefaultLaneY, 0f));
                luo.anim?.SetFacing(1);
            }
            cameraRig?.SnapToHero();

            _arenaLocked = true;
            _currentMinX = 0f;
            _unlockedMaxX = 22.0f;
            ApplyArenaBounds(_currentMinX, _unlockedMaxX);
            _encounterGraceUntilRealtime = Time.realtimeSinceStartupAsDouble + EncounterGraceSec;
            PostGateAmbushActive = true;
            HasCastLuoSkillInAmbush = false;

            // Spawn 6 GuardGrandpa + 4 Riot-Shield Guard confronting Luo Xiang on-screen (x in [9.8..17.3])
            // With retries; if every spawn fails the watchdog completes
            // the ambush by fallback once the dialogue sequence ends.
            (float x, float y)[] grandpaSpots =
            {
                (9.8f, -3.28f), (10.6f, -3.95f), (10.1f, -4.58f),
                (12.2f, -3.38f), (12.9f, -4.08f), (12.4f, -4.64f)
            };
            foreach (var sp in grandpaSpots)
                SpawnWithRetry(EnemyId.GuardGrandpa, sp.x, sp.y,
                    e => e.anim?.SetFacing(-1));

            (float x, float y)[] guardSpots =
            {
                (14.6f, -3.30f), (15.5f, -3.92f), (16.4f, -4.56f), (17.3f, -3.65f)
            };
            foreach (var sp in guardSpots)
                SpawnWithRetry(EnemyId.Guard, sp.x, sp.y,
                    e => e.anim?.SetFacing(-1));

            AudioDirector.Instance?.TransitionMusic(MusicState.Combat, 0.7f);

            float waitReveal = 0f;
            while (waitReveal < 0.22f)
            {
                waitReveal += Time.unscaledDeltaTime;
                yield return null;
            }

            _waitingDialogueDismiss = true;
            GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_ambush_luo"), 6.0f, isMandatory: true, voiceKey: "dlg_ambush_luo");
            yield return WaitForDialogueDismissedOrTimeout();

            party?.UnlockLuoSkill();

            _waitingDialogueDismiss = true;
            GameplayUiEvents.EmitDialogue(HeroId.Xia, Loc.HeroName(HeroId.Xia), Loc.Get("dlg_ambush_xia"), 6.0f, isMandatory: true, voiceKey: "dlg_ambush_xia");
            yield return WaitForDialogueDismissedOrTimeout();

            _postGateStoryRoutine = null;
            IsStorySequenceActive = false;
            var feel = GameFeelDirector.Instance;
            if (InputIntentSource.Instance != null && (feel == null || !feel.IsPaused))
                InputIntentSource.Instance.ControlsEnabled = true;
            UpdateTutorialObjectiveCard();
        }

        private IEnumerator StartPostAmbushLootTutorialRoutine()
        {
            IsStorySequenceActive = true;
            PostAmbushPhase = PostAmbushTutorialPhase.LootDialogue;
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = false;
            GameplayUiEvents.EmitTutorialCard(false, "", "");

            // Wait in scaled time so all defeated enemies finish fleeing/fading out and crystals settle
            yield return new WaitForSeconds(0.95f);

            (HeroId hero, string key)[] lines =
            {
                (HeroId.Xia, "dlg_post_ambush_1"),
                (HeroId.Luo, "dlg_post_ambush_2"),
                (HeroId.Xia, "dlg_post_ambush_3"),
                (HeroId.Luo, "dlg_post_ambush_4")
            };

            foreach (var ln in lines)
            {
                _waitingDialogueDismiss = true;
                GameplayUiEvents.EmitDialogue(ln.hero, Loc.HeroName(ln.hero), Loc.Get(ln.key), 6.0f, isMandatory: true, voiceKey: ln.key);
                yield return WaitForDialogueDismissedOrTimeout();
            }

            _postGateStoryRoutine = null;
            IsStorySequenceActive = false;
            var feel = GameFeelDirector.Instance;
            if (InputIntentSource.Instance != null && (feel == null || !feel.IsPaused))
                InputIntentSource.Instance.ControlsEnabled = true;

            var party = HeroPartyDirector.Instance;
            if (party != null && party.MagicCrystals >= 100)
            {
                PostAmbushPhase = PostAmbushTutorialPhase.RevealMouseAndOpenShop;
                party.UnlockShop();
                party.NotifyCallout(Loc.Get("call_shop_alt_hint"), new Color(0.95f, 0.86f, 0.44f));
            }
            else
            {
                PostAmbushPhase = PostAmbushTutorialPhase.PickupCrystals;
            }
            UpdateTutorialObjectiveCard();
        }

        public void NotifyShopOpened()
        {
            if (PostAmbushPhase == PostAmbushTutorialPhase.RevealMouseAndOpenShop)
            {
                PostAmbushPhase = PostAmbushTutorialPhase.BuyXiaWind;
                UpdateTutorialObjectiveCard();
            }
        }

        public void NotifyShopClosed()
        {
            var party = HeroPartyDirector.Instance;
            if (party != null && party.XiaWindUnlocked && !_zhuoJoinStoryPlayed && !InExteriorGateZone)
            {
                _zhuoJoinStoryPlayed = true;
                if (_postGateStoryRoutine != null) StopCoroutine(_postGateStoryRoutine);
                _postGateStoryRoutine = StartCoroutine(StartZhuoJoinStoryRoutine());
            }
        }

        private IEnumerator StartZhuoJoinStoryRoutine()
        {
            IsStorySequenceActive = true;
            PostAmbushPhase = PostAmbushTutorialPhase.ZhuoJoinStory;
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = false;
            GameplayUiEvents.EmitTutorialCard(false, "", "");

            var party = HeroPartyDirector.Instance;
            var activeHero = party != null ? party.ActiveHero : null;
            float baseX = activeHero != null ? Mathf.Clamp(activeHero.transform.position.x, 2.5f, 10.5f) : 4.2f;
            if (activeHero != null)
            {
                activeHero.TeleportTo(new Vector3(baseX, StreetBounds.DefaultLaneY, 0f));
                activeHero.anim?.SetFacing(1);
            }
            cameraRig?.SnapToHero();

            // Temporarily bring Zhuo puppet in from the right!
            HeroController2D zhuoPuppet = party != null ? party.zhuoHero : null;
            if (zhuoPuppet != null && zhuoPuppet != activeHero)
            {
                zhuoPuppet.gameObject.SetActive(true);
                zhuoPuppet.enabled = false;
                float startX = baseX + 10.2f;
                float targetX = baseX + 4.4f;
                zhuoPuppet.TeleportTo(new Vector3(startX, StreetBounds.DefaultLaneY, 0f));
                zhuoPuppet.anim?.SetFacing(-1);

                const float walkSpeed = 7.4f;
                while (zhuoPuppet.transform.position.x > targetX)
                {
                    float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                    Vector3 p = zhuoPuppet.transform.position;
                    p.x = Mathf.Max(targetX, p.x - walkSpeed * dt);
                    zhuoPuppet.transform.position = p;
                    zhuoPuppet.anim?.TickLocomotion(-walkSpeed, walkSpeed, grounded: true, dt: dt);
                    yield return null;
                }
                float pauseT = 0f;
                while (pauseT < 0.20f)
                {
                    float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                    pauseT += dt;
                    zhuoPuppet.anim?.TickLocomotion(0f, walkSpeed, grounded: true, dt: dt);
                    yield return null;
                }
            }

            (HeroId hero, string key)[] lines =
            {
                (HeroId.Zhuo, "dlg_zhuo_join_1"),
                (HeroId.Xia,  "dlg_zhuo_join_2"),
                (HeroId.Zhuo, "dlg_zhuo_join_3"),
                (HeroId.Luo,  "dlg_zhuo_join_4")
            };
            foreach (var ln in lines)
            {
                _waitingDialogueDismiss = true;
                GameplayUiEvents.EmitDialogue(ln.hero, Loc.HeroName(ln.hero), Loc.Get(ln.key), 6.0f, isMandatory: true, voiceKey: ln.key);
                yield return WaitForDialogueDismissedOrTimeout();
            }

            // Hide Zhuo puppet until player deploys him in Team Setup!
            if (zhuoPuppet != null && zhuoPuppet != activeHero)
            {
                zhuoPuppet.enabled = true;
                zhuoPuppet.gameObject.SetActive(false);
            }

            party?.UnlockZhuoAndTeam();
            PostAmbushPhase = PostAmbushTutorialPhase.OpenTeamAndConfigure;
            _postGateStoryRoutine = null;
            IsStorySequenceActive = false;
            var feel = GameFeelDirector.Instance;
            if (InputIntentSource.Instance != null && (feel == null || !feel.IsPaused))
                InputIntentSource.Instance.ControlsEnabled = true;

            party?.NotifyCallout(Loc.Get("call_zhuo_joined"), new Color(0.95f, 0.86f, 0.44f));
            UpdateTutorialObjectiveCard();
        }

        public void NotifyTeamModalClosed()
        {
            var party = HeroPartyDirector.Instance;
            if (PostAmbushPhase == PostAmbushTutorialPhase.OpenTeamAndConfigure
                && party != null && party.HasTeamTutorialGoalMet)
            {
                PostAmbushPhase = PostAmbushTutorialPhase.Completed;
                party.NotifyCallout(Loc.Get("call_team_ready"), new Color(0.45f, 0.96f, 0.72f));
                UpdateTutorialObjectiveCard();
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD || LUO2_TEST_BUILD
        // --- V28 Test Build Debug Jump Helpers ---
        public void DebugJumpToPostGate()
        {
            IsChapterCleared = false;
            IsPlaying = true;
            CleanupPostGateStory();
            ClearSpawnedEnemies();
            ClearGroundZones();
            LootDrop2D.ClearAll();
            IsGateTutorialActive = false;
            GateGuardTriggered = true;
            TutorialPhase = GateTutorialPhase.Completed;
            CancelZoneTransition();
            ResetStageMechanisms(gateOpen: true);
            InExteriorGateZone = false;
            CurrentSubStage = 1;
            _arenaLocked = false;
            _currentMinX = 0f;
            _unlockedMaxX = fullStageMaxX;
            ApplyArenaBounds(0f, fullStageMaxX);
            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                party.UnlockCombatBasics();
                party.UnlockPotion();
                party.UnlockPartnerSwap();
                party.UnlockLuoSkill();
                party.FullHealAllHeroes();
                party.EnsureHeroActiveForTutorial(HeroId.Luo);
                party.ActiveHero?.TeleportTo(new Vector3(4.2f, StreetBounds.DefaultLaneY, 0f));
                party.ActiveHero?.anim?.SetFacing(1);
            }
            PostGateWuIntroPlayed = true;
            PostGateAmbushActive = false;
            PostGateAmbushCleared = true;
            PostAmbushPhase = PostAmbushTutorialPhase.Completed;
            cameraRig?.SnapToHero();
            GameFeelDirector.Instance?.ClearAllPauses();
            GameplayUiEvents.EmitClearDialogue();
            if (InputIntentSource.Instance != null) InputIntentSource.Instance.ControlsEnabled = true;
            UpdateTutorialObjectiveCard();
        }

        public void DebugJumpToShopTutorial()
        {
            DebugJumpToPostGate();
            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                party.AddMagicCrystals(Mathf.Max(0, 100 - party.MagicCrystals));
                party.UnlockShop();
            }
            _zhuoJoinStoryPlayed = false;
            PostAmbushPhase = PostAmbushTutorialPhase.RevealMouseAndOpenShop;
            UpdateTutorialObjectiveCard();
        }

        public void DebugJumpToZhuoTeamTutorial()
        {
            DebugJumpToPostGate();
            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                party.UnlockShop();
                party.AddMagicCrystals(Mathf.Max(0, 100 - party.MagicCrystals));
                party.TryPurchaseXiaWind();
                party.UnlockZhuoAndTeam();
            }
            _zhuoJoinStoryPlayed = true;
            PostAmbushPhase = PostAmbushTutorialPhase.OpenTeamAndConfigure;
            UpdateTutorialObjectiveCard();
        }

        public void DebugKillAllActiveEnemies()
        {
            var all = UnityEngine.Object.FindObjectsByType<EnemyActor2D>(FindObjectsSortMode.None);
            foreach (var e in all)
                if (e != null && !e.IsDead && !e.IsCutscenePuppet)
                    e.ApplyLaunchAndHit(9999f, 999f, Vector2.right * 4f, breaksShield: true);
        }
#endif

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
        }

        /// <summary>
        /// Start a zone switch behind the screen fade. The switch is
        /// guaranteed to run exactly once: at the fade midpoint, when
        /// a newer transition supersedes this one, or when the
        /// watchdog deadline passes (fade UI missing/interrupted).
        /// Previously a lost midpoint left _isTransitioningZone set
        /// forever and zone switching silently died.
        /// </summary>
        private void BeginZoneTransition(Action switchZone)
        {
            if (_isTransitioningZone) return;
            _isTransitioningZone = true;
            _zoneTransitionCooldown = 1.0f;
            _pendingZoneTransition = switchZone;
            _zoneTransitionDeadlineRealtime =
                Time.realtimeSinceStartupAsDouble + ZoneTransitionTimeoutSec;
            int generation = ++_zoneTransitionGeneration;
            GameplayUiEvents.EmitScreenFadeTransition(0.28f, 0.28f,
                () => CompleteZoneTransition(generation));
        }

        private void CompleteZoneTransition(int generation)
        {
            if (generation != _zoneTransitionGeneration || !_isTransitioningZone)
                return;
            var switchZone = _pendingZoneTransition;
            _pendingZoneTransition = null;
            _isTransitioningZone = false;
            switchZone?.Invoke();
        }

        /// <summary>Run resets abandon any in-flight zone switch.</summary>
        private void CancelZoneTransition()
        {
            _isTransitioningZone = false;
            _pendingZoneTransition = null;
            _zoneTransitionGeneration++;
        }

        private void Update()
        {
            ProcessPendingSpawns();
            if (!IsPlaying || IsChapterCleared) return;
            if (_zoneTransitionCooldown > 0f) _zoneTransitionCooldown -= Time.unscaledDeltaTime;

            // Zone-switch watchdog: if the fade midpoint never arrives
            // (UI disabled, routine interrupted, no subscriber), run
            // the switch directly so the player is never sealed in
            // the wrong zone with transitions dead.
            if (_isTransitioningZone
                && Time.realtimeSinceStartupAsDouble > _zoneTransitionDeadlineRealtime)
            {
                Debug.LogError("[Chapter1StageDirector] Zone transition midpoint lost; completing switch by watchdog.");
                CompleteZoneTransition(_zoneTransitionGeneration);
            }

            WatchdogStuckEncounters();

            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (!IsStorySequenceActive && hero != null && !_isTransitioningZone && _zoneTransitionCooldown <= 0f)
            {
                float hx = hero.transform.position.x;
                if (InExteriorGateZone && IsEntranceGateOpen && hx >= -3.8f)
                {
                    BeginZoneTransition(EnterInteriorVillage);
                    return;
                }
                if (!InExteriorGateZone && !_arenaLocked && hx <= 0.65f)
                {
                    BeginZoneTransition(ReturnToExteriorGate);
                    return;
                }
            }

            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                if (PostAmbushPhase == PostAmbushTutorialPhase.PickupCrystals && party.MagicCrystals >= 100)
                {
                    PostAmbushPhase = PostAmbushTutorialPhase.RevealMouseAndOpenShop;
                    party.UnlockShop();
                    party.NotifyCallout(Loc.Get("call_shop_alt_hint"), new Color(0.95f, 0.86f, 0.44f));
                }
                if ((PostAmbushPhase == PostAmbushTutorialPhase.RevealMouseAndOpenShop
                     || PostAmbushPhase == PostAmbushTutorialPhase.BuyXiaWind)
                    && party.XiaWindUnlocked)
                {
                    // Stay in BuyXiaWind until shop closes -> NotifyShopClosed launches Zhuo join story!
                }
                if (PostAmbushPhase == PostAmbushTutorialPhase.OpenTeamAndConfigure && party.HasTeamTutorialGoalMet)
                {
                    // Wait until Team modal closes -> NotifyTeamModalClosed restores Chase Wu!
                }
            }

            SyncSwapLocks();
            CheckZoneAndWaveTriggers();
            UpdateTutorialObjectiveCard();
        }

        // Swap rules (two separate locks):
        // 1) Story lock: after entering the gate, until team setup is completed.
        // 2) Shield-guard rule: tutorial guides swapping to Luo; once on Luo, swap
        //    locks and STAYS locked through entering the gate until team setup completes.
        private void SyncSwapLocks()
        {
            var party = HeroPartyDirector.Instance;
            if (party == null) return;
            party.SetStorySwapLocked(_enteredGateOnce && PostAmbushPhase != PostAmbushTutorialPhase.Completed);
            if (PostAmbushPhase == PostAmbushTutorialPhase.Completed)
                party.NotifyTeamSetupCompleted();
            bool shieldFight = IsGateTutorialActive && TutorialShieldGuard != null && !TutorialShieldGuard.IsDead;
            party.SetShieldFightSwapRule(shieldFight);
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
                if (PostGateAmbushActive)
                {
                    if (!HasCastLuoSkillInAmbush)
                        GameplayUiEvents.EmitTutorialCard(true, Loc.Get("obj_use_luo_skill_t"), Loc.Get("obj_use_luo_skill_b"));
                    else
                        GameplayUiEvents.EmitTutorialCard(true, Loc.Get("obj_clear_ambush_t"), Loc.Get("obj_clear_ambush_b"));
                }
                else if (PostAmbushPhase == PostAmbushTutorialPhase.PickupCrystals)
                {
                    int cur = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.MagicCrystals : 0;
                    GameplayUiEvents.EmitTutorialCard(true, Loc.Get("obj_pickup_crystals_t"),
                        string.Format(Loc.Get("obj_pickup_crystals_b"), cur));
                }
                else if (PostAmbushPhase == PostAmbushTutorialPhase.RevealMouseAndOpenShop)
                {
                    GameplayUiEvents.EmitTutorialCard(true, Loc.Get("obj_open_shop_t"), Loc.Get("obj_open_shop_b"));
                }
                else if (PostAmbushPhase == PostAmbushTutorialPhase.BuyXiaWind)
                {
                    GameplayUiEvents.EmitTutorialCard(true, Loc.Get("obj_buy_xia_wind_t"), Loc.Get("obj_buy_xia_wind_b"));
                }
                else if (PostAmbushPhase == PostAmbushTutorialPhase.OpenTeamAndConfigure)
                {
                    GameplayUiEvents.EmitTutorialCard(true, Loc.Get("obj_team_setup_t"), Loc.Get("obj_team_setup_b"));
                }
                else if (IsBossActive)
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
