using System;
using UnityEngine;

namespace Luo2.Core
{
    public enum HeroId
    {
        Luo = 0,
        Xia = 1
    }

    public enum WeaponId
    {
        None = 0,
        Hammer = 1,
        Wrench = 2,
        NailPistol = 3
    }

    public enum EnemyId
    {
        Dancer = 0,
        Guard = 1,
        Delivery = 2
    }

    public enum PoseState
    {
        Idle = 0,
        Run = 1,
        Attack = 2,
        Hurt = 3
    }

    public enum TelegraphType
    {
        None = 0,
        GoldParry = 1,
        RedUnblockable = 2
    }

    public enum SwapActionKind
    {
        None = 0,
        NormalTag = 1,
        GoldParryAssist = 2,
        RedDodgeAssist = 3,
        ChainFinisher = 4
    }

    public enum SfxId
    {
        UiConfirm,
        UiCancel,
        SwingLight,
        SwingHeavy,
        HitFleshLight,
        HitFleshHeavy,
        HitShield,
        ShieldBreak,
        ParryClang,
        SwapWhoosh,
        Jump,
        Land,
        Dash,
        HeroHurt,
        EnemyDown,
        WeaponUnlock,
        CheckpointBell,
        NailFire,
        NailPin,
        NailReload,
        CrateBreak
    }

    /// <summary>
    /// Central named sorting order table (replaces scattered magic numbers).
    /// </summary>
    public static class SortingOrder
    {
        public const int SkyFar = -100;
        public const int CityMid = -70;
        public const int StreetMain = -40;
        public const int Platforms = -30;
        public const int GroundDecals = -25;
        public const int StageProps = -15;
        public const int Shadows = -5;
        public const int Pickups = 5;
        public const int Enemies = 15;
        public const int ActiveHero = 25;
        public const int HeldWeapon = 30;
        public const int Projectiles = 40;
        public const int CombatVfx = 50;
        public const int TelegraphBadges = 60;
    }

    /// <summary>
    /// Locked core combat parameters from PLANNING-BOOK.md.
    /// </summary>
    public static class CombatTuning
    {
        public const float SwapCooldown = 1.50f;
        public const float TagInInvuln = 0.25f;
        public const float RedDodgeInvuln = 0.45f;
        public const float RedBulletTimeDuration = 0.30f;
        public const float RedBulletTimeScale = 0.28f;

        public const float YellowWindup = 0.80f;
        public const float RedWindup = 0.88f;
        public const float GoldParryWindow = 0.40f;

        public const int MaxAssistPoints = 6;
        public const int StartAssistPoints = 3;

        public const float DazeDuration = 5.0f;
        public const float ChainWindowDuration = 2.5f;
        public const int MaxSimultaneousAttackers = 2;

        public const int NailPistolMaxAmmo = 15;
        public const float GunPoiseEfficiency = 0.35f;

        public const float HitstopLight = 0.04f;
        public const float HitstopHeavy = 0.09f;
        public const float HitstopFinisher = 0.14f;

        public const int MaxBloodPuddles = 30;
        public const float MaxBloodAlpha = 0.72f;
    }
}
