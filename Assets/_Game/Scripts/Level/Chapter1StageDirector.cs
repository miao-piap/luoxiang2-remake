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
        public int subStage; // 1 = Stage 1-1, 2 = Stage 1-2, 3 = Stage 1-3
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
    /// V4 Extended 160-Unit Beat-'Em-Up Chapter 1 Director:
    /// - 8 progressive wave-locked street arenas across 1-1 (0..52), 1-2 (52..106), and 1-3 (106..160).
    /// - Smooth GO >> unlocking between waves + checkpoint progression at x=50, x=104, x=132.
    /// - Tiefling Boss Wu Shurui Arena (136..160) with Phase 2 Guard Reinforcements at 55% HP!
    /// </summary>
    public sealed class Chapter1StageDirector : MonoBehaviour
    {
        public static Chapter1StageDirector Instance { get; private set; }

        public ParallaxCameraRig2D cameraRig;
        public float fullStageMinX = 0f;
        public float fullStageMaxX = 160.0f;
        public float streetFloorY = -3.25f;

        public GameObject[] enemyPrefabs; // 0 Dancer, 1 Guard, 2 Delivery, 3 WuShuruiTieflingBoss
        public WaveZoneSpec[] waveZones;
        public EnemySpawnPoint[] spawnTable; // Legacy fallback if waveZones empty
        public float bossTriggerX = 145.0f;
        public float bossSpawnX = 152.0f;

        public WeaponPickup2D[] weaponPickups;
        public CheckpointBell2D[] checkpoints;
        public BreakableProp2D[] breakables;
        public StreetHazard2D[] streetHazards;

        public int CurrentSubStage { get; private set; } = 1; // 1, 2, or 3
        public int TutorialStep { get; private set; } // 0 pickup, 1 auntie, 2 break shield, 3 parry freeze, 4 done
        public int ActiveWaveIndex { get; private set; } = -1;
        public int ClearedWaveCount { get; private set; }
        public bool IsPlaying { get; private set; }
        public bool IsChapterCleared { get; private set; }
        public bool IsBossActive => ActiveBoss != null && !ActiveBoss.IsDead;
        public EnemyActor2D ActiveBoss { get; private set; }
        public int TotalEnemiesRemaining => _spawnedEnemies.Count;
        public string CurrentHintKey { get; private set; } = "tut_1_move_pickup";

        public event Action OnChapterVictory;

        private readonly List<EnemyActor2D> _spawnedEnemies = new List<EnemyActor2D>();
        private readonly HashSet<int> _triggeredWaves = new HashSet<int>();
        private bool _bossSpawnedThisStage;
        private bool _guidedParrySlowMoShown;
        private bool _shieldWarnDialogueShown;
        private bool _shieldBrokenInTutorial;
        private bool _arenaLocked;
        private float _unlockedMaxX = 160.0f;
        private float _currentMinX = 0f;

        private void Awake()
        {
            Instance = this;
        }

        public void BeginNewGame()
        {
            SaveService.ResetRunProgress(saveToDisk: true);
            IsChapterCleared = false;
            IsPlaying = true;
            _guidedParrySlowMoShown = false;
            _shieldWarnDialogueShown = false;
            _shieldBrokenInTutorial = false;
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
            if (streetHazards != null) foreach (var h in streetHazards) if (h != null) h.ResetForNewRun();

            ClearSpawnedEnemies();
            HeroPartyDirector.Instance?.ResetForNewRun(new Vector3(3.0f, streetFloorY, 0f));

            CurrentSubStage = 1;
            _currentMinX = fullStageMinX;
            _unlockedMaxX = (waveZones != null && waveZones.Length > 0) ? waveZones[0].lockMaxX : fullStageMaxX;
            ApplyArenaBounds(_currentMinX, _unlockedMaxX);
            cameraRig?.SnapToHero();

            HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("stage_1_1"), new Color(1f, 0.88f, 0.30f));
            GameplayUiEvents.EmitDialogue(HeroId.Luo, Loc.HeroName(HeroId.Luo), Loc.Get("dlg_open_luo"), 4.2f);

            GameFeelDirector.Instance?.SetMenuPause(false);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = true;

            // Trigger Wave 0 immediately if hero starts close, or once hero walks across triggerX.
            CheckWaveTriggers();
        }

        public void ContinueFromCheckpoint()
        {
            IsChapterCleared = false;
            IsPlaying = true;
            CombatTokenPool.ResetAll();

            if (streetHazards != null) foreach (var h in streetHazards) if (h != null) h.ResetForNewRun();

            int resumeStage = SaveService.Data.checkpointIndex >= 2 ? 3
                : (SaveService.Data.checkpointIndex == 1 ? 2 : Mathf.Clamp(CurrentSubStage, 1, 3));
            HeroPartyDirector.Instance?.SyncFromSave();
            LoadSubStage(resumeStage, repositionHero: true);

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

            float startX = CurrentSubStage == 1 ? 3.0f : (CurrentSubStage == 2 ? 53.0f : 107.0f);
            _currentMinX = CurrentSubStage == 1 ? 0f : (CurrentSubStage == 2 ? 50.0f : 104.0f);
            _unlockedMaxX = fullStageMaxX;

            // Mark earlier waves already completed so they don't re-trigger behind the hero.
            _triggeredWaves.Clear();
            int firstPendingIdx = -1;
            if (waveZones != null)
            {
                for (int i = 0; i < waveZones.Length; i++)
                {
                    if (waveZones[i].subStage < CurrentSubStage)
                        _triggeredWaves.Add(i);
                    else if (firstPendingIdx < 0)
                        firstPendingIdx = i;
                }
                if (firstPendingIdx >= 0)
                    _unlockedMaxX = waveZones[firstPendingIdx].lockMaxX;
            }

            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                if (repositionHero)
                    party.RespawnAtCheckpoint(new Vector3(startX, streetFloorY, 0f));

                if (CurrentSubStage == 3)
                    party.GrantCombatEnergy(luoRage: 75f, xiaForge: 75f, ultimate: 80f);
            }

            ApplyArenaBounds(_currentMinX, _unlockedMaxX);
            cameraRig?.SnapToHero();

            if (firstPendingIdx >= 0 && waveZones != null)
                ActivateWave(firstPendingIdx);
            else if (spawnTable != null)
            {
                foreach (var sp in spawnTable)
                    if (sp.subStage == CurrentSubStage)
                        SpawnSingleEnemy(sp.enemyId, sp.worldX);
            }

            string bannerKey = CurrentSubStage == 1 ? "stage_1_1" : (CurrentSubStage == 2 ? "stage_1_2" : "stage_1_3");
            party?.NotifyCallout(Loc.Get(bannerKey), new Color(1f, 0.88f, 0.30f));
        }

        private void ClearSpawnedEnemies()
        {
            for (int i = _spawnedEnemies.Count - 1; i >= 0; i--)
                if (_spawnedEnemies[i] != null) Destroy(_spawnedEnemies[i].gameObject);
            _spawnedEnemies.Clear();
        }

        private void ApplyArenaBounds(float minX, float maxX)
        {
            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                party.luoHero?.ConfigureBounds(minX + 0.9f, maxX - 0.9f, streetFloorY);
                party.xiaHero?.ConfigureBounds(minX + 0.9f, maxX - 0.9f, streetFloorY);
            }
            cameraRig?.SetStageBounds(minX, maxX);
        }

        private void ActivateWave(int idx)
        {
            if (waveZones == null || idx < 0 || idx >= waveZones.Length) return;
            _triggeredWaves.Add(idx);
            ActiveWaveIndex = idx;
            _arenaLocked = true;

            var wz = waveZones[idx];
            if (wz.subStage != CurrentSubStage)
            {
                CurrentSubStage = wz.subStage;
                HeroPartyDirector.Instance?.HealBothHeroes(40f);
                string bannerKey = CurrentSubStage == 2 ? "stage_1_2" : "stage_1_3";
                HeroPartyDirector.Instance?.NotifyCallout(Loc.Get(bannerKey), new Color(1f, 0.88f, 0.30f));
                if (CurrentSubStage == 3)
                    HeroPartyDirector.Instance?.GrantCombatEnergy(luoRage: 60f, xiaForge: 60f, ultimate: 65f);
            }

            _currentMinX = wz.lockMinX;
            _unlockedMaxX = wz.lockMaxX;
            ApplyArenaBounds(_currentMinX, _unlockedMaxX);

            if (wz.spawns != null)
            {
                foreach (var sp in wz.spawns)
                    SpawnSingleEnemy(sp.enemyId, sp.worldX);
            }
        }

        public EnemyActor2D SpawnSingleEnemy(EnemyId id, float worldX)
        {
            int prefabIdx = (int)id;
            if (enemyPrefabs == null || prefabIdx < 0 || prefabIdx >= enemyPrefabs.Length || enemyPrefabs[prefabIdx] == null)
                return null;

            var go = Instantiate(enemyPrefabs[prefabIdx], new Vector3(worldX, streetFloorY, 0f), Quaternion.identity, transform);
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
            _currentMinX = 136.0f;
            _unlockedMaxX = fullStageMaxX;
            ApplyArenaBounds(_currentMinX, _unlockedMaxX);

            ActiveBoss = SpawnSingleEnemy(EnemyId.WuShuruiTieflingBoss, bossSpawnX);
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
            float leftX = Mathf.Max(_currentMinX + 2.5f, bossSpawnX - 11.5f);
            float rightX = Mathf.Min(_unlockedMaxX - 2.0f, bossSpawnX + 4.0f);
            SpawnSingleEnemy(EnemyId.Guard, leftX);
            SpawnSingleEnemy(EnemyId.Guard, rightX);
            HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_boss_summon"), new Color(1f, 0.52f, 0.68f));
        }

        public void NotifyShieldBlockedHero()
        {
            if (_shieldWarnDialogueShown) return;
            _shieldWarnDialogueShown = true;
            GameplayUiEvents.EmitDialogue(HeroId.Xia, Loc.HeroName(HeroId.Xia), Loc.Get("dlg_shield_warn"), 4.2f);
        }

        public void NotifyShieldBroken()
        {
            _shieldBrokenInTutorial = true;
            if (TutorialStep == 2) TutorialStep = 3;
        }

        public void NotifyEnemyWindupStarted(EnemyActor2D attacker)
        {
            if (_guidedParrySlowMoShown || attacker == null) return;
            if (CurrentSubStage != 1 && CurrentSubStage != 2) return;
            if (attacker.ActiveTelegraph != TelegraphType.GoldParry) return;

            var party = HeroPartyDirector.Instance;
            if (party == null || party.ActiveHero == null || party.AssistPoints <= 0) return;

            if (Vector2.Distance(attacker.transform.position, party.ActiveHero.transform.position) <= 4.0f)
            {
                _guidedParrySlowMoShown = true;
                StartCoroutine(DelayedParryWindowSlowMo(attacker));
            }
        }

        private IEnumerator DelayedParryWindowSlowMo(EnemyActor2D attacker)
        {
            float wait = 0f;
            while (wait < 0.6f && attacker != null && !attacker.IsDead && !attacker.InGoldParryWindow)
            {
                wait += Time.deltaTime;
                yield return null;
            }
            if (attacker != null && !attacker.IsDead && attacker.InGoldParryWindow)
            {
                GameplayUiEvents.EmitParryFreeze();
            }
        }

        private void HandleEnemyDazed(EnemyActor2D enemy)
        {
            HeroPartyDirector.Instance?.ArmChainWindow(enemy);
        }

        private void HandleEnemyDefeated(EnemyActor2D enemy)
        {
            _spawnedEnemies.Remove(enemy);
            if (!IsPlaying || IsChapterCleared) return;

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
                    // Real action-RPG tension: NO free auto-heal after every wave! (Crates & Bell Shrines heal.)

                    int nextIdx = FindNextPendingWaveIndex();
                    if (nextIdx >= 0 && waveZones != null)
                        _unlockedMaxX = waveZones[nextIdx].lockMaxX;
                    else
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

        private void CheckWaveTriggers()
        {
            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero == null || _arenaLocked) return;

            float hx = hero.transform.position.x;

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

        private void Update()
        {
            if (!IsPlaying || IsChapterCleared) return;
            var party = HeroPartyDirector.Instance;
            if (party == null) return;

            CheckWaveTriggers();

            if (CurrentSubStage == 1)
            {
                if (party.UnlockedWeapons.Count == 0)
                {
                    TutorialStep = 0;
                    CurrentHintKey = "tut_1_move_pickup";
                }
                else if (ClearedWaveCount == 0 && !_shieldBrokenInTutorial)
                {
                    TutorialStep = party.ComboHits >= 3 ? 2 : 1;
                    CurrentHintKey = "tut_1_hold_skill";
                }
                else if (party.TotalParries == 0 && ClearedWaveCount < 2)
                {
                    TutorialStep = 3;
                    CurrentHintKey = "tut_1_swap_relay";
                }
                else
                {
                    TutorialStep = 4;
                    CurrentHintKey = "tut_1_swap_relay";
                }
            }
            else if (CurrentSubStage == 2)
            {
                TutorialStep = 4;
                CurrentHintKey = party.TotalParries == 0 ? "tut_2_parry" : "tut_2_hazard";
            }
            else
            {
                TutorialStep = 4;
                CurrentHintKey = "tut_3_trait_ult";
            }

            bool showTutCard = CurrentSubStage == 1 && TutorialStep <= 3 && !IsBossActive;
            if (showTutCard)
            {
                GameplayUiEvents.EmitTutorialCard(true,
                    Loc.Get($"tut_card_{TutorialStep}_t"),
                    Loc.Get($"tut_card_{TutorialStep}_b"));
            }
            else
            {
                GameplayUiEvents.EmitTutorialCard(false, "", "");
            }
        }
    }
}
