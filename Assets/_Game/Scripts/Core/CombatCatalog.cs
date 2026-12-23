using System.Collections.Generic;
using UnityEngine;

namespace Luo2.Core
{
    public enum AttackMotionStyle
    {
        HorizontalStrike,
        OverheadSmash,
        UppercutLaunch
    }

    public sealed class MoveStepSpec
    {
        public AttackMotionStyle Style;
        public float Damage;
        public float PoiseDamage;
        public float Cooldown;
        public float Reach;
        public float LungeSpeed;
        public Vector2 KnockVelocity;
        public bool BreaksShield;
        public float ShieldDamage;
    }

    public sealed class HeroWeaponMoveset
    {
        public MoveStepSpec[] NormalCombo;
        public Color SlashColor;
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
        public bool IsMiniBoss;
        public bool IsElite;
        public bool IsStunImmune;
    }

    /// <summary>
    /// Combat design table. The only moveset consumed at runtime is Luo's
    /// fixed octagon-hammer normal combo (Xia/Zhuo normal attacks and all
    /// skills are form-specific code in HeroPartyDirector); the weapon
    /// switching / wrench / nail-pistol / red-hot movesets were removed
    /// with the cancelled weapon system. Enemy specs are unchanged.
    /// </summary>
    public static class CombatCatalog
    {
        private static readonly HeroWeaponMoveset LuoHammerMoveset = new HeroWeaponMoveset
        {
            SlashColor = new Color(1f, 0.74f, 0.16f),
            NormalCombo = new[]
            {
                new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 28f, PoiseDamage = 26f, Cooldown = 0.38f, Reach = 2.15f, LungeSpeed = 4.2f, KnockVelocity = new Vector2(3.2f, 0.5f), BreaksShield = false, ShieldDamage = 35f },
                new MoveStepSpec { Style = AttackMotionStyle.UppercutLaunch,   Damage = 34f, PoiseDamage = 32f, Cooldown = 0.40f, Reach = 2.20f, LungeSpeed = 3.6f, KnockVelocity = new Vector2(3.0f, 1.0f), BreaksShield = false, ShieldDamage = 35f },
                new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash,    Damage = 52f, PoiseDamage = 48f, Cooldown = 0.54f, Reach = 2.60f, LungeSpeed = 3.2f, KnockVelocity = new Vector2(4.2f, 1.2f), BreaksShield = false, ShieldDamage = 45f }
            }
        };

        private static readonly Dictionary<EnemyId, EnemySpec> Enemies =
            new Dictionary<EnemyId, EnemySpec>
        {
            [EnemyId.Guard] = new EnemySpec
            {
                Id = EnemyId.Guard,
                NameEn = "Riot-Shield Guard",
                NameZh = "持盾保安",
                MaxHp = 210f,
                MaxPoise = 105f,
                MoveSpeed = 2.15f,
                AttackRange = 1.75f,
                PreferredRange = 1.50f,
                Damage = 24f,
                PrimaryTelegraph = TelegraphType.GoldParry,
                HasFrontShield = true
            },
            [EnemyId.WuShuruiTieflingBoss] = new EnemySpec
            {
                Id = EnemyId.WuShuruiTieflingBoss,
                NameEn = "Wu Shurui · Tiefling Enforcer",
                NameZh = "吴书睿 · 斯文败类提夫林",
                MaxHp = 1100f,
                MaxPoise = 240f,
                MoveSpeed = 3.40f,
                AttackRange = 4.6f,
                PreferredRange = 2.6f,
                Damage = 30f,
                PrimaryTelegraph = TelegraphType.GoldParry,
                HasFrontShield = false,
                ThrowsProjectiles = true,
                IsMiniBoss = true,
                IsStunImmune = true
            },
            [EnemyId.GuardGrandpa] = new EnemySpec
            {
                Id = EnemyId.GuardGrandpa,
                NameEn = "Security Guard Grandpa",
                NameZh = "保安大爷",
                MaxHp = 135f,
                MaxPoise = 40f,
                MoveSpeed = 2.35f,
                AttackRange = 1.85f,
                PreferredRange = 1.40f,
                Damage = 12f,
                PrimaryTelegraph = TelegraphType.GoldParry,
                HasFrontShield = false
            }
        };

        public static HeroWeaponMoveset GetLuoHammerMoveset() => LuoHammerMoveset;

        public static EnemySpec GetEnemy(EnemyId id) => Enemies[id];
    }
}
