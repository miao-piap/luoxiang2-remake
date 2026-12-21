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
        Delivery = 2,
        WuShuruiTieflingBoss = 3,
        GuardGrandpa = 4
    }

    public enum PoseState
    {
        Idle = 0,
        Run = 1,
        AttackA = 2,
        AttackB = 3,
        Hurt = 4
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
        AssistRelayTag = 2,
        GoldParryAssist = 3,
        RedDodgeAssist = 4,
        ChainFinisher = 5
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
        CrateBreak,
        WrenchHit,
        HammerHit,
        PistolFire,
        DoorLocked,
        DoorOpen,
        GuardRage
    }

    /// <summary>
    /// 2.5D XY Belt-Scroller walkable street depth & stage bounds.
    /// </summary>
    public static class StreetBounds
    {
        public const float LaneMinY = -4.25f;
        public const float LaneMaxY = -2.25f;
        public const float DefaultLaneY = -3.25f;
        public const float LaneDepthHitTolerance = 0.78f;
        public const float LaneWideHitTolerance = 1.18f;
        public const float EntranceMinX = -23.0f;
        public const float WorldLength = 220f;
    }

    /// <summary>
    /// Central named sorting order table (2.5D Y-sorted actors occupy orders 12..260).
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
        public const int AssistGhostHero = 20;
        public const int ActiveHero = 25;
        public const int HeldWeapon = 27;
        public const int HeroFingerOverlay = 29;
        public const int DwarfShoulderCannon = 31;
        public const int Projectiles = 280;
        public const int CombatVfx = 300;
        public const int TelegraphBadges = 320;
    }

    /// <summary>
    /// Core combat & Chapter 1 progression tuning.
    /// </summary>
    public static class CombatTuning
    {
        public const float SwapCooldown = 2.60f;
        public const float DualRelayCooldown = 4.50f;
        public const float TagInInvuln = 0.15f;
        public const float RedDodgeInvuln = 0.45f;
        public const float RedBulletTimeDuration = 0.30f;
        public const float RedBulletTimeScale = 0.28f;

        public const float YellowWindup = 0.62f;
        public const float RedWindup = 0.72f;
        public const float GoldParryWindow = 0.42f;

        public const int MaxAssistPoints = 4;
        public const int StartAssistPoints = 2;
        public const int HitsPerAssistPoint = 8;

        public const float DazeDuration = 4.2f;
        public const float ChainWindowDuration = 2.5f;
        public const int MaxSimultaneousAttackers = 3;

        public const int NailPistolMaxAmmo = 15;
        public const float GunPoiseEfficiency = 0.35f;

        public const float HitstopLight = 0.04f;
        public const float HitstopHeavy = 0.09f;
        public const float HitstopFinisher = 0.14f;

        public const int MaxBloodPuddles = 30;
        public const float MaxBloodAlpha = 0.72f;

        public const float ChargeHoldThreshold = 0.28f;
        public const int NailsForDetonation = 2;

        // Hero Unique Trait & Ultimate Parameters (V11: ~3.5x slower purposeful pacing!)
        public const float MaxTraitGauge = 100f;
        public const float LuoRedHotDuration = 12.0f;
        public const float LuoRedHotDamageMultiplier = 1.55f;
        public const float XiaOverdriveDuration = 12.0f;
        public const float MaxUltimateGauge = 100f;
        public const float TraitPerNormalHit = 2.5f;
        public const float TraitPerHeavyHit = 4.5f;
        public const float UltPerNormalHit = 1.8f;
        public const float UltPerHeavyHit = 3.0f;
        public const float TraitPerParry = 10f;
        public const float UltPerParry = 8f;
        public const float TraitPerHurt = 8f;
        public const float UltPerHurt = 2f;
    }
}
