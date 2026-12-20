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

    /// <summary>
    /// Chapter 1 Progressive 3-Sub-Stage & Interactive Tutorial Director:
    /// - Stage 1-1 (x: 0..22): Basic Tutorial (Move/Jump -> Pick up Pipe Wrench -> Hold [J] Signature Skill -> Mid-Attack [Tab] Dual Relay!).
    /// - Stage 1-2 (x: 18..40): Tactical Tutorial (First Gold-Parry 1.1s Guided Slow-Mo Assist + Street Hazards + Octagon Hammer!).
    /// - Stage 1-3 (x: 26..57.6): Climax Showdown (Bell Shrine Checkpoint, Nail Pistol, Luo Red-Hot Shirtless Rage / Xia Rune Cannon + Ultimate vs Tiefling Boss Wu Shurui!).
    /// </summary>
    public sealed class Chapter1StageDirector : MonoBehaviour
    {
        public static Chapter1StageDirector Instance { get; private set; }

        public ParallaxCameraRig2D cameraRig;
        public float fullStageMinX = 0f;
        public float fullStageMaxX = 57.6f;
        public float streetFloorY = -3.25f;

        public GameObject[] enemyPrefabs; // 0 Dancer, 1 Guard, 2 Delivery, 3 WuShuruiTieflingBoss
        public EnemySpawnPoint[] spawnTable;
        public float bossSpawnX = 48.5f;

        public WeaponPickup2D[] weaponPickups;
        public CheckpointBell2D[] checkpoints;
        public BreakableProp2D[] breakables;
        public StreetHazard2D[] streetHazards;

        public int CurrentSubStage { get; private set; } = 1; // 1, 2, or 3
        public bool IsPlaying { get; private set; }
        public bool IsChapterCleared { get; private set; }
        public bool IsBossActive => ActiveBoss != null && !ActiveBoss.IsDead;
        public EnemyActor2D ActiveBoss { get; private set; }
        public int TotalEnemiesRemaining => _spawnedEnemies.Count;
        public string CurrentHintKey { get; private set; } = "tut_1_move_pickup";

        public event Action OnChapterVictory;

        private readonly List<EnemyActor2D> _spawnedEnemies = new List<EnemyActor2D>();
        private bool _bossSpawnedThisStage;
        private bool _guidedParrySlowMoShown;
        private bool _transitioningSubStage;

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
            _transitioningSubStage = false;
            CombatTokenPool.ResetAll();

            if (weaponPickups != null) foreach (var p in weaponPickups) if (p != null) p.ResetForNewRun();
            if (checkpoints != null) foreach (var c in checkpoints) if (c != null) c.ResetForNewRun();
            if (breakables != null) foreach (var b in breakables) if (b != null) b.ResetForNewRun();
            if (streetHazards != null) foreach (var h in streetHazards) if (h != null) h.ResetForNewRun();

            HeroPartyDirector.Instance?.ResetForNewRun(new Vector3(3.0f, streetFloorY, 0f));
            LoadSubStage(1, repositionHero: false);

            GameFeelDirector.Instance?.SetMenuPause(false);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = true;
        }

        public void ContinueFromCheckpoint()
        {
            IsChapterCleared = false;
            IsPlaying = true;
            _transitioningSubStage = false;
            CombatTokenPool.ResetAll();

            if (streetHazards != null) foreach (var h in streetHazards) if (h != null) h.ResetForNewRun();

            int resumeStage = SaveService.Data.checkpointIndex > 0 ? 3 : Mathf.Clamp(CurrentSubStage, 1, 3);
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

            for (int i = _spawnedEnemies.Count - 1; i >= 0; i--)
                if (_spawnedEnemies[i] != null) Destroy(_spawnedEnemies[i].gameObject);
            _spawnedEnemies.Clear();

            // Sub-stage arena bounds keep each lesson focused & fast-paced, while unlocking further down the street!
            float minX = CurrentSubStage == 1 ? 0f : (CurrentSubStage == 2 ? 15f : 25.5f);
            float maxX = CurrentSubStage == 1 ? 23.5f : (CurrentSubStage == 2 ? 41.5f : fullStageMaxX);
            float spawnX = CurrentSubStage == 1 ? 3.0f : (CurrentSubStage == 2 ? 17.2f : 27.5f);

            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                party.luoHero?.ConfigureBounds(minX + 0.9f, maxX - 0.9f, streetFloorY);
                party.xiaHero?.ConfigureBounds(minX + 0.9f, maxX - 0.9f, streetFloorY);
                if (repositionHero)
                    party.RespawnAtCheckpoint(new Vector3(spawnX, streetFloorY, 0f));

                // In Stage 1-3 Boss Showdown, prime hero gauges generously so players get to experience
                // Shirtless Red-Hot Rage, Dwarven Shoulder Cannon, and Ultimates against Wu Shurui!
                if (CurrentSubStage == 3)
                    party.GrantCombatEnergy(luoRage: 75f, xiaForge: 75f, ultimate: 80f);
            }

            cameraRig?.SetStageBounds(minX, maxX);
            cameraRig?.SnapToHero();

            if (spawnTable != null)
            {
                foreach (var sp in spawnTable)
                {
                    if (sp.subStage == CurrentSubStage)
                        SpawnSingleEnemy(sp.enemyId, sp.worldX);
                }
            }

            string bannerKey = CurrentSubStage == 1 ? "stage_1_1" : (CurrentSubStage == 2 ? "stage_1_2" : "stage_1_3");
            party?.NotifyCallout(Loc.Get(bannerKey), new Color(1f, 0.88f, 0.30f));

            if (CurrentSubStage == 3 && _spawnedEnemies.Count == 0)
                SpawnBossEncounter();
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

            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            float spawnX = hero != null ? Mathf.Clamp(hero.transform.position.x + 5.8f, 36f, fullStageMaxX - 2.5f) : bossSpawnX;
            ActiveBoss = SpawnSingleEnemy(EnemyId.WuShuruiTieflingBoss, spawnX);
            if (ActiveBoss != null)
            {
                AudioDirector.Instance?.Play(SfxId.CheckpointBell, 0.05f);
                GameFeelDirector.Instance?.TriggerShake(0.26f, 0.28f);
                HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("boss_taunt_1"), new Color(0.95f, 0.55f, 1f));
            }
        }

        /// <summary>
        /// Stage 1-2 Interactive Parry Lesson: The very first time a close enemy winds up a Gold-Parryable strike,
        /// slows time for 1.1s and flashes a clear prompt so the player nails their first Gold Parry!
        /// </summary>
        public void NotifyEnemyWindupStarted(EnemyActor2D attacker)
        {
            if (_guidedParrySlowMoShown || CurrentSubStage != 2 || attacker == null) return;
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
            // Wait until the enemy enters the last 0.45s Gold Parry window, then slow time!
            float wait = 0f;
            while (wait < 0.6f && attacker != null && !attacker.IsDead && !attacker.InGoldParryWindow)
            {
                wait += Time.deltaTime;
                yield return null;
            }
            if (attacker != null && !attacker.IsDead && attacker.InGoldParryWindow)
            {
                GameFeelDirector.Instance?.TriggerGuidedTutorialSlowMo(1.05f);
                HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_parry_guide"), new Color(1f, 0.90f, 0.22f));
            }
        }

        private void HandleEnemyDazed(EnemyActor2D enemy)
        {
            HeroPartyDirector.Instance?.ArmChainWindow(enemy);
        }

        private void HandleEnemyDefeated(EnemyActor2D enemy)
        {
            _spawnedEnemies.Remove(enemy);
            if (!IsPlaying || IsChapterCleared || _transitioningSubStage) return;

            if (_spawnedEnemies.Count == 0)
            {
                if (CurrentSubStage < 3)
                {
                    StartCoroutine(AdvanceToNextSubStageRoutine(CurrentSubStage + 1));
                }
                else if (!_bossSpawnedThisStage)
                {
                    SpawnBossEncounter();
                }
                else
                {
                    IsChapterCleared = true;
                    IsPlaying = false;
                    OnChapterVictory?.Invoke();
                }
            }
        }

        private IEnumerator AdvanceToNextSubStageRoutine(int nextSubStage)
        {
            _transitioningSubStage = true;
            HeroPartyDirector.Instance?.HealBothHeroes(45f);
            AudioDirector.Instance?.Play(SfxId.WeaponUnlock);
            HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("stage_clear_next"), new Color(0.45f, 0.96f, 0.65f));
            yield return new WaitForSeconds(1.15f);
            _transitioningSubStage = false;
            if (IsPlaying && !IsChapterCleared)
                LoadSubStage(nextSubStage, repositionHero: true);
        }

        private void Update()
        {
            if (!IsPlaying || IsChapterCleared) return;
            var party = HeroPartyDirector.Instance;
            if (party == null) return;

            // Live step-by-step tutorial progression per sub-stage!
            if (CurrentSubStage == 1)
            {
                if (party.UnlockedWeapons.Count == 0)
                    CurrentHintKey = "tut_1_move_pickup";
                else if (party.TotalSignatureMoves == 0)
                    CurrentHintKey = "tut_1_hold_skill";
                else
                    CurrentHintKey = "tut_1_swap_relay";
            }
            else if (CurrentSubStage == 2)
            {
                CurrentHintKey = party.TotalParries == 0 ? "tut_2_parry" : "tut_2_hazard";
            }
            else
            {
                CurrentHintKey = "tut_3_trait_ult";
            }
        }
    }
}
