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
                iconTransform.localPosition = _baseLocalPos + Vector3.up * (Mathf.Sin(Time.time * 3.4f) * 0.12f);

            if (glowRenderer != null)
            {
                float pulse = 0.45f + 0.20f * Mathf.Sin(Time.time * 4.5f);
                glowRenderer.color = new Color(1f, 0.84f, 0.28f, pulse);
            }

            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero != null && Vector2.Distance(hero.transform.position + Vector3.up * 0.8f, transform.position) <= 1.25f)
            {
                _collected = true;
                GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position, new Color(1f, 0.86f, 0.25f, 0.95f), 2.2f, 0.25f);
                HeroPartyDirector.Instance.UnlockAndEquipWeapon(weaponId);
                gameObject.SetActive(false);
            }
        }
    }
}
