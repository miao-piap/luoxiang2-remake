using System.Collections.Generic;
using Luo2.Core;
using Luo2.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Luo2.Tests.EditMode
{
    // v51: object-pool + HUD dirty-check logic coverage.
    public sealed class GameObjectPoolTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        private T CreatePooled<T>() where T : PooledBehaviour
        {
            var go = new GameObject(typeof(T).Name);
            go.SetActive(false);
            go.AddComponent<SpriteRenderer>();
            _created.Add(go);
            return go.AddComponent<T>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _created)
                if (go != null) Object.DestroyImmediate(go);
            _created.Clear();
        }

        [Test]
        public void GetReleaseGet_ReusesSameInstance()
        {
            var pool = new GameObjectPool<HeroMagicProjectile2D>(CreatePooled<HeroMagicProjectile2D>);
            var first = pool.Get();
            Assert.IsFalse(first.gameObject.activeSelf, "pool hands out inactive objects");
            first.gameObject.SetActive(true);
            first.ReturnToPool();
            Assert.IsFalse(first.gameObject.activeSelf, "release deactivates");
            Assert.AreEqual(1, pool.IdleCount);

            var second = pool.Get();
            Assert.AreSame(first, second);
            Assert.AreEqual(0, pool.IdleCount);
        }

        [Test]
        public void ReleaseBeyondCap_DestroysOverflow()
        {
            int destroyed = 0;
            var pool = new GameObjectPool<HeroMagicProjectile2D>(
                CreatePooled<HeroMagicProjectile2D>, maxRetained: 2,
                destroy: item => { destroyed++; Object.DestroyImmediate(item.gameObject); });

            var a = pool.Get();
            var b = pool.Get();
            var c = pool.Get();
            pool.Release(a);
            pool.Release(b);
            pool.Release(c);

            Assert.AreEqual(2, pool.IdleCount);
            Assert.AreEqual(1, destroyed, "overflow release destroys instead of retaining");
            Assert.IsTrue(c == null, "overflow object is destroyed");
        }

        [Test]
        public void DoubleRelease_IsNoOp()
        {
            var pool = new GameObjectPool<HeroMagicProjectile2D>(CreatePooled<HeroMagicProjectile2D>);
            var item = pool.Get();
            pool.Release(item);
            pool.Release(item);
            item.ReturnToPool();
            Assert.AreEqual(1, pool.IdleCount);
        }

        [Test]
        public void Get_ResetsProjectileState()
        {
            var pool = new GameObjectPool<HeroMagicProjectile2D>(CreatePooled<HeroMagicProjectile2D>);
            var proj = pool.Get();
            proj.damage = 999f;
            proj.poiseDamage = 999f;
            proj.pierceRemaining = 7;
            proj.applyBleed = true;
            proj.velocity = new Vector2(-3f, 9f);
            proj.transform.rotation = Quaternion.Euler(0f, 0f, 123f);
            pool.Release(proj);

            var reused = pool.Get();
            Assert.AreSame(proj, reused);
            Assert.AreEqual(20f, reused.damage);
            Assert.AreEqual(14f, reused.poiseDamage);
            Assert.AreEqual(1, reused.pierceRemaining);
            Assert.IsFalse(reused.applyBleed);
            Assert.AreEqual(Vector2.zero, reused.velocity);
            Assert.AreEqual(Quaternion.identity, reused.transform.rotation);
        }

        [Test]
        public void Get_ResetsShurikenHoverAndCallback()
        {
            var pool = new GameObjectPool<ZhuoShuriken2D>(CreatePooled<ZhuoShuriken2D>);
            var shuriken = pool.Get();
            shuriken.direction = -1;
            shuriken.onReturned = _ => { };
            pool.Release(shuriken);

            var reused = pool.Get();
            Assert.AreSame(shuriken, reused);
            Assert.AreEqual(1, reused.direction);
            Assert.IsFalse(reused.IsHovering);
            Assert.IsNull(reused.onReturned);
        }

        [Test]
        public void ExternallyDestroyedIdle_IsNotHandedOutAgain()
        {
            var pool = new GameObjectPool<HeroMagicProjectile2D>(CreatePooled<HeroMagicProjectile2D>);
            var item = pool.Get();
            pool.Release(item);
            Object.DestroyImmediate(item.gameObject);
            Assert.AreEqual(0, pool.IdleCount, "OnDestroy forgets the idle entry");

            var next = pool.Get();
            Assert.IsTrue(next != null);
            Assert.AreNotSame(item, next);
        }
    }

    public sealed class DirtyValueTests
    {
        [Test]
        public void FirstSetReportsChange_ThenOnlyOnChange()
        {
            var dirty = new DirtyValue<int>();
            Assert.IsTrue(dirty.TrySet(5), "first write always happens");
            Assert.IsFalse(dirty.TrySet(5), "unchanged value is skipped");
            Assert.IsTrue(dirty.TrySet(6));
            Assert.IsFalse(dirty.TrySet(6));
        }

        [Test]
        public void Invalidate_ForcesNextWrite()
        {
            var dirty = new DirtyValue<string>();
            Assert.IsTrue(dirty.TrySet("hp"));
            Assert.IsFalse(dirty.TrySet("hp"));
            dirty.Invalidate();
            Assert.IsTrue(dirty.TrySet("hp"));
        }
    }
}
