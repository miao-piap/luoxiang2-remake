using UnityEngine;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Party vitals and progression state, split out of
    /// HeroPartyDirector: hero HP, potions, magic crystals, unlock
    /// flags and skill/swap cooldown timers. Pure data plus clamping;
    /// the director owns scene objects, events and presentation.
    /// </summary>
    internal sealed class HeroVitalsState
    {
        public const int StartPotions = 3;
        public const int MaxPotionsValue = 9;

        public float LuoHp { get; set; } = 220f;
        public float LuoMaxHp => 220f;
        public float XiaHp { get; set; } = 180f;
        public float XiaMaxHp => 180f;
        public float ZhuoHp { get; set; } = 190f;
        public float ZhuoMaxHp => 190f;

        public float GetHp(HeroId id) => id == HeroId.Luo ? LuoHp : (id == HeroId.Zhuo ? ZhuoHp : XiaHp);
        public float GetMaxHp(HeroId id) => id == HeroId.Luo ? LuoMaxHp : (id == HeroId.Zhuo ? ZhuoMaxHp : XiaMaxHp);

        public void SetHp(HeroId id, float val)
        {
            if (id == HeroId.Luo) LuoHp = Mathf.Clamp(val, 0f, LuoMaxHp);
            else if (id == HeroId.Zhuo) ZhuoHp = Mathf.Clamp(val, 0f, ZhuoMaxHp);
            else XiaHp = Mathf.Clamp(val, 0f, XiaMaxHp);
        }

        public void FullHeal()
        {
            LuoHp = LuoMaxHp;
            XiaHp = XiaMaxHp;
            ZhuoHp = ZhuoMaxHp;
        }

        public void HealAlive(float amount)
        {
            if (LuoHp > 0f) LuoHp = Mathf.Min(LuoMaxHp, LuoHp + amount);
            if (XiaHp > 0f) XiaHp = Mathf.Min(XiaMaxHp, XiaHp + amount);
            if (ZhuoHp > 0f) ZhuoHp = Mathf.Min(ZhuoMaxHp, ZhuoHp + amount);
        }

        public int PotionCount { get; set; } = StartPotions;
        public int MagicCrystals { get; set; }

        // Unlock flags (tutorial / shop progression).
        public bool AttackAndDodgeUnlocked { get; set; }
        public bool PartnerSwapUnlocked { get; set; }
        public bool PotionUnlocked { get; set; }
        public bool LuoSkillUnlocked { get; set; }
        public bool ShopUnlocked { get; set; }
        public bool XiaWindUnlocked { get; set; }
        public bool TeamUnlocked { get; set; }
        public bool ZhuoUnlocked { get; set; }

        // Cooldown timers (seconds remaining).
        public float LuoSkillCooldownRemaining { get; set; }
        public float XiaSkillCooldownRemaining { get; set; }
        public float ZhuoSkillCooldownRemaining { get; set; }
        public float SwapCooldownRemaining { get; set; }

        public void ResetForNewRun()
        {
            FullHeal();
            PotionCount = StartPotions;
            MagicCrystals = 0;
            AttackAndDodgeUnlocked = false;
            PartnerSwapUnlocked = false;
            PotionUnlocked = false;
            LuoSkillUnlocked = false;
            ShopUnlocked = false;
            XiaWindUnlocked = false;
            TeamUnlocked = false;
            ZhuoUnlocked = false;
            ResetCooldowns();
        }

        public void ResetCooldowns()
        {
            LuoSkillCooldownRemaining = 0f;
            XiaSkillCooldownRemaining = 0f;
            ZhuoSkillCooldownRemaining = 0f;
            SwapCooldownRemaining = 0f;
        }

        // Swap cooldown runs on unscaled time (usable during hitstop),
        // skill cooldowns on scaled game time.
        public void TickCooldowns(float dt, float unscaledDt)
        {
            if (SwapCooldownRemaining > 0f) SwapCooldownRemaining = Mathf.Max(0f, SwapCooldownRemaining - unscaledDt);
            if (LuoSkillCooldownRemaining > 0f) LuoSkillCooldownRemaining = Mathf.Max(0f, LuoSkillCooldownRemaining - dt);
            if (XiaSkillCooldownRemaining > 0f) XiaSkillCooldownRemaining = Mathf.Max(0f, XiaSkillCooldownRemaining - dt);
            if (ZhuoSkillCooldownRemaining > 0f) ZhuoSkillCooldownRemaining = Mathf.Max(0f, ZhuoSkillCooldownRemaining - dt);
        }
    }
}
