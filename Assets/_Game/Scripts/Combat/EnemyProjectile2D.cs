using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Thrown enemy projectile (e.g. Express Rider's thermal meal box).
    /// </summary>
    public sealed class EnemyProjectile2D : MonoBehaviour
    {
        public float damage = 11f;
        public Vector2 velocity;
        public float gravity = 8.5f;
        public float floorY = -3.2f;
        public float laneY = -3.25f;
        public float altitude = 1.15f;
        public bool spawnOilOnLand;
        public bool isArcLob;

        private float _life = 4.0f;

        private void OnEnable()
        {
            if (!CombatTokenPool.ActiveEnemyProjectiles.Contains(this))
                CombatTokenPool.ActiveEnemyProjectiles.Add(this);
        }

        private void OnDestroy()
        {
            CombatTokenPool.ActiveEnemyProjectiles.Remove(this);
        }

        public void DeflectDestroy()
        {
            GameFeelDirector.Instance?.SpawnShockwaveRing(transform.position, new Color(0.4f, 0.95f, 1f, 0.85f), 0.9f, 0.16f);
            Destroy(gameObject);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (isArcLob)
            {
                // 2.5D lobbed meal box: moves linearly toward target laneY while visual altitude arcs under gravity!
                float x = transform.position.x + velocity.x * dt;
                velocity.y -= gravity * dt;
                altitude += velocity.y * dt;
                transform.position = new Vector3(x, laneY + Mathf.Max(0f, altitude), 0f);
                transform.Rotate(0f, 0f, -360f * dt * Mathf.Sign(velocity.x));

                if (altitude <= 0f)
                {
                    if (spawnOilOnLand && GameFeelDirector.Instance != null && GameFeelDirector.Instance.oilPuddleSprite != null)
                    {
                        StreetGroundHazard2D.Spawn(
                            GroundZoneKind.ChiliOilPuddle,
                            new Vector3(x, laneY, 0f),
                            GameFeelDirector.Instance.oilPuddleSprite,
                            duration: 4.0f,
                            radiusX: 1.05f,
                            radiusY: 0.48f,
                            damage: 4f,
                            color: new Color(1f, 1f, 1f, 0.92f));
                    }
                    GameFeelDirector.Instance?.EmitDustPuff(new Vector3(x, laneY, 0f), 4, new Color(0.95f, 0.56f, 0.28f, 0.7f));
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                // Flat 2.5D directional projectile (Hellfire orbs traveling across Y-lanes!)
                Vector3 pos = transform.position + (Vector3)(velocity * dt);
                laneY = pos.y - 1.15f;
                transform.position = pos;
                transform.Rotate(0f, 0f, -220f * dt * Mathf.Sign(velocity.x));
            }

            var party = HeroPartyDirector.Instance;
            if (party != null && party.ActiveHero != null)
            {
                float heroX = party.ActiveHero.transform.position.x;
                float heroY = party.ActiveHero.transform.position.y;
                float heroAlt = party.ActiveHero.Altitude;
                if (isArcLob)
                {
                    if (Mathf.Abs(transform.position.x - heroX) <= 0.72f &&
                        Mathf.Abs(laneY - heroY) <= 0.52f &&
                        altitude <= heroAlt + 1.6f)
                    {
                        party.ApplyHeroDamage(damage, velocity.x >= 0f ? 1 : -1, false);
                        Destroy(gameObject);
                    }
                }
                else
                {
                    if (Mathf.Abs(transform.position.x - heroX) <= 0.72f &&
                        Mathf.Abs(transform.position.y - (heroY + heroAlt + 1.05f)) <= 0.78f)
                    {
                        party.ApplyHeroDamage(damage, velocity.x >= 0f ? 1 : -1, false);
                        Destroy(gameObject);
                    }
                }
            }
        }
    }
}
