using System.Collections.Generic;
using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    public enum LootKind
    {
        MagicCrystal = 0,
        Potion = 1
    }

    /// <summary>
    /// V27 Bouncy World Loot Drop (Magic Crystals & Potions) with [F] pickup & Genshin-style range query.
    /// </summary>
    public sealed class LootDrop2D : MonoBehaviour
    {
        public static readonly List<LootDrop2D> ActiveDrops = new List<LootDrop2D>();

        public LootKind kind;
        public int amount = 1;

        private Transform _visualTransform;
        private SpriteRenderer _glowRenderer;
        private float _groundY;
        private float _altitude;
        private float _velX;
        private float _velZ;
        private float _bobSeed;
        private bool _settled;
        private float _glintTimer;

        private void OnEnable()
        {
            if (!ActiveDrops.Contains(this))
                ActiveDrops.Add(this);
        }

        private void OnDisable()
        {
            ActiveDrops.Remove(this);
        }

        public static LootDrop2D Spawn(LootKind kind, int amount, Vector3 worldPos,
            Sprite iconSprite, Sprite glowSprite, Transform parent = null)
        {
            float clampedX = Mathf.Clamp(worldPos.x, 0.9f, StreetBounds.WorldLength - 0.9f);
            float clampedY = Mathf.Clamp(worldPos.y, StreetBounds.LaneMinY, StreetBounds.LaneMaxY);

            var go = new GameObject(kind == LootKind.MagicCrystal ? "Loot_MagicCrystal" : "Loot_Potion");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(clampedX, clampedY, 0f);

            var glowGo = new GameObject("LootGlow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            glowGo.transform.localScale = kind == LootKind.MagicCrystal ? new Vector3(0.46f, 0.30f, 1f) : new Vector3(0.42f, 0.28f, 1f);
            var glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = glowSprite;
            glowSr.color = kind == LootKind.MagicCrystal
                ? new Color(0.38f, 0.86f, 1.0f, 0.62f)
                : new Color(0.36f, 0.98f, 0.56f, 0.62f);
            glowSr.sortingOrder = SortingOrder.Pickups - 1;

            var visGo = new GameObject("Icon");
            visGo.transform.SetParent(go.transform, false);
            visGo.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            float baseScale = kind == LootKind.MagicCrystal ? 0.34f : 0.48f;
            visGo.transform.localScale = Vector3.one * baseScale;
            var sr = visGo.AddComponent<SpriteRenderer>();
            sr.sprite = iconSprite;
            sr.sortingOrder = SortingOrder.Pickups;

            var drop = go.AddComponent<LootDrop2D>();
            drop.kind = kind;
            drop.amount = Mathf.Max(1, amount);
            drop._visualTransform = visGo.transform;
            drop._glowRenderer = glowSr;
            drop._groundY = clampedY;
            drop._altitude = 0.35f;
            drop._velX = Random.Range(-1.45f, 1.45f);
            drop._velZ = Random.Range(3.6f, 5.2f);
            drop._bobSeed = Random.Range(0f, 6.28f);
            drop._glintTimer = Random.Range(0.25f, 0.9f);
            return drop;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!_settled)
            {
                _velZ -= 15.5f * dt;
                _altitude += _velZ * dt;
                Vector3 p = transform.position;
                p.x = Mathf.Clamp(p.x + _velX * dt, 0.9f, StreetBounds.WorldLength - 0.9f);
                p.y = _groundY;
                if (_altitude <= 0f)
                {
                    _altitude = 0f;
                    if (Mathf.Abs(_velZ) > 1.8f)
                    {
                        _velZ = -_velZ * 0.38f;
                        _velX *= 0.45f;
                    }
                    else
                    {
                        _velZ = 0f;
                        _velX = 0f;
                        _settled = true;
                    }
                }
                transform.position = p;
            }

            if (_visualTransform != null)
            {
                float bob = _settled ? Mathf.Sin(Time.time * 3.6f + _bobSeed) * 0.08f : 0f;
                _visualTransform.localPosition = new Vector3(0f, 0.24f + _altitude + bob, 0f);
            }

            if (_glowRenderer != null)
            {
                float pulse = 0.48f + 0.22f * (0.5f + 0.5f * Mathf.Sin(Time.time * 4.2f + _bobSeed));
                _glowRenderer.color = kind == LootKind.MagicCrystal
                    ? new Color(0.38f, 0.88f, 1.0f, pulse)
                    : new Color(0.36f, 0.98f, 0.56f, pulse);
            }

            _glintTimer -= dt;
            if (_glintTimer <= 0f)
            {
                _glintTimer = 1.15f;
                Color c = kind == LootKind.MagicCrystal
                    ? new Color(0.55f, 0.92f, 1.0f, 0.9f)
                    : new Color(0.45f, 1.0f, 0.62f, 0.9f);
                GameFeelDirector.Instance?.EmitPickupBurst(transform.position + Vector3.up * 0.25f, c, 1);
            }
        }

        public static LootDrop2D FindNearestInRange(Vector3 heroPos, float maxDx = 3.4f, float maxDy = 1.8f)
        {
            LootDrop2D best = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < ActiveDrops.Count; i++)
            {
                var d = ActiveDrops[i];
                if (d == null) continue;
                float dx = Mathf.Abs(d.transform.position.x - heroPos.x);
                float dy = Mathf.Abs(d.transform.position.y - heroPos.y);
                if (dx <= maxDx && dy <= maxDy)
                {
                    float distSq = dx * dx + dy * dy;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        best = d;
                    }
                }
            }
            return best;
        }

        public static int CollectNearby(Vector3 heroPos, out int crystalsCollected, out int potionsCollected,
            float maxDx = 3.4f, float maxDy = 1.8f)
        {
            crystalsCollected = 0;
            potionsCollected = 0;
            int count = 0;

            for (int i = ActiveDrops.Count - 1; i >= 0; i--)
            {
                var d = ActiveDrops[i];
                if (d == null) { ActiveDrops.RemoveAt(i); continue; }
                float dx = Mathf.Abs(d.transform.position.x - heroPos.x);
                float dy = Mathf.Abs(d.transform.position.y - heroPos.y);
                if (dx <= maxDx && dy <= maxDy)
                {
                    Vector3 pos = d.transform.position;
                    if (d.kind == LootKind.MagicCrystal)
                    {
                        crystalsCollected += d.amount;
                        GameFeelDirector.Instance?.EmitPickupBurst(pos + Vector3.up * 0.2f, new Color(0.42f, 0.90f, 1f, 1f), 7);
                        GameFeelDirector.Instance?.SpawnShockwaveRing(pos + Vector3.up * 0.1f, new Color(0.42f, 0.88f, 1f, 0.65f), 1.15f, 0.18f);
                    }
                    else
                    {
                        potionsCollected += d.amount;
                        GameFeelDirector.Instance?.EmitPickupBurst(pos + Vector3.up * 0.2f, new Color(0.38f, 0.98f, 0.56f, 1f), 8);
                        GameFeelDirector.Instance?.SpawnShockwaveRing(pos + Vector3.up * 0.1f, new Color(0.38f, 0.98f, 0.56f, 0.65f), 1.20f, 0.18f);
                    }
                    count++;
                    ActiveDrops.RemoveAt(i);
                    Destroy(d.gameObject);
                }
            }

            if (count > 0)
                AudioDirector.Instance?.Play(SfxId.WeaponUnlock, 0.08f);
            return count;
        }

        public static void ClearAll()
        {
            for (int i = ActiveDrops.Count - 1; i >= 0; i--)
            {
                if (ActiveDrops[i] != null)
                    Destroy(ActiveDrops[i].gameObject);
            }
            ActiveDrops.Clear();
        }
    }
}
