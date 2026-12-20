using System.Collections.Generic;
using UnityEngine;

namespace Luo2.Core
{
    public sealed class HeroWeaponProfile
    {
        public float[] ComboDamage;
        public float[] ComboPoise;
        public float[] ComboCooldown;
        public float Reach;
        public bool BreaksShieldFast;
        public bool IsRanged;
        public float TagInDamage;
        public float TagInPoise;
        public float ChainDamage;
        public float ChainPoise;
        public Color SlashColor;
    }

    public sealed class WeaponSpec
    {
        public WeaponId Id;
        public HeroWeaponProfile Luo;
        public HeroWeaponProfile Xia;
    }

    public sealed class EnemySpec
    {
        public EnemyId Id;
        public string NameEn;
        public string NameZh;
        public float MaxHp;
        public float MaxPoise;
        public float MoveSpeed;
        public float AttackRange;
        public float PreferredRange;
        public float Damage;
        public TelegraphType PrimaryTelegraph;
        public bool HasFrontShield;
        public bool ThrowsProjectiles;
    }

    /// <summary>
    /// Single authoritative catalog for weapons (shared pool, distinct Luo vs Xia movesets)
    /// and Chapter 1 enemies (distinct non-recolored archetypes).
    /// </summary>
    public static class CombatCatalog
    {
        private static readonly Dictionary<WeaponId, WeaponSpec> Weapons =
            new Dictionary<WeaponId, WeaponSpec>
        {
            [WeaponId.None] = new WeaponSpec
            {
                Id = WeaponId.None,
                Luo = new HeroWeaponProfile
                {
                    ComboDamage = new[] { 14f, 16f, 24f },
                    ComboPoise = new[] { 14f, 16f, 26f },
                    ComboCooldown = new[] { 0.34f, 0.34f, 0.50f },
                    Reach = 1.45f,
                    TagInDamage = 22f, TagInPoise = 28f,
                    ChainDamage = 36f, ChainPoise = 35f,
                    SlashColor = new Color(1f, 0.78f, 0.32f)
                },
                Xia = new HeroWeaponProfile
                {
                    ComboDamage = new[] { 9f, 10f, 12f, 17f },
                    ComboPoise = new[] { 7f, 8f, 9f, 15f },
                    ComboCooldown = new[] { 0.17f, 0.17f, 0.18f, 0.32f },
                    Reach = 1.35f,
                    TagInDamage = 18f, TagInPoise = 16f,
                    ChainDamage = 32f, ChainPoise = 22f,
                    SlashColor = new Color(0.35f, 0.88f, 1f)
                }
            },
            [WeaponId.Wrench] = new WeaponSpec
            {
                Id = WeaponId.Wrench,
                Luo = new HeroWeaponProfile
                {
                    ComboDamage = new[] { 22f, 25f, 36f },
                    ComboPoise = new[] { 24f, 28f, 42f },
                    ComboCooldown = new[] { 0.36f, 0.38f, 0.52f },
                    Reach = 1.75f,
                    BreaksShieldFast = true,
                    TagInDamage = 30f, TagInPoise = 42f,
                    ChainDamage = 48f, ChainPoise = 48f,
                    SlashColor = new Color(1f, 0.55f, 0.22f)
                },
                Xia = new HeroWeaponProfile
                {
                    ComboDamage = new[] { 13f, 14f, 16f, 24f },
                    ComboPoise = new[] { 11f, 12f, 14f, 24f },
                    ComboCooldown = new[] { 0.16f, 0.16f, 0.18f, 0.30f },
                    Reach = 1.68f,
                    BreaksShieldFast = false,
                    TagInDamage = 24f, TagInPoise = 24f,
                    ChainDamage = 42f, ChainPoise = 30f,
                    SlashColor = new Color(0.42f, 0.95f, 0.85f)
                }
            },
            [WeaponId.Hammer] = new WeaponSpec
            {
                Id = WeaponId.Hammer,
                Luo = new HeroWeaponProfile
                {
                    ComboDamage = new[] { 30f, 34f, 52f },
                    ComboPoise = new[] { 34f, 38f, 60f },
                    ComboCooldown = new[] { 0.46f, 0.48f, 0.65f },
                    Reach = 2.05f,
                    BreaksShieldFast = true,
                    TagInDamage = 38f, TagInPoise = 54f,
                    ChainDamage = 64f, ChainPoise = 65f,
                    SlashColor = new Color(1f, 0.72f, 0.18f)
                },
                Xia = new HeroWeaponProfile
                {
                    ComboDamage = new[] { 18f, 20f, 30f },
                    ComboPoise = new[] { 16f, 18f, 28f },
                    ComboCooldown = new[] { 0.26f, 0.26f, 0.40f },
                    Reach = 1.90f,
                    BreaksShieldFast = true,
                    TagInDamage = 28f, TagInPoise = 30f,
                    ChainDamage = 50f, ChainPoise = 38f,
                    SlashColor = new Color(0.98f, 0.84f, 0.35f)
                }
            },
            [WeaponId.NailPistol] = new WeaponSpec
            {
                Id = WeaponId.NailPistol,
                Luo = new HeroWeaponProfile
                {
                    ComboDamage = new[] { 22f, 22f, 32f },
                    ComboPoise = new[] { 9f, 9f, 16f },
                    ComboCooldown = new[] { 0.32f, 0.32f, 0.46f },
                    Reach = 7.2f,
                    IsRanged = true,
                    TagInDamage = 28f, TagInPoise = 22f,
                    ChainDamage = 46f, ChainPoise = 28f,
                    SlashColor = new Color(1f, 0.88f, 0.35f)
                },
                Xia = new HeroWeaponProfile
                {
                    ComboDamage = new[] { 14f, 14f, 18f },
                    ComboPoise = new[] { 6f, 6f, 10f },
                    ComboCooldown = new[] { 0.18f, 0.18f, 0.26f },
                    Reach = 8.0f,
                    IsRanged = true,
                    TagInDamage = 24f, TagInPoise = 18f,
                    ChainDamage = 44f, ChainPoise = 24f,
                    SlashColor = new Color(0.50f, 0.96f, 1f)
                }
            }
        };

