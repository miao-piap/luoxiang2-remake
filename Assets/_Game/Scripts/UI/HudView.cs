using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// V22 Genshin Impact × Honkai: Star Rail inspired HUD:
    /// - Top-left: Circular menu/pause medallion + zone ribbon.
    /// - Top-center: Sleek borderless boss HP bar + transient callout ribbon.
    /// - Bottom-center: Active character name, emerald HP bar & cyan stamina/dodge bar (auto-hides during dialogue).
    /// - Right-center: Vertical party roster (Xia / Luo) with circular masked portraits, live HP & [Tab] swap badge.
    /// - Bottom-right: Desktop medallion action dock (Potion [Q], Dodge [K], Attack [J]) hidden when Touch UI is visible.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [Header("Sprites")]
        public Sprite luoPortrait;
        public Sprite luoRagePortrait;
        public Sprite xiaPortrait;

        [Header("Top-Left Nav")]
        public Button pauseButton;

        [Header("Bottom-Center Active Vitality")]
        public GameObject activeVitalsRoot;
        public Text activeHeroNameText;
        public Image hpGhostFillImg;
        public Image hpFillImg;
        public Text hpNumberText;
        public GameObject dashBarRoot;
        public Image[] dashChargeImgs;

        [Header("Right-Center Party Roster (Row 0 = Xia, Row 1 = Luo)")]
        public GameObject partyListRoot;
        public Button[] partyRowButtons;
        public Image[] partyPortraits;
        public Image[] partyRingBorders;
        public GameObject[] partyActiveMarkers;
        public Text[] partyNameTexts;
        public Image[] partyHpFillImgs;
        public Image[] partySwapCdOverlays;
        public GameObject[] partyTabKeyBadges;

        [Header("Bottom-Right Desktop Medallion Action Dock")]
        public TouchControlsView touchControlsRef;
        public GameObject desktopActionDockRoot;
        public GameObject potionSlotRoot;
        public Image potionIconImg;
        public Text potionCountText;
        public Button potionHudButton;
        public GameObject dodgeSkillRoot;
        public Image dodgeCdOverlay;
        public GameObject skillSlotRoot;
        public Image skillCdOverlay;
        public Text skillCdText;
        public Button skillHudButton;
        public GameObject attackSkillRoot;

        [Header("Top-Center Boss Bar & Callout")]
        public GameObject bossBarRoot;
        public Text bossNameText;
        public Image bossHpGhostFillImg;
        public Image bossHpFillImg;
        public GameObject calloutRoot;
        public Text calloutText;
        // Kept null for AutoSmokeVerifier compatibility (legacy combo counter permanently removed)
        public Text comboText;

        private float _ghostHpFrac = 1f;
        private float _bossGhostHpFrac = 1f;
        private float _calloutTimer;

        private static readonly Color ActiveRingColor = new Color(0.94f, 0.84f, 0.54f, 1f);
        private static readonly Color StandbyRingColor = new Color(0.66f, 0.72f, 0.84f, 0.65f);
        private static readonly Color ActiveNameColor = new Color(0.96f, 0.94f, 0.86f, 1f);
        private static readonly Color StandbyNameColor = new Color(0.82f, 0.86f, 0.92f, 0.88f);
        private static readonly Color HealthyHpColor = new Color(0.52f, 0.88f, 0.32f, 1f);
        private static readonly Color LowHpColor = new Color(0.91f, 0.33f, 0.31f, 1f);

        private void Start()
        {
            if (HeroPartyDirector.Instance != null)
                HeroPartyDirector.Instance.OnCombatCallout += ShowCallout;

            if (pauseButton != null)
                pauseButton.onClick.AddListener(() => InputIntentSource.Instance?.TouchPause());
            if (potionHudButton != null)
                potionHudButton.onClick.AddListener(() => InputIntentSource.Instance?.TouchHealPotion());
            if (skillHudButton != null)
                skillHudButton.onClick.AddListener(() => InputIntentSource.Instance?.TouchSkill());

            if (partyRowButtons != null)
            {
                for (int i = 0; i < partyRowButtons.Length; i++)
                {
                    if (partyRowButtons[i] == null) continue;
                    HeroId targetHero = i == 0 ? HeroId.Xia : HeroId.Luo;
                    partyRowButtons[i].onClick.AddListener(() =>
                    {
                        var p = HeroPartyDirector.Instance;
                        if (p != null && p.PartnerSwapUnlocked && p.ActiveHeroId != targetHero)
                            InputIntentSource.Instance?.TouchSwap();
                    });
                }
            }
        }

        private void OnDestroy()
        {
            if (HeroPartyDirector.Instance != null)
                HeroPartyDirector.Instance.OnCombatCallout -= ShowCallout;
        }

        public void ShowCallout(string message, Color color)
        {
            if (calloutText == null) return;
            if (DialogueBannerView.Instance != null && DialogueBannerView.Instance.IsBossCardVisible)
                return;
            calloutText.text = message;
            calloutText.color = color;
            if (calloutRoot != null) calloutRoot.SetActive(true);
            else calloutText.gameObject.SetActive(true);
            _calloutTimer = 1.75f;
        }

        private void LateUpdate()
        {
            var party = HeroPartyDirector.Instance;
            if (party == null) return;

            var stage = Chapter1StageDirector.Instance;

            // Hide bottom-center active vitals while Genshin borderless dialogue scrim is showing
            bool dialogueOpen = DialogueBannerView.Instance != null && DialogueBannerView.Instance.IsDialogueVisible;
            if (activeVitalsRoot != null)
                activeVitalsRoot.SetActive(!dialogueOpen);

            // Active hero vitals
            if (activeHeroNameText != null)
                activeHeroNameText.text = Loc.HeroName(party.ActiveHeroId, party.IsActiveHeroTransformed);

            float hpFrac = party.ActiveMaxHp > 0f ? Mathf.Clamp01(party.ActiveHp / party.ActiveMaxHp) : 0f;
            _ghostHpFrac = Mathf.MoveTowards(_ghostHpFrac, hpFrac, Time.unscaledDeltaTime * 0.55f);
            if (_ghostHpFrac < hpFrac) _ghostHpFrac = hpFrac;

            if (hpFillImg != null)
            {
                hpFillImg.fillAmount = hpFrac;
                hpFillImg.color = hpFrac < 0.30f ? LowHpColor : HealthyHpColor;
            }
            if (hpGhostFillImg != null)
                hpGhostFillImg.fillAmount = _ghostHpFrac;

            if (hpNumberText != null)
                hpNumberText.text = $"{Mathf.CeilToInt(party.ActiveHp)} / {Mathf.RoundToInt(party.ActiveMaxHp)}";

            float dashFill = party.ActiveHero != null ? party.ActiveHero.DashChargeFill01 : 1f;
            if (dashBarRoot != null)
                dashBarRoot.SetActive(party.AttackAndDodgeUnlocked);
            if (dashChargeImgs != null)
            {
                for (int i = 0; i < dashChargeImgs.Length; i++)
                {
                    if (dashChargeImgs[i] == null) continue;
                    dashChargeImgs[i].gameObject.SetActive(party.AttackAndDodgeUnlocked);
                    dashChargeImgs[i].type = Image.Type.Filled;
                    dashChargeImgs[i].fillMethod = Image.FillMethod.Horizontal;
                    dashChargeImgs[i].fillAmount = i == 0 ? dashFill : 0f;
                    dashChargeImgs[i].color = dashFill >= 0.999f
                        ? new Color(0.36f, 0.87f, 0.99f, 0.98f)
                        : new Color(0.32f, 0.62f, 0.78f, 0.82f);
                }
            }

            // Right-Center Genshin Vertical Party Roster (Row 0 = Xia, Row 1 = Luo)
            if (partyListRoot != null)
            {
                partyListRoot.SetActive(party.PartnerSwapUnlocked);
                if (party.PartnerSwapUnlocked)
                {
                    Sprite luoPort = (party.IsLuoRedHot && luoRagePortrait != null) ? luoRagePortrait : luoPortrait;
                    UpdatePartyRow(0, HeroId.Xia, xiaPortrait, party.XiaHp / Mathf.Max(1f, party.XiaMaxHp),
                        party.ActiveHeroId == HeroId.Xia, party.SwapCooldownRatio, false);
                    UpdatePartyRow(1, HeroId.Luo, luoPort, party.LuoHp / Mathf.Max(1f, party.LuoMaxHp),
                        party.ActiveHeroId == HeroId.Luo, party.SwapCooldownRatio, party.IsLuoRedHot);
                }
            }

            // Bottom-Right Desktop Medallion Dock (auto-hide when Touch UI overlay is active)
            bool touchActive = touchControlsRef != null
                               && touchControlsRef.touchLayerRoot != null
                               && touchControlsRef.touchLayerRoot.activeSelf;
            if (desktopActionDockRoot != null)
                desktopActionDockRoot.SetActive(!touchActive && !dialogueOpen);

            if (potionSlotRoot != null)
            {
                potionSlotRoot.SetActive(party.PotionUnlocked);
                if (party.PotionUnlocked)
                {
                    if (potionCountText != null)
                        potionCountText.text = $"x{party.PotionCount}";
                    if (potionIconImg != null)
                        potionIconImg.color = party.PotionCount > 0 ? Color.white : new Color(0.45f, 0.48f, 0.54f, 0.62f);
                }
            }
            if (dodgeSkillRoot != null)
                dodgeSkillRoot.SetActive(party.AttackAndDodgeUnlocked);
            if (dodgeCdOverlay != null)
                dodgeCdOverlay.fillAmount = Mathf.Clamp01(1f - dashFill);
            bool showLuoSkill = party.LuoSkillUnlocked && party.ActiveHeroId == HeroId.Luo;
            if (skillSlotRoot != null)
                skillSlotRoot.SetActive(showLuoSkill);
            if (showLuoSkill)
            {
                if (skillCdOverlay != null)
                    skillCdOverlay.fillAmount = party.LuoSkillCooldownRatio;
                if (skillCdText != null)
                {
                    bool cooling = party.LuoSkillCooldownRemaining > 0.05f;
                    skillCdText.enabled = cooling;
                    if (cooling)
                        skillCdText.text = party.LuoSkillCooldownRemaining.ToString("F1");
                }
            }
            if (attackSkillRoot != null)
                attackSkillRoot.SetActive(party.AttackAndDodgeUnlocked);

            // Callout timer
            if (_calloutTimer > 0f)
            {
                _calloutTimer -= Time.unscaledDeltaTime;
                if (_calloutTimer <= 0f)
                {
                    if (calloutRoot != null) calloutRoot.SetActive(false);
                    else if (calloutText != null) calloutText.gameObject.SetActive(false);
                }
            }

            // Top-Center Boss Bar
            if (stage != null)
            {
                bool bossUp = stage.IsBossActive && stage.ActiveBoss != null;
                if (bossBarRoot != null)
                    bossBarRoot.SetActive(bossUp);
                if (bossUp)
                {
                    var b = stage.ActiveBoss;
                    float bossFrac = Mathf.Clamp01(b.Hp / Mathf.Max(1f, b.MaxHp));
                    _bossGhostHpFrac = Mathf.MoveTowards(_bossGhostHpFrac, bossFrac, Time.unscaledDeltaTime * 0.45f);
                    if (_bossGhostHpFrac < bossFrac) _bossGhostHpFrac = bossFrac;
                    if (bossNameText != null) bossNameText.text = Loc.Get("boss_wushurui");
                    if (bossHpFillImg != null) bossHpFillImg.fillAmount = bossFrac;
                    if (bossHpGhostFillImg != null) bossHpGhostFillImg.fillAmount = _bossGhostHpFrac;
                }
            }
        }

        private void UpdatePartyRow(int index, HeroId heroId, Sprite portrait, float hpFrac,
            bool isActive, float swapCdRatio, bool traitActive)
        {
            if (partyPortraits != null && index < partyPortraits.Length && partyPortraits[index] != null)
            {
                partyPortraits[index].sprite = portrait;
                partyPortraits[index].color = isActive ? Color.white : new Color(0.84f, 0.88f, 0.94f, 0.92f);
            }
            if (partyRingBorders != null && index < partyRingBorders.Length && partyRingBorders[index] != null)
                partyRingBorders[index].color = isActive ? ActiveRingColor : StandbyRingColor;
            if (partyActiveMarkers != null && index < partyActiveMarkers.Length && partyActiveMarkers[index] != null)
                partyActiveMarkers[index].SetActive(isActive);
            if (partyNameTexts != null && index < partyNameTexts.Length && partyNameTexts[index] != null)
            {
                partyNameTexts[index].text = Loc.HeroName(heroId, traitActive);
                partyNameTexts[index].color = isActive ? ActiveNameColor : StandbyNameColor;
            }
            if (partyHpFillImgs != null && index < partyHpFillImgs.Length && partyHpFillImgs[index] != null)
            {
                float c = Mathf.Clamp01(hpFrac);
                partyHpFillImgs[index].fillAmount = c;
                partyHpFillImgs[index].color = c < 0.30f ? LowHpColor : HealthyHpColor;
            }
            if (partySwapCdOverlays != null && index < partySwapCdOverlays.Length && partySwapCdOverlays[index] != null)
                partySwapCdOverlays[index].fillAmount = isActive ? 0f : swapCdRatio;
            if (partyTabKeyBadges != null && index < partyTabKeyBadges.Length && partyTabKeyBadges[index] != null)
                partyTabKeyBadges[index].SetActive(!isActive);
        }
    }
}
