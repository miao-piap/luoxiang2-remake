using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// World weapon pickup. Weapons start locked and unlock exclusively when picked up.
    /// </summary>
    public sealed class WeaponPickup2D : MonoBehaviour
    {
        public WeaponId weaponId;
        public Transform iconTransform;

        private Vector3 _baseLocalPos;
        private bool _baseCaptured;
        private bool _collected;

        private void Start()
        {
            if (iconTransform != null)
            {
                _baseLocalPos = iconTransform.localPosition;
                _baseCaptured = true;
            }
            RefreshFromSave();
        }

        /// <summary>
        /// Restore the pickup to its initial state for the current
        /// save: visible and collectible unless the weapon is already
        /// unlocked. Used by every run entry path (new game resets the
        /// save first, so pickups reappear; load/continue keep
        /// already-unlocked weapons collected).
        /// </summary>
        public void RefreshFromSave()
        {
            _collected = SaveService.IsWeaponUnlocked(weaponId);
            if (iconTransform != null && _baseCaptured)
            {
                iconTransform.localPosition = _baseLocalPos;
                iconTransform.localScale = new Vector3(0.68f, 0.68f, 1f);
            }
            gameObject.SetActive(!_collected);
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



            var hero = HeroPartyDirector.Instance != null ? HeroPartyDirector.Instance.ActiveHero : null;
            if (hero != null &&
                Mathf.Abs(hero.transform.position.x - transform.position.x) <= 1.25f &&
                Mathf.Abs(hero.transform.position.y - transform.position.y) <= 0.90f)
            {
                _collected = true;
                HeroPartyDirector.Instance.UnlockAndEquipWeapon(weaponId);
                gameObject.SetActive(false);
            }
        }
    }
}