        private static readonly Dictionary<EnemyId, EnemySpec> Enemies =
            new Dictionary<EnemyId, EnemySpec>
        {
            [EnemyId.Dancer] = new EnemySpec
            {
                Id = EnemyId.Dancer,
                NameEn = "Square-Dance Auntie",
                NameZh = "广场舞阿姨",
                MaxHp = 95f,
                MaxPoise = 38f,
                MoveSpeed = 2.3f,
                AttackRange = 1.65f,
                PreferredRange = 1.45f,
                Damage = 11f,
                PrimaryTelegraph = TelegraphType.GoldParry,
                HasFrontShield = false,
                ThrowsProjectiles = false
            },
            [EnemyId.Guard] = new EnemySpec
            {
                Id = EnemyId.Guard,
                NameEn = "Riot-Shield Guard",
                NameZh = "持盾保安",
                MaxHp = 155f,
                MaxPoise = 72f,
                MoveSpeed = 1.75f,
                AttackRange = 1.75f,
                PreferredRange = 1.50f,
                Damage = 15f,
                PrimaryTelegraph = TelegraphType.GoldParry,
                HasFrontShield = true,
                ThrowsProjectiles = false
            },
            [EnemyId.Delivery] = new EnemySpec
            {
                Id = EnemyId.Delivery,
                NameEn = "Express Rider",
                NameZh = "狂飙外卖员",
                MaxHp = 115f,
                MaxPoise = 44f,
                MoveSpeed = 2.85f,
                AttackRange = 5.4f,
                PreferredRange = 4.2f,
                Damage = 13f,
                PrimaryTelegraph = TelegraphType.RedUnblockable,
                HasFrontShield = false,
                ThrowsProjectiles = true
            }
        };

        public static HeroWeaponProfile GetProfile(HeroId hero, WeaponId weapon)
        {
            if (!Weapons.TryGetValue(weapon, out var spec))
                spec = Weapons[WeaponId.None];
            return hero == HeroId.Luo ? spec.Luo : spec.Xia;
        }

        public static EnemySpec GetEnemy(EnemyId id) => Enemies[id];
    }
}
