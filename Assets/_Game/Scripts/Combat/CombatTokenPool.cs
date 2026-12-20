using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Enforces PLANNING-BOOK rule: at most 2 enemies may wind up / attack simultaneously.
    /// Also tracks active enemy projectiles so Xia Weisong's tag-in & chain strikes can clear them.
    /// </summary>
    public static class CombatTokenPool
    {
        private static readonly HashSet<EnemyActor2D> TokenHolders = new HashSet<EnemyActor2D>();
        public static readonly List<EnemyProjectile2D> ActiveEnemyProjectiles = new List<EnemyProjectile2D>();

        public static void ResetAll()
        {
            TokenHolders.Clear();
            ActiveEnemyProjectiles.Clear();
        }

        public static bool TryAcquire(EnemyActor2D attacker)
        {
            PruneDead();
            if (TokenHolders.Contains(attacker)) return true;
            if (TokenHolders.Count >= CombatTuning.MaxSimultaneousAttackers)
                return false;
            TokenHolders.Add(attacker);
            return true;
        }

        public static void Release(EnemyActor2D attacker)
        {
            if (attacker != null) TokenHolders.Remove(attacker);
        }

        private static void PruneDead()
        {
            TokenHolders.RemoveWhere(e => e == null || e.IsDead || !e.gameObject.activeInHierarchy);
            ActiveEnemyProjectiles.RemoveAll(p => p == null);
        }

        public static int ClearEnemyProjectilesNear(Vector3 center, float radius)
        {
            PruneDead();
            int cleared = 0;
            float r2 = radius * radius;
            for (int i = ActiveEnemyProjectiles.Count - 1; i >= 0; i--)
            {
                var proj = ActiveEnemyProjectiles[i];
                if (proj == null) continue;
                if ((proj.transform.position - center).sqrMagnitude <= r2)
                {
                    proj.DeflectDestroy();
                    cleared++;
                }
            }
            return cleared;
        }
    }
}
