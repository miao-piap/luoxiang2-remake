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
        public Sprite xiaWindPortrait;
        public Sprite zhuoPortrait;

        [Header("Top-Left Nav")]
        public Button pauseButton;
        public GameObject pauseKeycapBadge;
        public GameObject shopButtonRoot;
        public Button shopButton;
        public Image shopTutorialPulseRing;
        public GameObject teamButtonRoot;
        public Button teamButton;
        public Image teamTutorialPulseRing;
        public GameObject crystalPillRoot;
        public Text crystalCountText;

        [Header("Genshin-Style Pickup Prompt")]
        public GameObject pickupPromptRoot;
        public Button pickupPromptButton;
        public GameObject pickupKeycapBadge;
        public Text pickupPromptLabelText;
        public Image pickupPromptIconImg;
        public Sprite crystalIconSprite;
        public Sprite potionIconSprite;

        [Header("Bottom-Center Active Vitality")]
        public GameObject activeVitalsRoot;
        public Text activeHeroNameText;
        public Image hpGhostFillImg;
        public Image hpFillImg;
        public Text hpNumberText;
        public GameObject dashBarRoot;
        public Image[] dashChargeImgs;

        [Header("Right-Center Party Roster (3 Slots)")]
        public GameObject partyListRoot;
        public GameObject[] partyRowRoots;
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
        public Image skillIconImg;
        public Sprite luoSkillIcon;
        public Sprite xiaWindSkillIcon;
        public Sprite xiaFistSkillIcon;
        public Sprite zhuoSkillIcon;
        public Image skillRecastGlowRing;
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
            if (shopButton != null)
                shopButton.onClick.AddListener(() => GameFlowUiController.Instance?.OpenShop());
            if (teamButton != null)
                teamButton.onClick.AddListener(() => GameFlowUiController.Instance?.OpenTeam());
            if (potionHudButton != null)
                potionHudButton.onClick.AddListener(() => InputIntentSource.Instance?.TouchHealPotion());
            if (skillHudButton != null)
                skillHudButton.onClick.AddListener(() => InputIntentSource.Instance?.TouchSkill());
            if (pickupPromptButton != null)
                pickupPromptButton.onClick.AddListener(() => InputIntentSource.Instance?.TouchPickup());

            if (partyRowButtons != null)
            {
                for (int i = 0; i < partyRowButtons.Length; i++)
                {
                    if (partyRowButtons[i] == null) continue;
                    int slotIdx = i;
                    partyRowButtons[i].onClick.AddListener(() =>
                    {
                        var p = HeroPartyDirector.Instance;
                        if (p != null && p.PartnerSwapUnlocked && !p.IsSwapLocked && p.ActiveSlotIndex != slotIdx)
                            p.TrySwitchToSlot(slotIdx);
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
            calloutText.gameObject.SetActive(true);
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

            // V27 Top-Left Shop Medallion & Magic Crystal Pill
            if (shopButtonRoot != null)
                shopButtonRoot.SetActive(party.ShopUnlocked);
            if (shopTutorialPulseRing != null)
            {
                bool pulse = stage != null && stage.PostAmbushPhase == PostAmbushTutorialPhase.RevealMouseAndOpenShop;
                shopTutorialPulseRing.enabled = pulse;
                if (pulse)
                {
                    float s = 1.0f + 0.14f * Mathf.Sin(Time.unscaledTime * 6.0f);
                    shopTutorialPulseRing.rectTransform.localScale = Vector3.one * s;
                    float a = 0.58f + 0.36f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.0f));
                    shopTutorialPulseRing.color = new Color(0.96f, 0.84f, 0.44f, a);
                }
            }
            bool showCrystals = party.ShopUnlocked || party.MagicCrystals > 0;
            if (crystalPillRoot != null)
                crystalPillRoot.SetActive(showCrystals);
            if (crystalCountText != null && showCrystals)
                crystalCountText.text = party.MagicCrystals.ToString();

            // V28 Top-Left Team Setup Medallion
            if (teamButtonRoot != null)
                teamButtonRoot.SetActive(party.TeamUnlocked);
            if (teamTutorialPulseRing != null)
            {
                bool pulseTeam = stage != null && stage.PostAmbushPhase == PostAmbushTutorialPhase.OpenTeamAndConfigure;
                teamTutorialPulseRing.enabled = pulseTeam;
                if (pulseTeam)
                {
                    float s = 1.0f + 0.14f * Mathf.Sin(Time.unscaledTime * 6.0f);
                    teamTutorialPulseRing.rectTransform.localScale = Vector3.one * s;
                    float a = 0.58f + 0.36f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.0f));
                    teamTutorialPulseRing.color = new Color(0.96f, 0.84f, 0.44f, a);
                }
            }

            // Pickup prompt: F keycap only on keyboard; touch shows tap pill only
            bool touchPromptsEarly = Loc.IsTouchPromptMode;
            if (pickupKeycapBadge != null)
                pickupKeycapBadge.SetActive(!touchPromptsEarly);
            bool showPickup = false;
            if (!dialogueOpen && (stage == null || !stage.IsStorySequenceActive) && party.ActiveHero != null)
            {
                var nearest = LootDrop2D.FindNearestInRange(party.ActiveHero.transform.position);
                if (nearest != null)
                {
                    showPickup = true;
                    if (pickupPromptLabelText != null)
                        pickupPromptLabelText.text = Loc.Get(nearest.kind == LootKind.MagicCrystal ? "prompt_pickup_crystal" : "prompt_pickup_potion");
                    if (pickupPromptIconImg != null)
                        pickupPromptIconImg.sprite = nearest.kind == LootKind.MagicCrystal ? crystalIconSprite : potionIconSprite;
                }
            }
            if (pickupPromptRoot != null)
                pickupPromptRoot.SetActive(showPickup);
            bool touchPrompts = Loc.IsTouchPromptMode;
            if (pauseKeycapBadge != null)
                pauseKeycapBadge.SetActive(!touchPrompts);
            if (pickupKeycapBadge != null)
                pickupKeycapBadge.SetActive(!touchPrompts);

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

            // Right-Center Genshin Vertical Party Roster (3 dynamic slots)
            if (partyListRoot != null)
            {
                partyListRoot.SetActive(party.PartnerSwapUnlocked);
                if (party.PartnerSwapUnlocked)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        CharacterFormId f = party.PartySlots[i];
                        bool occupied = f != CharacterFormId.None;
                        if (partyRowRoots != null && i < partyRowRoots.Length && partyRowRoots[i] != null)
                            partyRowRoots[i].SetActive(occupied);
                        else if (partyRowButtons != null && i < partyRowButtons.Length && partyRowButtons[i] != null)
                            partyRowButtons[i].gameObject.SetActive(occupied);
                        if (!occupied)
                        {
                            if (partyTabKeyBadges != null && i < partyTabKeyBadges.Length && partyTabKeyBadges[i] != null)
                                partyTabKeyBadges[i].SetActive(false);
                            continue;
                        }

                        HeroId hid = CharacterFormMeta.GetBaseHero(f);
                        Sprite port = GetPortraitForForm(f, party.IsLuoRedHot);
                        float hpFracRow = party.GetHeroHp(hid) / Mathf.Max(1f, party.GetHeroMaxHp(hid));
                        UpdatePartyRow(i, hid, port, hpFracRow,
                            party.ActiveSlotIndex == i, party.SwapCooldownRatio, hid == HeroId.Luo && party.IsLuoRedHot);
                    }
                }
            }

            // Bottom-Right Desktop Medallion Dock (auto-hide when Touch UI overlay is active)
            bool touchActive = touchControlsRef != null
                               && touchControlsRef.touchLayerRoot != null
                               && touchControlsRef.touchLayerRoot.activeSelf;
            if (desktopActionDockRoot != null)
                desktopActionDockRoot.SetActive(!touchActive && !Loc.IsTouchPromptMode && !dialogueOpen);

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
            bool showActiveSkill = party.ActiveHeroHasSkillUnlocked;
            if (skillSlotRoot != null)
                skillSlotRoot.SetActive(showActiveSkill);
            if (showActiveSkill)
            {
                if (skillIconImg != null)
                {
                    skillIconImg.sprite = party.ActiveFormId == CharacterFormId.LuoClassic ? luoSkillIcon
                        : (party.ActiveFormId == CharacterFormId.ZhuoNinja ? zhuoSkillIcon
                            : (party.ActiveFormId == CharacterFormId.XiaClassic ? xiaFistSkillIcon : xiaWindSkillIcon));
                }
                bool recastWindow = party.ActiveFormId == CharacterFormId.ZhuoNinja && party.IsZhuoRecastWindowOpen;
                if (skillRecastGlowRing != null)
                {
                    skillRecastGlowRing.enabled = recastWindow;
                    if (recastWindow)
                    {
                        float urgency = party.ZhuoRecastWindowRemaining < 1.0f ? 16f : 10f;
                        skillRecastGlowRing.rectTransform.localScale = Vector3.one * (1.0f + 0.12f * Mathf.Sin(Time.unscaledTime * urgency));
                        skillRecastGlowRing.color = party.ZhuoRecastWindowRemaining < 1.0f
                            ? new Color(1f, 0.18f, 0.2f, 1f) : new Color(1f, 0.34f, 0.38f, 0.95f);
                    }
                }
                float cdRemain = party.ActiveHeroSkillCooldownRemaining;
                if (skillCdOverlay != null)
                {
                    // Recast window: overlay drains with the window; cooldown: normal CD sweep.
                    skillCdOverlay.fillAmount = recastWindow ? party.ZhuoRecastWindowRatio : party.ActiveHeroSkillCooldownRatio;
                    skillCdOverlay.color = recastWindow
                        ? new Color(0.55f, 0.08f, 0.12f, 0.45f) : new Color(0.05f, 0.08f, 0.14f, 0.76f);
                }
                if (skillCdText != null)
                {
                    bool cooling = cdRemain > 0.05f;
                    skillCdText.enabled = recastWindow || cooling;
                    if (recastWindow)
                        skillCdText.text = party.ZhuoRecastWindowRemaining.ToString("F1");
                    else if (cooling)
                        skillCdText.text = cdRemain.ToString("F1");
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

        private Sprite GetPortraitForForm(CharacterFormId form, bool luoRage)
        {
            switch (form)
            {
                case CharacterFormId.LuoClassic:
                    return (luoRage && luoRagePortrait != null) ? luoRagePortrait : luoPortrait;
                case CharacterFormId.XiaWind:
                    return xiaWindPortrait != null ? xiaWindPortrait : xiaPortrait;
                case CharacterFormId.ZhuoNinja:
                    return zhuoPortrait != null ? zhuoPortrait : xiaPortrait;
                default:
                    return xiaPortrait;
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
                partyTabKeyBadges[index].SetActive(!isActive && !Loc.IsTouchPromptMode);
        }
    }
}
