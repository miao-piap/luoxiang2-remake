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
        private float _emberTimer;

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
                HeroPartyDirector.Instance.HealBothHeroes(85f);
                AudioDirector.Instance?.Play(SfxId.CheckpointBell);
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 1.1f, new Color(1f, 0.86f, 0.32f, 0.80f), 2.8f, 0.32f);
                GameFeelDirector.Instance?.EmitPickupBurst(transform.position + Vector3.up * 1.2f, new Color(1f, 0.88f, 0.38f, 1f), 12);
                HeroPartyDirector.Instance.NotifyCallout(Loc.Get("checkpoint_lit"), new Color(1f, 0.88f, 0.34f));
            }
        }

        private void UpdateVisual()
        {
            if (haloRenderer == null) return;
            if (IsActivated)
            {
                float a = 0.20f + 0.14f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3.0f));
                haloRenderer.color = new Color(1f, 0.84f, 0.34f, a);
                _emberTimer -= Time.deltaTime;
                if (_emberTimer <= 0f)
                {
                    _emberTimer = 0.85f;
                    GameFeelDirector.Instance?.EmitPickupBurst(transform.position + Vector3.up * 1.15f, new Color(1f, 0.86f, 0.36f, 0.9f), 1);
                }
            }
            else
            {
                haloRenderer.color = new Color(1f, 0.86f, 0.34f, 0f);
            }
        }
    }
}
