using System;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Area hit resolution for hero attacks, split out of
    /// HeroPartyDirector. Finds enemies/props inside a melee or radial
    /// area and applies the hit; the director supplies ground height,
    /// hit color and the landed-hits feedback callback.
    /// Damage/hitbox numbers are passed in unchanged by callers.
    /// </summary>
    internal static class HeroHitResolver
    {
        public static void DealMeleeArea(
            Vector3 center, float radius, float dmg, float poise, Vector2 knockVel,
            bool breaksShield, float shieldDamage, bool addsStunStack,
            bool applyWindAmp, bool applyBleed, bool normalAttack,
            float heroGroundY, Color hitColor,
            Action<int, bool, bool> registerLandedHits)
        {
            BreakableProp2D.HitPropsNear(new Vector3(center.x, heroGroundY, 0f), radius + 0.35f);

            int hits = 0;
            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead) continue;
                float dx = Mathf.Abs(enemy.transform.position.x - center.x);
                float dy = Mathf.Abs(enemy.transform.position.y - heroGroundY);
                if (dx <= radius && dy <= StreetBounds.LaneDepthHitTolerance)
                {
                    enemy.ApplyLaunchAndHit(dmg, poise, knockVel, breaksShield,
                        shieldDamage: shieldDamage, addsStunStack: addsStunStack, applyWindAmp: applyWindAmp, applyBleed: applyBleed,
                        hitColor: hitColor);
                    hits++;
                }
            }
            registerLandedHits(hits, breaksShield || shieldDamage > 0f, normalAttack);
        }

        public static void DealRadial360Area(
            Vector3 center, float radius, float dmg, float poise, Vector2 knockSpeed,
            bool breaksShield, float shieldDamage, bool addsStunStack,
            float instantStunSeconds, bool normalAttack,
            float heroGroundY, Color hitColor,
            Action<int, bool, bool> registerLandedHits)
        {
            BreakableProp2D.HitPropsNear(new Vector3(center.x, heroGroundY, 0f), radius + 0.35f);

            int hits = 0;
            for (int i = EnemyActor2D.ActiveEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = EnemyActor2D.ActiveEnemies[i];
                if (enemy == null || enemy.IsDead) continue;
                float dx = Mathf.Abs(enemy.transform.position.x - center.x);
                float dy = Mathf.Abs(enemy.transform.position.y - heroGroundY);
                if (dx <= radius && dy <= StreetBounds.LaneWideHitTolerance)
                {
                    int outDir = enemy.transform.position.x >= center.x ? 1 : -1;
                    enemy.ApplyLaunchAndHit(dmg, poise, new Vector2(outDir * Mathf.Abs(knockSpeed.x), knockSpeed.y),
                        breaksShield, shieldDamage: shieldDamage, addsStunStack: addsStunStack,
                        hitColor: hitColor);
                    if (instantStunSeconds > 0f) enemy.ApplyInstantStun(instantStunSeconds);
                    hits++;
                }
            }
            registerLandedHits(hits, breaksShield || shieldDamage > 0f, normalAttack);
        }
    }
}
