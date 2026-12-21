using System.Collections.Generic;
using UnityEngine;

namespace Luo2.Core
{
    public enum AttackMotionStyle
    {
        HorizontalStrike,   // Standard forward punch/slash
        OverheadSmash,      // Luo heavy downward slam + ground quake
        UppercutLaunch,     // Launches enemies high into the air for air-juggle!
        Whirlwind360,       // Xia 360-degree spin hitting BOTH sides!
        SlideCharge,        // Xia low high-speed forward slide dash through enemies
        HookPull,           // Wrench hook pull that drags distant enemies inward!
        ShotgunNailFan,     // Luo 3-nail close-range blast wave + heavy knockback
        BackflipSnipe       // Xia piercing nail shot while back-hopping to kite!
    }

    public sealed class MoveStepSpec
    {
        public AttackMotionStyle Style;
        public float Damage;
        public float PoiseDamage;
        public float Cooldown;
        public float Reach;
        public float LungeSpeed;
        public Vector2 KnockVelocity; // x = horizontal knockback, y = vertical launch!
        public bool BreaksShield;
        public float ShieldDamage;
        public bool CausesWallBowling; // Disabled in V15
        public float SwingStartDeg = 60f;
        public float SwingEndDeg = -35f;
    }

    public sealed class HeroWeaponMoveset
    {
        public string StyleSummaryEn;
        public string StyleSummaryZh;
        public MoveStepSpec[] NormalCombo;
        public MoveStepSpec HoldSignatureMove; // Triggered by holding [J]!
        public MoveStepSpec TagInMove;
        public MoveStepSpec ChainFinisherMove;
        public Color SlashColor;
    }

