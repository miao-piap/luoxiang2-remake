using System.Collections;
using Luo2.Core;
using Luo2.Gameplay;
using Luo2.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Luo2.Tests.PlayMode
{
    // v51 minimal PlayMode smoke set: the shipped scene loads, key
    // singletons come up, and pooled combat objects spawn/return/reuse
    // in a live play session. Gameplay feel is NOT covered here.
    public sealed class PlayModeSmokeTests
    {
        [UnityTest]
        public IEnumerator ChapterSceneLoads_AndKeySingletonsExist()
        {
            var load = SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            Assert.IsNotNull(load, "build scene 0 must exist");
            while (!load.isDone)
                yield return null;
            // Let Awake/Start of scene singletons run.
            yield return null;
            yield return null;

            Assert.IsNotNull(HeroPartyDirector.Instance, "HeroPartyDirector");
            Assert.IsNotNull(Chapter1StageDirector.Instance, "Chapter1StageDirector");
            Assert.IsNotNull(GameFlowUiController.Instance, "GameFlowUiController");
            Assert.IsNotNull(HeroPartyDirector.Instance.ActiveHero, "active hero");
        }

        [UnityTest]
        public IEnumerator EnemyProjectilePool_SpawnReturnReuse_InPlayMode()
        {
            var proj = EnemyProjectile2D.Pool.Get();
            proj.transform.position = new Vector3(-50f, 50f, 0f);
            proj.velocity = Vector2.zero;
            proj.gameObject.SetActive(true);
            yield return null;
            Assert.IsTrue(proj.gameObject.activeSelf);
            Assert.Contains(proj, CombatTokenPool.ActiveEnemyProjectiles);

            proj.ReturnToPool();
            Assert.IsFalse(proj.gameObject.activeSelf);
            Assert.IsFalse(CombatTokenPool.ActiveEnemyProjectiles.Contains(proj),
                "idle pooled projectile must not stay deflectable");

            var reused = EnemyProjectile2D.Pool.Get();
            Assert.AreSame(proj, reused);
            reused.ReturnToPool();
        }

        [UnityTest]
        public IEnumerator GroundHazard_SpawnReturnReuse_InPlayMode()
        {
            var first = StreetGroundHazard2D.Spawn(
                GroundZoneKind.BossHellfireCircle, new Vector3(5f, -3.5f, 0f),
                null, duration: 4.0f, radiusX: 1.05f, radiusY: 0.50f,
                damage: 4f, color: Color.white);
            yield return null;
            Assert.IsTrue(first.gameObject.activeSelf);

            first.ReturnToPool();
            Assert.IsFalse(first.gameObject.activeSelf);

            var second = StreetGroundHazard2D.Spawn(
                GroundZoneKind.BossHellfireCircle, new Vector3(6f, -3.5f, 0f),
                null, duration: 4.0f, radiusX: 1.05f, radiusY: 0.50f,
                damage: 4f, color: Color.white);
            Assert.AreSame(first, second, "second spawn reuses the pooled hazard");
            Assert.AreEqual(6f, second.transform.position.x, 0.001f);
            second.ReturnToPool();
        }
    }
}
