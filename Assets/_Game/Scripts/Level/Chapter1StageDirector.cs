using System;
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
        public int waveZone;
    }

    /// <summary>
    /// Chapter 1 Stage Director:
    /// Paces 3 street zones + interactive street hazards + a climax Patrol Captain Mini-Boss fight
    /// that drops in once street patrols are cleared!
    /// </summary>
    public sealed class Chapter1StageDirector : MonoBehaviour
    {
        public static Chapter1StageDirector Instance { get; private set; }

        public ParallaxCameraRig2D cameraRig;
        public float stageMinX = 0f;
        public float stageMaxX = 57.6f;
        public float streetFloorY = -3.25f;
        public Vector3 initialSpawnPos = new Vector3(3.0f, -3.25f, 0f);

        public GameObject[] enemyPrefabs; // 0 Dancer, 1 Guard, 2 Delivery, 3 PatrolCaptainBoss
        public EnemySpawnPoint[] spawnTable;
        public float bossSpawnX = 51.5f;

        public WeaponPickup2D[] weaponPickups;
        public CheckpointBell2D[] checkpoints;
        public BreakableProp2D[] breakables;
        public StreetHazard2D[] streetHazards;

        public bool IsPlaying { get; private set; }
        public bool IsChapterCleared { get; private set; }
        public bool IsBossActive => ActiveBoss != null && !ActiveBoss.IsDead;
        public EnemyActor2D ActiveBoss { get; private set; }
        public int TotalEnemiesRemaining => _spawnedEnemies.Count;
        public string CurrentHintKey { get; private set; } = "hint_opening";

        public event Action OnChapterVictory;

        private readonly List<EnemyActor2D> _spawnedEnemies = new List<EnemyActor2D>();
        private bool _bossSpawnedThisRun;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                party.luoHero?.ConfigureBounds(stageMinX + 1.0f, stageMaxX - 1.0f, streetFloorY);
                party.xiaHero?.ConfigureBounds(stageMinX + 1.0f, stageMaxX - 1.0f, streetFloorY);
            }
        }

        public void BeginNewGame()
        {
            SaveService.ResetRunProgress(saveToDisk: true);
            IsChapterCleared = false;
            IsPlaying = true;
            _bossSpawnedThisRun = false;
            ActiveBoss = null;
            CombatTokenPool.ResetAll();

            if (weaponPickups != null)
                foreach (var p in weaponPickups) if (p != null) p.ResetForNewRun();
            if (checkpoints != null)
                foreach (var c in checkpoints) if (c != null) c.ResetForNewRun();
            if (breakables != null)
                foreach (var b in breakables) if (b != null) b.ResetForNewRun();
            if (streetHazards != null)
                foreach (var h in streetHazards) if (h != null) h.ResetForNewRun();

            HeroPartyDirector.Instance?.ResetForNewRun(initialSpawnPos);
            RespawnStreetEnemies(fromX: -999f);
            cameraRig?.SnapToHero();
            GameFeelDirector.Instance?.SetMenuPause(false);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = true;
        }

        public void ContinueFromCheckpoint()
        {
            IsChapterCleared = false;
            IsPlaying = true;
            _bossSpawnedThisRun = false;
            ActiveBoss = null;
            CombatTokenPool.ResetAll();

            if (streetHazards != null)
                foreach (var h in streetHazards) if (h != null) h.ResetForNewRun();

            float cpX = SaveService.Data.checkpointIndex > 0
                ? SaveService.Data.checkpointX
                : initialSpawnPos.x;
            Vector3 spawn = new Vector3(cpX, streetFloorY, 0f);

            HeroPartyDirector.Instance?.SyncFromSave();
            HeroPartyDirector.Instance?.RespawnAtCheckpoint(spawn);
            RespawnStreetEnemies(fromX: cpX + 2.5f);
            cameraRig?.SnapToHero();
            GameFeelDirector.Instance?.SetMenuPause(false);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = true;
        }

        private void RespawnStreetEnemies(float fromX)
        {
            for (int i = _spawnedEnemies.Count - 1; i >= 0; i--)
            {
                if (_spawnedEnemies[i] != null)
                    Destroy(_spawnedEnemies[i].gameObject);
            }
            _spawnedEnemies.Clear();

            if (spawnTable == null || enemyPrefabs == null) return;

            foreach (var sp in spawnTable)
            {
                if (sp.worldX < fromX) continue;
                SpawnSingleEnemy(sp.enemyId, sp.worldX);
            }

            if (_spawnedEnemies.Count == 0 && !_bossSpawnedThisRun)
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
            if (_bossSpawnedThisRun) return;
            _bossSpawnedThisRun = true;

            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            float spawnX = hero != null ? Mathf.Clamp(hero.transform.position.x + 5.5f, 36f, stageMaxX - 3.0f) : bossSpawnX;
            ActiveBoss = SpawnSingleEnemy(EnemyId.PatrolCaptainBoss, spawnX);
            if (ActiveBoss != null)
            {
                AudioDirector.Instance?.Play(SfxId.CheckpointBell, 0.05f);
                GameFeelDirector.Instance?.TriggerShake(0.25f, 0.28f);
                HeroPartyDirector.Instance?.NotifyCallout(Loc.Get("call_boss_enter"), new Color(1f, 0.40f, 0.24f));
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
                if (!_bossSpawnedThisRun)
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

        private void Update()
        {
            if (!IsPlaying || IsChapterCleared) return;
            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero == null) return;

            float x = hero.transform.position.x;
            if (x < 9.5f)
                CurrentHintKey = HeroPartyDirector.Instance.UnlockedWeapons.Count == 0 ? "hint_pickup" : "hint_opening";
            else if (x < 23f)
                CurrentHintKey = "hint_hazards";
            else
                CurrentHintKey = "hint_parry";
        }
    }
}
