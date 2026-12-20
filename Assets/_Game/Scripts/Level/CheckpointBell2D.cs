using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Bronze Bell Checkpoint Shrine. Activates on hero approach, heals party, and persists checkpoint via SaveService.
    /// </summary>
    public sealed class CheckpointBell2D : MonoBehaviour
    {
        public int checkpointIndex = 1;
        public SpriteRenderer haloRenderer;

        public bool IsActivated { get; private set; }

        private void Start()
        {
            IsActivated = SaveService.Data.checkpointIndex >= checkpointIndex;
            UpdateVisual();
        }

        public void ResetForNewRun()
        {
            IsActivated = false;
            UpdateVisual();
        }

        private void Update()
        {
            UpdateVisual();
            if (IsActivated) return;

            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero != null && Mathf.Abs(hero.transform.position.x - transform.position.x) <= 1.5f)
            {
                IsActivated = true;
                SaveService.RecordCheckpoint(checkpointIndex, transform.position.x);
                HeroPartyDirector.Instance.HealBothHeroes(60f);
                AudioDirector.Instance?.Play(SfxId.CheckpointBell);
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.1f, new Color(1f, 0.85f, 0.28f, 0.95f), 3.2f, 0.35f);
                HeroPartyDirector.Instance.NotifyCallout(Loc.Get("checkpoint_lit"), new Color(1f, 0.88f, 0.34f));
            }
        }

        private void UpdateVisual()
        {
            if (haloRenderer == null) return;
            if (IsActivated)
            {
                float a = 0.22f + 0.10f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3.5f));
                haloRenderer.color = new Color(1f, 0.86f, 0.34f, a);
            }
            else
            {
                haloRenderer.color = new Color(1f, 0.86f, 0.34f, 0f);
            }
        }
    }
}
