using System;
using System.Collections.Generic;

namespace Luo2.Core
{
    /// <summary>
    /// Bilingual EN/ZH text table. Default language is English ("en"), switchable anytime in-game.
    /// </summary>
    public static class Loc
    {
        public static event Action OnLanguageChanged;

        public static bool IsZh => SaveService.Data.language == "zh";

        public static void ToggleLanguage()
        {
            string next = IsZh ? "en" : "zh";
            SaveService.SetLanguage(next);
            OnLanguageChanged?.Invoke();
        }

        public static void SetLanguage(string lang)
        {
            SaveService.SetLanguage(lang);
            OnLanguageChanged?.Invoke();
        }

        private static readonly Dictionary<string, (string en, string zh)> Table =
            new Dictionary<string, (string en, string zh)>
        {
            ["game_title"] = ("LUO XIANG & XIA WEISONG 2", "罗想与夏威松2：勇闯何岗村"),
            ["game_subtitle"] = ("CHAPTER 1: DUSK STREET BREAKTHROUGH", "第一章：暮色街区突围"),
            ["btn_start"] = ("NEW GAME", "开始新游戏"),
            ["btn_continue"] = ("CONTINUE", "继续闯关"),
            ["btn_lang"] = ("中文 / EN", "EN / 中文"),
            ["btn_touch_on"] = ("TOUCH PAD: ON", "触屏按键：开"),
            ["btn_touch_off"] = ("TOUCH PAD: OFF", "触屏按键：关"),
            ["btn_resume"] = ("RESUME", "继续游戏"),
            ["btn_restart"] = ("RESTART CHAPTER", "重新开始本章"),
            ["btn_respawn"] = ("RESPAWN AT BELL", "在铜铃架复活"),
            ["btn_quit"] = ("QUIT", "退出游戏"),

            ["hero_luo"] = ("LUO XIANG", "罗想"),
            ["hero_xia"] = ("XIA WEISONG", "夏威松"),

            ["wpn_none"] = ("BARE FISTS", "赤手空拳"),
            ["wpn_hammer"] = ("OCTAGON SLEDGE", "八角重锤"),
            ["wpn_wrench"] = ("PIPE WRENCH", "重型管钳"),
            ["wpn_pistol"] = ("NAIL PISTOL", "改装射钉枪"),

            ["unlock_prefix"] = ("WEAPON UNLOCKED: ", "拾取解锁武器："),
            ["checkpoint_lit"] = ("BELL SHRINE ACTIVATED - PROGRESS SAVED", "铜铃架已共鸣 · 进度已保存"),

            ["call_parry"] = ("GOLD PARRY ASSIST!", "金闪招架支援！"),
            ["call_dodge"] = ("EXTREME DODGE - BULLET TIME!", "极限闪避 · 子弹时间！"),
            ["call_chain"] = ("CHAIN FINISHER!", "失衡连携追击！"),
            ["call_slam"] = ("METEOR SLAM!", "重坠震地！"),
            ["call_shield_break"] = ("GUARD SHATTERED!", "防暴盾击碎！"),
            ["call_chain_prompt"] = ("TAB / SWAP: CHAIN!", "按 Tab / 换人：发动连携！"),

            ["hint_opening"] = ("Move [A/D]  Jump [Space]  Attack [J]  Dash [K/Shift]  Swap [Tab]",
                                "移动 [A/D]  跳跃 [空格]  攻击 [J]  闪避 [K/Shift]  换人 [Tab]"),
            ["hint_pickup"] = ("Weapons start locked! Walk over glowing weapons to unlock & equip.",
                               "开局无武器！触碰发光武器即可拾取解锁并装备，按 [R] 切换已解锁武器。"),
            ["hint_parry"] = ("GOLD FLASH: Press [Tab] Swap right before impact to Parry!  RED FLASH: Dodge or Swap-Evade!",
                              "金光预警：命中前按 [Tab] 换人触发金闪招架！红光霸体：闪避或换人极限闪避！"),
            ["hint_air_slam"] = ("LUO AIR SLAM: Jump + Hold [S/Down] + [J] to dive-shatter shields!",
                                 "罗想空中下砸：跳跃后按住 [S/下] + [J] 俯冲重砸破盾！"),

            ["pause_title"] = ("PAUSED", "游戏暂停"),
            ["defeat_title"] = ("BOTH HEROES DOWN", "双人倒地"),
            ["victory_title"] = ("CHAPTER 1 CLEARED!", "第一章：城市街道 突围成功！"),
            ["victory_desc"] = ("The bronze bell's trance weakens ahead toward the alley rooftops...",
                                "街头被铜铃控制的居民已清醒，前方通往巷道天台与何岗村……")
        };

        public static string Get(string key)
        {
            if (Table.TryGetValue(key, out var pair))
                return IsZh ? pair.zh : pair.en;
            return key;
        }

        public static string WeaponName(WeaponId id) => id switch
        {
            WeaponId.Hammer => Get("wpn_hammer"),
            WeaponId.Wrench => Get("wpn_wrench"),
            WeaponId.NailPistol => Get("wpn_pistol"),
            _ => Get("wpn_none")
        };

        public static string HeroName(HeroId id) =>
            id == HeroId.Luo ? Get("hero_luo") : Get("hero_xia");
    }
}