    public sealed class WeaponSpec
    {
        public WeaponId Id;
        public HeroWeaponMoveset Luo;
        public HeroWeaponMoveset Xia;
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
    /// Authoritative combat design table:
    /// Luo Xiang (heavy powerhouse: overhead quakes, uppercut launchers, bowling knockbacks, shotgun nails)
    /// vs Xia Weisong (agile dwarf technician: 360 whirlwinds, Momentum hammer slide, hook-gather, backflip piercing nails).
    /// </summary>
    public static class CombatCatalog
    {
        private static readonly Dictionary<WeaponId, WeaponSpec> Weapons =
            new Dictionary<WeaponId, WeaponSpec>
        {
            [WeaponId.None] = new WeaponSpec
            {
                Id = WeaponId.None,
                Luo = new HeroWeaponMoveset
                {
                    StyleSummaryEn = "Heavy Brawler: Jab -> Body Hook -> Launching Uppercut | Hold [J]: Bowling Shoulder Tackle",
                    StyleSummaryZh = "重拳格斗：直拳 → 摆拳 → 浮空升龙拳 | 长按 [J]：铁山靠保龄冲撞",
                    SlashColor = new Color(1f, 0.78f, 0.30f),
                    NormalCombo = new[]
                    {
                        new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 16f, PoiseDamage = 14f, Cooldown = 0.32f, Reach = 1.50f, LungeSpeed = 3.0f, KnockVelocity = new Vector2(1.8f, 0.4f) },
                        new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 20f, PoiseDamage = 18f, Cooldown = 0.34f, Reach = 1.55f, LungeSpeed = 3.5f, KnockVelocity = new Vector2(2.4f, 0.6f) },
                        new MoveStepSpec { Style = AttackMotionStyle.UppercutLaunch,   Damage = 32f, PoiseDamage = 28f, Cooldown = 0.48f, Reach = 1.65f, LungeSpeed = 4.2f, KnockVelocity = new Vector2(3.6f, 1.2f), BreaksShield = false }
                    },
                    HoldSignatureMove = new MoveStepSpec
                    {
                        Style = AttackMotionStyle.HorizontalStrike, Damage = 42f, PoiseDamage = 42f, Cooldown = 0.48f, Reach = 1.95f, LungeSpeed = 11.5f,
                        KnockVelocity = new Vector2(13.5f, 3.2f), BreaksShield = true, CausesWallBowling = false
                    },
                    TagInMove = new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash, Damage = 28f, PoiseDamage = 30f, Cooldown = 0.32f, Reach = 2.2f, KnockVelocity = new Vector2(5.5f, 4.5f), BreaksShield = true },
                    ChainFinisherMove = new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash, Damage = 48f, PoiseDamage = 44f, Cooldown = 0.38f, Reach = 2.6f, KnockVelocity = new Vector2(12.5f, 4.8f), BreaksShield = true, CausesWallBowling = false }
                },
                Xia = new HeroWeaponMoveset
                {
                    StyleSummaryEn = "Agile Mechanic: Rapid 4-Hit Blitz | Hold [J]: Rising Spinning Kick",
                    StyleSummaryZh = "灵巧体术：疾风四连快拳 | 长按 [J]：旋风扫堂旋击",
                    SlashColor = new Color(0.35f, 0.90f, 1f),
                    NormalCombo = new[]
                    {
                        new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 11f, PoiseDamage = 9f,  Cooldown = 0.22f, Reach = 1.40f, LungeSpeed = 3.6f, KnockVelocity = new Vector2(1.6f, 0.3f) },
                        new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 12f, PoiseDamage = 10f, Cooldown = 0.24f, Reach = 1.42f, LungeSpeed = 3.8f, KnockVelocity = new Vector2(1.8f, 0.4f) },
                        new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 14f, PoiseDamage = 12f, Cooldown = 0.26f, Reach = 1.48f, LungeSpeed = 4.2f, KnockVelocity = new Vector2(2.0f, 0.6f) },
                        new MoveStepSpec { Style = AttackMotionStyle.Whirlwind360,     Damage = 25f, PoiseDamage = 22f, Cooldown = 0.40f, Reach = 1.85f, LungeSpeed = 5.0f, KnockVelocity = new Vector2(3.8f, 1.1f) }
                    },
                    HoldSignatureMove = new MoveStepSpec
                    {
                        Style = AttackMotionStyle.SlideCharge, Damage = 36f, PoiseDamage = 34f, Cooldown = 0.38f, Reach = 2.0f, LungeSpeed = 14.0f,
                        KnockVelocity = new Vector2(2.2f, 8.8f), BreaksShield = true
                    },
                    TagInMove = new MoveStepSpec { Style = AttackMotionStyle.SlideCharge, Damage = 24f, PoiseDamage = 22f, Cooldown = 0.26f, Reach = 2.3f, LungeSpeed = 12f, KnockVelocity = new Vector2(3.5f, 5.5f) },
                    ChainFinisherMove = new MoveStepSpec { Style = AttackMotionStyle.Whirlwind360, Damage = 44f, PoiseDamage = 32f, Cooldown = 0.32f, Reach = 2.6f, KnockVelocity = new Vector2(8.5f, 6.5f) }
                }
            },

            [WeaponId.Wrench] = new WeaponSpec
            {
                Id = WeaponId.Wrench,
                Luo = new HeroWeaponMoveset
                {
                    StyleSummaryEn = "LUO WRENCH: Crush Swing -> Uppercut Launch -> Overhead Quake | Hold [J]: Jaw Hook Pull-Gather!",
                    StyleSummaryZh = "罗想·管钳：重砸 → 挑飞上勾 → 裂地重劈 | 长按 [J]：钳口钩拽聚怪！",
                    SlashColor = new Color(1f, 0.56f, 0.20f),
                    NormalCombo = new[]
                    {
                        new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 22f, PoiseDamage = 20f, Cooldown = 0.32f, Reach = 1.85f, LungeSpeed = 3.2f, KnockVelocity = new Vector2(2.6f, 0.4f), BreaksShield = false, SwingStartDeg = 65f, SwingEndDeg = -35f },
                        new MoveStepSpec { Style = AttackMotionStyle.UppercutLaunch,   Damage = 26f, PoiseDamage = 24f, Cooldown = 0.34f, Reach = 1.85f, LungeSpeed = 3.8f, KnockVelocity = new Vector2(2.8f, 0.9f), BreaksShield = false, SwingStartDeg = -55f, SwingEndDeg = 70f },
                        new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash,    Damage = 40f, PoiseDamage = 36f, Cooldown = 0.48f, Reach = 2.15f, LungeSpeed = 4.5f, KnockVelocity = new Vector2(4.2f, 1.2f), BreaksShield = false, CausesWallBowling = false, SwingStartDeg = 95f, SwingEndDeg = -55f }
                    },
                    HoldSignatureMove = new MoveStepSpec
                    {
                        Style = AttackMotionStyle.HookPull, Damage = 34f, PoiseDamage = 38f, Cooldown = 0.44f, Reach = 4.2f, LungeSpeed = 1.5f,
                        KnockVelocity = new Vector2(-8.5f, 4.2f), BreaksShield = true, SwingStartDeg = 35f, SwingEndDeg = -25f
                    },
                    TagInMove = new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash, Damage = 34f, PoiseDamage = 42f, Cooldown = 0.34f, Reach = 2.4f, KnockVelocity = new Vector2(7.0f, 5.5f), BreaksShield = true },
                    ChainFinisherMove = new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash, Damage = 56f, PoiseDamage = 54f, Cooldown = 0.40f, Reach = 2.8f, KnockVelocity = new Vector2(14.0f, 5.0f), BreaksShield = true, CausesWallBowling = false }
                },
                Xia = new HeroWeaponMoveset
                {
                    StyleSummaryEn = "XIA WRENCH: Nimble 4-Beat Mechanic Flurry -> 360 Tornado Spin | Hold [J]: Knee-Breaker Slide!",
                    StyleSummaryZh = "夏威松·管钳：高速四连敲击 → 360°旋风回旋扫 | 长按 [J]：贴地滑铲挑飞！",
                    SlashColor = new Color(0.32f, 0.96f, 0.84f),
                    NormalCombo = new[]
                    {
                        new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 14f, PoiseDamage = 12f, Cooldown = 0.22f, Reach = 1.72f, LungeSpeed = 4.4f, KnockVelocity = new Vector2(1.8f, 0.4f), SwingStartDeg = 50f, SwingEndDeg = -30f },
                        new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 16f, PoiseDamage = 14f, Cooldown = 0.24f, Reach = 1.75f, LungeSpeed = 4.6f, KnockVelocity = new Vector2(2.0f, 0.5f), SwingStartDeg = -40f, SwingEndDeg = 45f },
                        new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 18f, PoiseDamage = 16f, Cooldown = 0.26f, Reach = 1.80f, LungeSpeed = 5.2f, KnockVelocity = new Vector2(2.4f, 0.8f), SwingStartDeg = 60f, SwingEndDeg = -40f },
                        new MoveStepSpec { Style = AttackMotionStyle.Whirlwind360,     Damage = 32f, PoiseDamage = 28f, Cooldown = 0.40f, Reach = 2.15f, LungeSpeed = 5.8f, KnockVelocity = new Vector2(3.8f, 1.2f), SwingStartDeg = 160f, SwingEndDeg = -160f }
                    },
                    HoldSignatureMove = new MoveStepSpec
                    {
                        Style = AttackMotionStyle.SlideCharge, Damage = 40f, PoiseDamage = 38f, Cooldown = 0.38f, Reach = 2.25f, LungeSpeed = 15.2f,
                        KnockVelocity = new Vector2(2.5f, 9.5f), BreaksShield = true, SwingStartDeg = -20f, SwingEndDeg = 55f
                    },
                    TagInMove = new MoveStepSpec { Style = AttackMotionStyle.Whirlwind360, Damage = 30f, PoiseDamage = 28f, Cooldown = 0.28f, Reach = 2.45f, LungeSpeed = 10f, KnockVelocity = new Vector2(5.5f, 5.8f) },
                    ChainFinisherMove = new MoveStepSpec { Style = AttackMotionStyle.Whirlwind360, Damage = 52f, PoiseDamage = 40f, Cooldown = 0.34f, Reach = 2.85f, KnockVelocity = new Vector2(9.5f, 7.2f), BreaksShield = true }
                }
            },

            [WeaponId.Hammer] = new WeaponSpec
            {
                Id = WeaponId.Hammer,
                Luo = new HeroWeaponMoveset
                {
                    StyleSummaryEn = "LUO SLEDGE: Heavy Cleave -> Sky-Launch Golf Swing -> Crater Quake | Hold [J]: Home-Run Bowling Blast!",
                    StyleSummaryZh = "罗想·八角锤：霸体重挥 → 冲天高尔夫挑飞 → 陨石裂地砸 | 长按 [J]：全垒打保龄轰飞！",
                    SlashColor = new Color(1f, 0.74f, 0.16f),
                    NormalCombo = new[]
                    {
                        new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 28f, PoiseDamage = 26f, Cooldown = 0.38f, Reach = 2.15f, LungeSpeed = 3.0f, KnockVelocity = new Vector2(3.2f, 0.5f), BreaksShield = false, ShieldDamage = 35f, SwingStartDeg = 80f, SwingEndDeg = -45f },
                        new MoveStepSpec { Style = AttackMotionStyle.UppercutLaunch,   Damage = 34f, PoiseDamage = 32f, Cooldown = 0.40f, Reach = 2.20f, LungeSpeed = 3.6f, KnockVelocity = new Vector2(3.0f, 1.0f), BreaksShield = false, ShieldDamage = 35f, SwingStartDeg = -70f, SwingEndDeg = 85f },
                        new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash,    Damage = 52f, PoiseDamage = 48f, Cooldown = 0.54f, Reach = 2.60f, LungeSpeed = 4.8f, KnockVelocity = new Vector2(4.2f, 1.2f), BreaksShield = false, ShieldDamage = 45f, CausesWallBowling = false, SwingStartDeg = 110f, SwingEndDeg = -60f }
                    },
                    HoldSignatureMove = new MoveStepSpec
                    {
                        Style = AttackMotionStyle.HorizontalStrike, Damage = 64f, PoiseDamage = 72f, Cooldown = 0.58f, Reach = 2.70f, LungeSpeed = 8.5f,
                        KnockVelocity = new Vector2(17.5f, 4.5f), BreaksShield = true, ShieldDamage = 60f, CausesWallBowling = false, SwingStartDeg = 105f, SwingEndDeg = -65f
                    },
                    TagInMove = new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash, Damage = 44f, PoiseDamage = 56f, Cooldown = 0.38f, Reach = 2.65f, KnockVelocity = new Vector2(8.5f, 6.2f), BreaksShield = true },
                    ChainFinisherMove = new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash, Damage = 72f, PoiseDamage = 75f, Cooldown = 0.45f, Reach = 3.1f, KnockVelocity = new Vector2(16.5f, 6.0f), BreaksShield = true, CausesWallBowling = false }
                },
                Xia = new HeroWeaponMoveset
                {
                    StyleSummaryEn = "XIA SLEDGE: Momentum Drag-Slide -> Twin Gyro Spin -> Vaulting Slam | Hold [J]: Spinning Cyclone Rush!",
                    StyleSummaryZh = "夏威松·八角锤：借力拖锤滑冲 → 陀螺回旋扫 → 翻身砸地 | 长按 [J]：大风车高速旋进！",
                    SlashColor = new Color(0.98f, 0.88f, 0.34f),
                    NormalCombo = new[]
                    {
                        new MoveStepSpec { Style = AttackMotionStyle.SlideCharge,   Damage = 22f, PoiseDamage = 22f, Cooldown = 0.28f, Reach = 2.05f, LungeSpeed = 11.5f, KnockVelocity = new Vector2(2.6f, 0.6f), BreaksShield = false, SwingStartDeg = -35f, SwingEndDeg = 45f },
                        new MoveStepSpec { Style = AttackMotionStyle.Whirlwind360,  Damage = 28f, PoiseDamage = 28f, Cooldown = 0.30f, Reach = 2.25f, LungeSpeed = 7.5f,  KnockVelocity = new Vector2(3.2f, 0.8f), BreaksShield = false, SwingStartDeg = 170f, SwingEndDeg = -170f },
                        new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash, Damage = 44f, PoiseDamage = 40f, Cooldown = 0.46f, Reach = 2.35f, LungeSpeed = 6.5f,  KnockVelocity = new Vector2(4.0f, 1.2f), BreaksShield = false, CausesWallBowling = false, SwingStartDeg = 95f, SwingEndDeg = -55f }
                    },
                    HoldSignatureMove = new MoveStepSpec
                    {
                        Style = AttackMotionStyle.Whirlwind360, Damage = 54f, PoiseDamage = 54f, Cooldown = 0.44f, Reach = 2.55f, LungeSpeed = 13.5f,
                        KnockVelocity = new Vector2(10.5f, 7.2f), BreaksShield = true, CausesWallBowling = false, SwingStartDeg = 180f, SwingEndDeg = -180f
                    },
                    TagInMove = new MoveStepSpec { Style = AttackMotionStyle.SlideCharge, Damage = 36f, PoiseDamage = 36f, Cooldown = 0.28f, Reach = 2.4f, LungeSpeed = 13.5f, KnockVelocity = new Vector2(5.0f, 6.5f), BreaksShield = true },
                    ChainFinisherMove = new MoveStepSpec { Style = AttackMotionStyle.Whirlwind360, Damage = 62f, PoiseDamage = 52f, Cooldown = 0.36f, Reach = 2.95f, KnockVelocity = new Vector2(12.0f, 7.5f), BreaksShield = true, CausesWallBowling = false }
                }
            },

            [WeaponId.NailPistol] = new WeaponSpec
            {
                Id = WeaponId.NailPistol,
                Luo = new HeroWeaponMoveset
                {
                    StyleSummaryEn = "LUO NAILGUN: Close-Range Shotgun Nail Spread + Pistol-Butt Bash | Hold [J]: 5-Nail Buckshot Blast!",
                    StyleSummaryZh = "罗想·射钉枪：近距霰弹扇形排钉 + 枪托重砸 | 长按 [J]：五连爆破霰弹轰飞！",
                    SlashColor = new Color(1f, 0.86f, 0.32f),
                    NormalCombo = new[]
                    {
                        new MoveStepSpec { Style = AttackMotionStyle.ShotgunNailFan,   Damage = 24f, PoiseDamage = 12f, Cooldown = 0.34f, Reach = 5.5f, LungeSpeed = 1.0f, KnockVelocity = new Vector2(3.2f, 0.4f), SwingStartDeg = 10f, SwingEndDeg = 22f },
                        new MoveStepSpec { Style = AttackMotionStyle.ShotgunNailFan,   Damage = 26f, PoiseDamage = 14f, Cooldown = 0.36f, Reach = 5.5f, LungeSpeed = 1.2f, KnockVelocity = new Vector2(3.6f, 0.6f), SwingStartDeg = 8f, SwingEndDeg = 26f },
                        new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash,    Damage = 34f, PoiseDamage = 36f, Cooldown = 0.48f, Reach = 1.95f, LungeSpeed = 5.5f, KnockVelocity = new Vector2(4.2f, 1.2f), BreaksShield = false, CausesWallBowling = false, SwingStartDeg = 75f, SwingEndDeg = -45f }
                    },
                    HoldSignatureMove = new MoveStepSpec
                    {
                        Style = AttackMotionStyle.ShotgunNailFan, Damage = 50f, PoiseDamage = 32f, Cooldown = 0.46f, Reach = 6.0f, LungeSpeed = -3.5f,
                        KnockVelocity = new Vector2(11.0f, 3.8f), BreaksShield = true, SwingStartDeg = 5f, SwingEndDeg = 32f
                    },
                    TagInMove = new MoveStepSpec { Style = AttackMotionStyle.ShotgunNailFan, Damage = 32f, PoiseDamage = 24f, Cooldown = 0.30f, Reach = 5.8f, KnockVelocity = new Vector2(7.5f, 2.5f), BreaksShield = true },
                    ChainFinisherMove = new MoveStepSpec { Style = AttackMotionStyle.ShotgunNailFan, Damage = 54f, PoiseDamage = 36f, Cooldown = 0.36f, Reach = 6.2f, KnockVelocity = new Vector2(12.0f, 4.5f), BreaksShield = true }
                },
                Xia = new HeroWeaponMoveset
                {
                    StyleSummaryEn = "XIA NAILGUN: Rapid Piercing Long-Range Nails + Agile Evasive Backflip | Hold [J]: Backflip Triple Piercer!",
                    StyleSummaryZh = "夏威松·射钉枪：远程穿透高速连钉 + 灵巧游走 | 长按 [J]：后空翻三连贯穿钉！",
                    SlashColor = new Color(0.45f, 0.96f, 1f),
                    NormalCombo = new[]
                    {
                        new MoveStepSpec { Style = AttackMotionStyle.BackflipSnipe, Damage = 18f, PoiseDamage = 8f,  Cooldown = 0.24f, Reach = 8.5f, LungeSpeed = 0f,    KnockVelocity = new Vector2(1.6f, 0.3f), SwingStartDeg = 4f, SwingEndDeg = 14f },
                        new MoveStepSpec { Style = AttackMotionStyle.BackflipSnipe, Damage = 20f, PoiseDamage = 9f,  Cooldown = 0.26f, Reach = 8.5f, LungeSpeed = 0f,    KnockVelocity = new Vector2(1.8f, 0.4f), SwingStartDeg = 4f, SwingEndDeg = 16f },
                        new MoveStepSpec { Style = AttackMotionStyle.BackflipSnipe, Damage = 28f, PoiseDamage = 14f, Cooldown = 0.38f, Reach = 9.0f, LungeSpeed = -5.0f, KnockVelocity = new Vector2(2.8f, 0.8f), SwingStartDeg = 2f, SwingEndDeg = 22f }
                    },
                    HoldSignatureMove = new MoveStepSpec
                    {
                        Style = AttackMotionStyle.BackflipSnipe, Damage = 48f, PoiseDamage = 24f, Cooldown = 0.38f, Reach = 9.5f, LungeSpeed = -9.5f,
                        KnockVelocity = new Vector2(4.5f, 3.2f), BreaksShield = false, SwingStartDeg = 0f, SwingEndDeg = 28f
                    },
                    TagInMove = new MoveStepSpec { Style = AttackMotionStyle.BackflipSnipe, Damage = 30f, PoiseDamage = 18f, Cooldown = 0.24f, Reach = 8.8f, LungeSpeed = -5.5f, KnockVelocity = new Vector2(3.5f, 2.5f) },
                    ChainFinisherMove = new MoveStepSpec { Style = AttackMotionStyle.BackflipSnipe, Damage = 50f, PoiseDamage = 30f, Cooldown = 0.30f, Reach = 9.5f, LungeSpeed = -6.0f, KnockVelocity = new Vector2(6.5f, 4.0f) }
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
                MaxHp = 120f,
                MaxPoise = 65f,
                MoveSpeed = 2.90f,
                AttackRange = 1.65f,
                PreferredRange = 1.45f,
                Damage = 18f,
                PrimaryTelegraph = TelegraphType.GoldParry
            },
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
            [EnemyId.Delivery] = new EnemySpec
            {
                Id = EnemyId.Delivery,
                NameEn = "Express Rider",
                NameZh = "狂飙外卖员",
                MaxHp = 135f,
                MaxPoise = 60f,
                MoveSpeed = 3.30f,
                AttackRange = 5.4f,
                PreferredRange = 4.1f,
                Damage = 20f,
                PrimaryTelegraph = TelegraphType.RedUnblockable,
                ThrowsProjectiles = true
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

        /// <summary>
        /// Special locked bare-fist berserk moveset when Luo Xiang erupts into Red-Hot Shirtless Form!
        /// </summary>
        public static readonly HeroWeaponMoveset LuoRedHotBerserkMoveset = new HeroWeaponMoveset
        {
            StyleSummaryEn = "RED-HOT BERSERK [WEAPON LOCKED]: Savage Haymaker -> Volcanic Uppercut -> Earth-Shatter Double Fist | Hold [J]: Meteor Tackle!",
            StyleSummaryZh = "【红温爆衣·狂拳锁定】狂兽摆拳 → 熔岩升龙 → 双拳轰地波 | 长按 [J]：蛮牛破城冲撞！",
            SlashColor = new Color(1f, 0.24f, 0.14f),
            NormalCombo = new[]
            {
                new MoveStepSpec { Style = AttackMotionStyle.HorizontalStrike, Damage = 34f, PoiseDamage = 30f, Cooldown = 0.32f, Reach = 1.95f, LungeSpeed = 6.2f, KnockVelocity = new Vector2(3.0f, 0.5f), BreaksShield = false },
                new MoveStepSpec { Style = AttackMotionStyle.UppercutLaunch,   Damage = 40f, PoiseDamage = 36f, Cooldown = 0.34f, Reach = 2.05f, LungeSpeed = 6.8f, KnockVelocity = new Vector2(3.2f, 0.9f), BreaksShield = false },
                new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash,    Damage = 58f, PoiseDamage = 52f, Cooldown = 0.48f, Reach = 2.65f, LungeSpeed = 7.5f, KnockVelocity = new Vector2(4.2f, 1.2f), BreaksShield = false, CausesWallBowling = false }
            },
            HoldSignatureMove = new MoveStepSpec
            {
                Style = AttackMotionStyle.HorizontalStrike, Damage = 76f, PoiseDamage = 75f, Cooldown = 0.40f, Reach = 2.75f, LungeSpeed = 15.5f,
                KnockVelocity = new Vector2(18.5f, 5.2f), BreaksShield = true, CausesWallBowling = false
            },
            TagInMove = new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash, Damage = 52f, PoiseDamage = 58f, Cooldown = 0.26f, Reach = 2.6f, KnockVelocity = new Vector2(9.5f, 6.5f), BreaksShield = true },
            ChainFinisherMove = new MoveStepSpec { Style = AttackMotionStyle.OverheadSmash, Damage = 84f, PoiseDamage = 85f, Cooldown = 0.32f, Reach = 3.2f, KnockVelocity = new Vector2(17.5f, 6.8f), BreaksShield = true, CausesWallBowling = false }
        };

        public static HeroWeaponMoveset GetMoveset(HeroId hero, WeaponId weapon, bool luoRedHotActive = false)
        {
            if (hero == HeroId.Luo && luoRedHotActive)
                return LuoRedHotBerserkMoveset;
            if (!Weapons.TryGetValue(weapon, out var spec))
                spec = Weapons[WeaponId.None];
            return hero == HeroId.Luo ? spec.Luo : spec.Xia;
        }

        public static EnemySpec GetEnemy(EnemyId id) => Enemies[id];
    }
}
