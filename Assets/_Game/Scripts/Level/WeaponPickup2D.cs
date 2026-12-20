using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Glowing world weapon pickup. Weapons start locked and unlock exclusively when picked up.
    /// </summary>
    public sealed class WeaponPickup2D : MonoBehaviour
    {
        public WeaponId weaponId;
        public Transform iconTransform;
        public SpriteRenderer glowRenderer;

        private Vector3 _baseLocalPos;
        private bool _collected;
        private float _glintTimer;

        private void Start()
        {
            if (iconTransform != null)
                _baseLocalPos = iconTransform.localPosition;

            if (SaveService.IsWeaponUnlocked(weaponId))
            {
                _collected = true;
                gameObject.SetActive(false);
            }
        }

        public void ResetForNewRun()
        {
            _collected = false;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_collected) return;

            if (iconTransform != null)
            {
                iconTransform.localPosition = _baseLocalPos + Vector3.up * (Mathf.Sin(Time.time * 3.4f) * 0.10f);
                float sp = 1.0f + 0.04f * Mathf.Sin(Time.time * 4.2f);
                iconTransform.localScale = new Vector3(0.68f * sp, 0.68f * sp, 1f);
            }

            if (glowRenderer != null)
            {
                float pulse = 0.34f + 0.14f * (0.5f + 0.5f * Mathf.Sin(Time.time * 3.8f));
                glowRenderer.color = new Color(1f, 0.86f, 0.36f, pulse);
            }

            _glintTimer -= Time.deltaTime;
            if (_glintTimer <= 0f)
            {
                _glintTimer = 0.90f;
                GameFeelDirector.Instance?.EmitPickupBurst(transform.position + Vector3.up * 0.1f, new Color(1f, 0.90f, 0.42f, 0.9f), 1);
            }

            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero != null &&
                Mathf.Abs(hero.transform.position.x - transform.position.x) <= 1.25f &&
                Mathf.Abs(hero.transform.position.y - transform.position.y) <= 0.90f)
            {
                _collected = true;
                GameFeelDirector.Instance?.EmitPickupBurst(transform.position, new Color(1f, 0.88f, 0.34f, 1f), 14);
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position, new Color(1f, 0.88f, 0.34f, 0.72f), 1.6f, 0.22f);
                HeroPartyDirector.Instance.UnlockAndEquipWeapon(weaponId);
                gameObject.SetActive(false);
            }
        }
    }
}
