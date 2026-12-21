using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// Pure uGUI HUD (1920x1080 CanvasScaler + SafeAreaFitter):
    /// Shows Active Hero + Standby Partner, Single Weapon Slot + per-hero live Moveset Style Tag,
    /// Style Rank Badge (C -> SSS), Boss HP & Poise Banner at top-center, and contextual hints!
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [Header("Sprites")]
        public Sprite luoPortrait;
        public Sprite luoRagePortrait;
        public Sprite xiaPortrait;
        public Sprite hammerSprite;
        public Sprite wrenchSprite;
        public Sprite pistolSprite;
        public Sprite fistsIconSprite;

        [Header("Top-Left Party Widgets")]
        public Image activePortraitImg;
        public Text activeHeroNameText;
        public Image hpGhostFillImg;
        public Image hpFillImg;
        public Text hpNumberText;
        public Image[] dashChargeImgs;
        public Image traitFillImg;
        public Text traitLabelText;
        public Image ultFillImg;
        public Text ultLabelText;

        public GameObject standbyPartnerRoot;
        public Image standbyPortraitImg;
        public Image swapCooldownOverlay;
        public Image chainPulseBorder;
        public Image[] assistPointImgs;
        public GameObject traitBarRoot;
        public GameObject ultBarRoot;

        [Header("Top-Right Single Weapon Slot & Hero Moveset Tag")]
        public Image weaponIconImg;
        public Text weaponNameText;
        public Text movesetSummaryText;
        public GameObject weaponCycleBadge;
        public GameObject ammoBarRoot;
        public Text ammoCountText;
        public Button pauseButton;

        [Header("Top-Center Sub-Stage, Boss Bar & Counter")]
        public Text subStageText;
        public GameObject bossBarRoot;
        public Text bossNameText;
        public Image bossHpFillImg;
        public Image bossPoiseFillImg;
        public GameObject patrolCounterRoot;
        public Text enemiesLeftText;

        [Header("Style Rank, Combo & Callouts")]
        public Text styleRankText;
        public Text comboText;
        public Text calloutText;
        public Text hintText;

        private float _ghostHpFrac = 1f;
        private float _calloutTimer;

        private void Start()
        {
            if (HeroPartyDirector.Instance != null)
                HeroPartyDirector.Instance.OnCombatCallout += ShowCallout;

            if (pauseButton != null)
                pauseButton.onClick.AddListener(() => InputIntentSource.Instance?.TouchPause());
        }

        private void OnDestroy()
        {
            if (HeroPartyDirector.Instance != null)
                HeroPartyDirector.Instance.OnCombatCallout -= ShowCallout;
        }

        public void ShowCallout(string message, Color color)
        {
            if (calloutText == null) return;
            // Presentation Mutex: never overlap transient callout on top of Boss Title Card!
            if (DialogueBannerView.Instance != null && DialogueBannerView.Instance.IsBossCardVisible)
                return;
            calloutText.text = message;
            calloutText.color = color;
            calloutText.gameObject.SetActive(true);
            _calloutTimer = 1.65f;
        }

        private void LateUpdate()
        {
            var party = HeroPartyDirector.Instance;
            if (party == null) return;

            bool isLuo = party.ActiveHeroId == HeroId.Luo;
            Sprite luoCurrentPort = (party.IsLuoRedHot && luoRagePortrait != null) ? luoRagePortrait : luoPortrait;
            if (activePortraitImg != null)
                activePortraitImg.sprite = isLuo ? luoCurrentPort : xiaPortrait;
            if (standbyPortraitImg != null)
                standbyPortraitImg.sprite = isLuo ? xiaPortrait : luoCurrentPort;

            if (activeHeroNameText != null)
                activeHeroNameText.text = Loc.HeroName(party.ActiveHeroId, party.IsActiveHeroTransformed);

            float hpFrac = party.ActiveMaxHp > 0f ? Mathf.Clamp01(party.ActiveHp / party.ActiveMaxHp) : 0f;
            _ghostHpFrac = Mathf.MoveTowards(_ghostHpFrac, hpFrac, Time.unscaledDeltaTime * 0.55f);
            if (_ghostHpFrac < hpFrac) _ghostHpFrac = hpFrac;

            if (hpFillImg != null)
            {
                hpFillImg.fillAmount = hpFrac;
                hpFillImg.color = hpFrac < 0.3f
                    ? new Color(0.95f, 0.32f, 0.30f)
                    : new Color(0.24f, 0.86f, 0.48f);
            }
            if (hpGhostFillImg != null)
                hpGhostFillImg.fillAmount = _ghostHpFrac;

            if (hpNumberText != null)
                hpNumberText.text = $"{Mathf.CeilToInt(party.ActiveHp)} / {Mathf.RoundToInt(party.ActiveMaxHp)}";

            int dashes = party.ActiveHero != null ? party.ActiveHero.DashCharges : 2;
            if (dashChargeImgs != null)
            {
                for (int i = 0; i < dashChargeImgs.Length; i++)
                {
                    if (dashChargeImgs[i] == null) continue;
                    dashChargeImgs[i].color = i < dashes
                        ? new Color(0.35f, 0.90f, 1f, 0.96f)
                        : new Color(0.22f, 0.25f, 0.32f, 0.65f);
                }
            }

            // Ubisoft-Style Progressive HUD Visibility: only show widgets once unlocked!
            if (traitBarRoot != null) traitBarRoot.SetActive(party.TraitGaugeUnlocked);
            if (ultBarRoot != null) ultBarRoot.SetActive(party.UltimateUnlocked);
            if (standbyPartnerRoot != null) standbyPartnerRoot.SetActive(party.PartnerSwapUnlocked);

            // Unique Hero Trait Gauge (Luo Red-Hot Rage / Xia Dwarven Forge)
            if (traitFillImg != null)
            {
                traitFillImg.fillAmount = party.ActiveTraitRatio;
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 10f);
                if (isLuo)
                {
                    traitFillImg.color = party.IsLuoRedHot
                        ? new Color(1f, 0.20f * pulse, 0.12f, 1f)
                        : new Color(0.92f, 0.34f, 0.16f, 0.95f);
                    traitFillImg.rectTransform.localScale = party.IsLuoRedHot
                        ? new Vector3(1f, 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 12f), 1f)
                        : Vector3.one;
                }
                else
                {
                    traitFillImg.color = party.IsXiaOverdrive
                        ? new Color(0.42f, 0.98f * pulse, 1f, 1f)
                        : new Color(0.22f, 0.72f, 0.95f, 0.95f);
                    traitFillImg.rectTransform.localScale = party.IsXiaOverdrive
                        ? new Vector3(1f, 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 12f), 1f)
                        : Vector3.one;
                }
            }
            if (traitLabelText != null)
            {
                if (isLuo)
                    traitLabelText.text = Loc.Get(party.IsLuoRedHot ? "gauge_luo_active" : "gauge_luo_label");
                else
                    traitLabelText.text = Loc.Get(party.IsXiaOverdrive ? "gauge_xia_active" : "gauge_xia_label");
            }

            // Shared Ultimate Gauge
            if (ultFillImg != null)
            {
                ultFillImg.fillAmount = party.UltimateRatio;
                if (party.IsUltimateReady)
                {
                    float p = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 11f);
                    ultFillImg.color = new Color(1f, 0.84f * p, 0.20f, 1f);
                }
                else
                {
                    ultFillImg.color = new Color(0.64f, 0.42f, 0.96f, 0.95f);
                }
            }
            if (ultLabelText != null)
            {
                if (party.IsUltimateReady)
                    ultLabelText.text = Loc.Get("ult_ready");
                else
                    ultLabelText.text = (Loc.IsZh ? "必杀 " : "ULT ") + $"{Mathf.FloorToInt(party.UltimateGauge)}%";
            }

            if (swapCooldownOverlay != null)
                swapCooldownOverlay.fillAmount = party.SwapCooldownRatio;

            if (chainPulseBorder != null)
            {
                chainPulseBorder.gameObject.SetActive(party.IsChainReady);
                if (party.IsChainReady)
                {
                    float s = 1.05f + 0.10f * Mathf.Sin(Time.unscaledTime * 12f);
                    chainPulseBorder.rectTransform.localScale = new Vector3(s, s, 1f);
                }
            }

            if (assistPointImgs != null)
            {
                for (int i = 0; i < assistPointImgs.Length; i++)
                {
                    if (assistPointImgs[i] == null) continue;
                    assistPointImgs[i].gameObject.SetActive(party.PartnerSwapUnlocked);
                    assistPointImgs[i].color = i < party.AssistPoints
                        ? new Color(1f, 0.82f, 0.24f, 1f)
                        : new Color(0.24f, 0.22f, 0.30f, 0.65f);
                }
            }

            // Single Weapon Slot + Distinct Hero×Weapon Moveset Summary!
            bool rageLocked = isLuo && party.IsLuoRedHot;
            WeaponId wpn = party.EffectiveWeapon;
            if (weaponNameText != null)
                weaponNameText.text = rageLocked ? (Loc.IsZh ? "狂拳锁定" : "FIST LOCK") : Loc.WeaponName(wpn, false);
            if (movesetSummaryText != null)
                movesetSummaryText.text = party.GetCurrentMovesetBanner();

            if (weaponIconImg != null)
            {
                if (rageLocked && luoRagePortrait != null)
                {
                    weaponIconImg.sprite = luoRagePortrait;
                    weaponIconImg.enabled = true;
                    weaponIconImg.color = new Color(1f, 0.86f, 0.72f, 1f);
                }
                else
                {
                    Sprite wSpr = wpn switch
                    {
                        WeaponId.Hammer => hammerSprite,
                        WeaponId.Wrench => wrenchSprite,
                        WeaponId.NailPistol => pistolSprite,
                        _ => fistsIconSprite
                    };
                    weaponIconImg.sprite = wSpr;
                    weaponIconImg.enabled = wSpr != null;
                    weaponIconImg.color = wpn == WeaponId.None ? new Color(1f, 0.90f, 0.62f, 0.95f) : Color.white;
                }
            }

            if (weaponCycleBadge != null)
                weaponCycleBadge.SetActive(party.UnlockedWeapons.Count >= 2 && !rageLocked);

            if (ammoBarRoot != null)
            {
                bool showAmmo = wpn == WeaponId.NailPistol;
                ammoBarRoot.SetActive(showAmmo);
                if (showAmmo && ammoCountText != null)
                    ammoCountText.text = $"{party.NailAmmo} / {CombatTuning.NailPistolMaxAmmo}";
            }

            // Top-right Style Rank Letters permanently removed per client specification!
            if (styleRankText != null)
                styleRankText.gameObject.SetActive(false);

            if (comboText != null)
            {
                bool showCombo = party.ComboHits >= 3;
                comboText.gameObject.SetActive(showCombo);
                if (showCombo)
                    comboText.text = $"{party.ComboHits} HITS";
            }

            if (_calloutTimer > 0f)
            {
                _calloutTimer -= Time.unscaledDeltaTime;
                if (_calloutTimer <= 0f && calloutText != null)
                    calloutText.gameObject.SetActive(false);
            }

            // Top-Center Sub-Stage Banner, Boss Bar vs Patrol Counter
            var stage = Chapter1StageDirector.Instance;
            if (stage != null)
            {
                if (subStageText != null)
                {
                    string stageKey = stage.CurrentSubStage <= 0 ? "stage_1_0"
                        : (stage.CurrentSubStage == 1 ? "stage_1_1"
                        : (stage.CurrentSubStage == 2 ? "stage_1_2" : "stage_1_3"));
                    subStageText.text = Loc.Get(stageKey);
                }

                if (hintText != null)
                    hintText.text = Loc.Get(stage.CurrentHintKey);

                bool bossUp = stage.IsBossActive && stage.ActiveBoss != null;
                if (bossBarRoot != null)
                    bossBarRoot.SetActive(bossUp);
                if (subStageText != null)
                    subStageText.gameObject.SetActive(!bossUp);
                if (patrolCounterRoot != null)
                    patrolCounterRoot.SetActive(false);
                if (enemiesLeftText != null)
                    enemiesLeftText.gameObject.SetActive(false);

                if (bossUp)
                {
                    var b = stage.ActiveBoss;
                    if (bossNameText != null) bossNameText.text = Loc.Get("boss_wushurui");
                    if (bossHpFillImg != null) bossHpFillImg.fillAmount = Mathf.Clamp01(b.Hp / Mathf.Max(1f, b.MaxHp));
                    if (bossPoiseFillImg != null) bossPoiseFillImg.fillAmount = Mathf.Clamp01(b.Poise / Mathf.Max(1f, b.MaxPoise));
                }
            }
        }
    }
}
