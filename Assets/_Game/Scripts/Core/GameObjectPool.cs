using System;
using System.Collections.Generic;
using UnityEngine;

namespace Luo2.Core
{
    /// <summary>
    /// Contract for components recycled through <see cref="GameObjectPool{T}"/>.
    /// The pool binds release/forget callbacks once at creation; gameplay code
    /// calls <see cref="PooledBehaviour.ReturnToPool"/> instead of Destroy.
    /// </summary>
    public interface IPoolable
    {
        void BindPool(Action release, Action forget);
        /// <summary>Reset ALL per-life state to fresh-instance defaults.
        /// Called by the pool on every Get, before the spawner configures
        /// position/direction/damage and activates the object.</summary>
        void ResetForPoolReuse();
    }

    /// <summary>
    /// Base class for pooled combat objects (projectiles, ground hazards).
    /// ReturnToPool deactivates and hands the object back to its pool;
    /// objects created outside a pool (no binding) fall back to Destroy,
    /// matching the pre-pool behaviour.
    /// </summary>
    public abstract class PooledBehaviour : MonoBehaviour, IPoolable
    {
        private Action _release;
        private Action _forget;

        public void BindPool(Action release, Action forget)
        {
            _release = release;
            _forget = forget;
        }

        public virtual void ReturnToPool()
        {
            if (_release != null)
                _release();
            else
                Destroy(gameObject);
        }

        public abstract void ResetForPoolReuse();

        // External Destroy / scene reload: tell the pool to drop its
        // reference so it never hands out a destroyed object.
        protected virtual void OnDestroy()
        {
            _forget?.Invoke();
            _forget = null;
            _release = null;
        }
    }

    /// <summary>
    /// Lightweight per-type pool for hot-path combat objects.
    ///
    /// Semantics (v51):
    /// - Get returns an INACTIVE object with state already reset via
    ///   ResetForPoolReuse; the spawner then writes transform/sprite/fields
    ///   and activates it. This preserves the old ordering where all fields
    ///   were set before the first Update.
    /// - Release deactivates the object and retains it for reuse, up to
    ///   maxRetained idle objects (default 32 per type). Releasing beyond
    ///   the cap DESTROYS the returned object (chosen over discarding the
    ///   oldest idle one: simpler, and the cap is far above real concurrent
    ///   counts, so the overflow path is effectively never taken).
    /// - Double-release is a no-op. Destroyed idle entries (scene reload,
    ///   external Destroy) are pruned lazily on Get and via Forget.
    /// - The factory must return an inactive GameObject with the component
    ///   (and any renderer) already attached.
    /// </summary>
    public sealed class GameObjectPool<T> where T : PooledBehaviour
    {
        public const int DefaultMaxRetained = 32;

        private readonly Func<T> _factory;
        private readonly Action<T> _destroy;
        private readonly Stack<T> _idle = new Stack<T>();
        private readonly HashSet<T> _idleSet = new HashSet<T>();

        public int MaxRetained { get; }

        /// <summary>Idle retained count. Prunes entries destroyed outside
        /// the pool (their OnDestroy may not run if they were never
        /// activated, e.g. in EditMode).</summary>
        public int IdleCount
        {
            get
            {
                _idleSet.RemoveWhere(item => item == null);
                return _idleSet.Count;
            }
        }

        public GameObjectPool(Func<T> factory, int maxRetained = DefaultMaxRetained,
            Action<T> destroy = null)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            MaxRetained = Mathf.Max(0, maxRetained);
            _destroy = destroy ?? (item => UnityEngine.Object.Destroy(item.gameObject));
        }

        public T Get()
        {
            while (_idle.Count > 0)
            {
                T item = _idle.Pop();
                // Skip entries destroyed externally or forgotten since release.
                if (item == null || !_idleSet.Remove(item))
                    continue;
                item.ResetForPoolReuse();
                return item;
            }

            T created = _factory();
            if (created == null)
                throw new InvalidOperationException(
                    $"GameObjectPool<{typeof(T).Name}> factory returned null.");
            created.BindPool(() => Release(created), () => Forget(created));
            created.ResetForPoolReuse();
            return created;
        }

        public void Release(T item)
        {
            if (item == null || _idleSet.Contains(item))
                return;
            item.gameObject.SetActive(false);
            if (_idleSet.Count >= MaxRetained)
            {
                _destroy(item);
                return;
            }
            _idle.Push(item);
            _idleSet.Add(item);
        }

        /// <summary>Drop any idle reference to an object destroyed outside
        /// the pool. The stack entry itself is pruned lazily on Get.</summary>
        public void Forget(T item)
        {
            if (item != null)
                _idleSet.Remove(item);
        }
    }
}
