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
        public int waveZone; // 1, 2, or 3
    }

    /// <summary>
    /// Chapter 1 (Dusk Street Breakthrough) stage flow & encounter director.
    /// Orchestrates 3 paced street combat zones, contextual bilingual tutorial hints,
    /// checkpoint respawn, and Chapter 1 completion without a single hardcoded scene overwrite trap.
    /// </summary>
    public sealed class Chapter1StageDirector : MonoBehaviour
    {
        public static Chapter1StageDirector Instance { get; private set; }

        public ParallaxCameraRig2D cameraRig;
        public float stageMinX = 0f;
        public float stageMaxX = 57.6f;
        public float streetFloorY = -2.35f;
        public Vector3 initialSpawnPos = new Vector3(3.0f, -2.35f, 0f);

        public GameObject[] enemyPrefabs; // 0 Dancer, 1 Guard, 2 Delivery
        public EnemySpawnPoint[] spawnTable;
        public WeaponPickup2D[] weaponPickups;
        public CheckpointBell2D[] checkpoints;
        public BreakableProp2D[] breakables;

        public bool IsPlaying { get; private set; }
        public bool IsChapterCleared { get; private set; }
        public int TotalEnemiesRemaining => _spawnedEnemies.Count;
        public string CurrentHintKey { get; private set; } = "hint_opening";

        public event Action OnChapterVictory;

        private readonly List<EnemyActor2D> _spawnedEnemies = new List<EnemyActor2D>();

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
            CombatTokenPool.ResetAll();

            foreach (var p in weaponPickups)
                if (p != null) p.ResetForNewRun();
            foreach (var c in checkpoints)
                if (c != null) c.ResetForNewRun();
            foreach (var b in breakables)
                if (b != null) b.ResetForNewRun();

            HeroPartyDirector.Instance?.ResetForNewRun(initialSpawnPos);
            RespawnAllEnemies(fromX: -999f);
            cameraRig?.SnapToHero();
            GameFeelDirector.Instance?.SetMenuPause(false);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = true;
        }

        public void ContinueFromCheckpoint()
        {
            IsChapterCleared = false;
            IsPlaying = true;
            CombatTokenPool.ResetAll();

            float cpX = SaveService.Data.checkpointIndex > 0
                ? SaveService.Data.checkpointX
                : initialSpawnPos.x;
            Vector3 spawn = new Vector3(cpX, streetFloorY, 0f);

            HeroPartyDirector.Instance?.SyncFromSave();
            HeroPartyDirector.Instance?.RespawnAtCheckpoint(spawn);
            RespawnAllEnemies(fromX: cpX + 2.5f);
            cameraRig?.SnapToHero();
            GameFeelDirector.Instance?.SetMenuPause(false);
            if (InputIntentSource.Instance != null)
                InputIntentSource.Instance.ControlsEnabled = true;
        }

        private void RespawnAllEnemies(float fromX)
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
                int prefabIdx = (int)sp.enemyId;
                if (prefabIdx < 0 || prefabIdx >= enemyPrefabs.Length || enemyPrefabs[prefabIdx] == null)
                    continue;

                var go = Instantiate(enemyPrefabs[prefabIdx], new Vector3(sp.worldX, streetFloorY, 0f), Quaternion.identity, transform);
                go.SetActive(true);
                var actor = go.GetComponent<EnemyActor2D>();
                if (actor != null)
                {
                    actor.OnEnteredDaze += HandleEnemyDazed;
                    actor.OnDefeated += HandleEnemyDefeated;
                    _spawnedEnemies.Add(actor);
                }
            }
        }

        private void HandleEnemyDazed(EnemyActor2D enemy)
        {
            HeroPartyDirector.Instance?.ArmChainWindow(enemy);
        }

        private void HandleEnemyDefeated(EnemyActor2D enemy)
        {
            _spawnedEnemies.Remove(enemy);
            if (IsPlaying && !IsChapterCleared && _spawnedEnemies.Count == 0)
            {
                IsChapterCleared = true;
                IsPlaying = false;
                AudioDirector.Instance?.Play(SfxId.CheckpointBell);
                OnChapterVictory?.Invoke();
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
            else if (x < 24f)
                CurrentHintKey = "hint_parry";
            else
                CurrentHintKey = "hint_air_slam";
        }
    }
}
