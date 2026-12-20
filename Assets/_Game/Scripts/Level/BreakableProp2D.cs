using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Breakable wooden street supply crate. Smashing it restores HP & adds combat juice.
    /// </summary>
    public sealed class BreakableProp2D : MonoBehaviour
    {
        private static readonly List<BreakableProp2D> AllProps = new List<BreakableProp2D>();

        public float healOnBreak = 35f;
        private bool _broken;

        private void OnEnable()
        {
            if (!AllProps.Contains(this)) AllProps.Add(this);
        }

        private void OnDisable()
        {
            AllProps.Remove(this);
        }

        public void ResetForNewRun()
        {
            _broken = false;
            gameObject.SetActive(true);
        }

        public static void HitPropsNear(Vector3 center, float radius)
        {
            for (int i = AllProps.Count - 1; i >= 0; i--)
            {
                var p = AllProps[i];
                if (p == null || p._broken || !p.gameObject.activeInHierarchy) continue;
                if (Mathf.Abs(center.x - p.transform.position.x) <= radius &&
                    Mathf.Abs(center.y - p.transform.position.y) <= StreetBounds.LaneWideHitTolerance)
                    p.Smash();
            }
        }

        private void Smash()
        {
            _broken = true;
            AudioDirector.Instance?.Play(SfxId.CrateBreak);
            GameFeelDirector.Instance?.EmitCrateSmash(transform.position + Vector3.up * 0.45f);
            GameplayUiEvents.EmitFloatingText(transform.position + Vector3.up * 1.15f, $"+{Mathf.RoundToInt(healOnBreak)} HP", new Color(0.45f, 1f, 0.56f), 26, 0.85f);
            HeroPartyDirector.Instance?.HealBothHeroes(healOnBreak);
            gameObject.SetActive(false);
        }
    }
}
