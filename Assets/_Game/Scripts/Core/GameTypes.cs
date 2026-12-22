using System;
using UnityEngine;

namespace Luo2.Core
{
    public enum HeroId
    {
        Luo = 0,
        Xia = 1,
        Zhuo = 2
    }

    public enum CharacterFormId
    {
        None = 0,
        LuoClassic = 1,
        XiaClassic = 2,
        XiaWind = 3,
        ZhuoNinja = 4
    }

    public static class CharacterFormMeta
    {
        public static HeroId GetBaseHero(CharacterFormId form)
        {
            switch (form)
            {
                case CharacterFormId.LuoClassic: return HeroId.Luo;
                case CharacterFormId.XiaClassic:
                case CharacterFormId.XiaWind: return HeroId.Xia;
                case CharacterFormId.ZhuoNinja: return HeroId.Zhuo;
                default: return HeroId.Xia;
            }
        }

        public static string GetFormNameKey(CharacterFormId form)
        {
            switch (form)
            {
                case CharacterFormId.LuoClassic: return "form_luo_classic";
                case CharacterFormId.XiaClassic: return "form_xia_classic";
                case CharacterFormId.XiaWind: return "form_xia_wind";
                case CharacterFormId.ZhuoNinja: return "form_zhuo_ninja";
                default: return "team_empty";
            }
        }

        public static string GetFormDescKey(CharacterFormId form)
        {
            switch (form)
            {
                case CharacterFormId.LuoClassic: return "form_desc_luo_classic";
                case CharacterFormId.XiaClassic: return "form_desc_xia_classic";
                case CharacterFormId.XiaWind: return "form_desc_xia_wind";
                case CharacterFormId.ZhuoNinja: return "form_desc_zhuo_ninja";
                default: return "";
            }
        }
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
        Guard = 0,
        WuShuruiTieflingBoss = 1,
        GuardGrandpa = 2
    }

    public enum PoseState
    {
        Idle = 0,
        Run = 1,
        Jump = 2,
        Dodge = 3,
        AttackA = 4,
        AttackB = 5,
        AttackC = 6,
        Skill = 7,
        SkillRecast = 8,
        Hurt = 9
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

    public enum MusicState
    {
        TitleStory = 0,
        Explore = 1,
        Combat = 2,
        Boss = 3,
        Victory = 4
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
        GuardRage,
        BladeSlash,
        WindCast,
        FistPunch,
        PotionDrink,
        // Ailisi: ElevenLabs SFX pack (appended, do not reorder existing ids)
        HammerCharge,
        HammerFullRelease,
        SwordHit,
        ShurikenThrow,
        UiClick,
        UiOpen,
        DialogueNext,
        Pickup,
        Coin,
        Footstep,
        // Ailisi: enemy SFX pack (appended, do not reorder existing ids)
        GuardAttack,
        ShieldBlock,
        EnemyAlert
    }

    /// <summary>
    /// 2.5D XY Belt-Scroller walkable street depth & stage bounds.
    /// </summary>
    public static class StreetBounds
    {
        public const float LaneMinY = -4.75f;
        public const float LaneMaxY = -3.12f;
        public const float DefaultLaneY = -3.85f;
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
        // VFX render BEHIND heroes/enemies (Y-sorted 12..260) so effects never
        // cover a character's body; they are anchored at weapon/enemy hit points.
        public const int CombatVfx = 10;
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
