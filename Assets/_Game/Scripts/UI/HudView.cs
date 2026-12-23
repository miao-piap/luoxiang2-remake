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

        // v51 dirty-check caches: LateUpdate polls every frame, but writes
        // (SetActive / text / sprite / color / fill) only happen on change.
        // Numeric text sources are cached as ints so unchanged frames do
        // not even allocate the formatted string.
        private readonly DirtyValue<int> _dirtyCrystals = new DirtyValue<int>();
        private readonly DirtyValue<int> _dirtyHpCeil = new DirtyValue<int>();
        private readonly DirtyValue<int> _dirtyHpMax = new DirtyValue<int>();
        private readonly DirtyValue<int> _dirtyPotions = new DirtyValue<int>();
        private readonly DirtyValue<int> _dirtySkillCdTenths = new DirtyValue<int>();

        private static void SetActiveIfChanged(GameObject go, bool value)
        {
            if (go != null && go.activeSelf != value) go.SetActive(value);
        }

        private static void SetEnabledIfChanged(Behaviour behaviour, bool value)
        {
            if (behaviour != null && behaviour.enabled != value) behaviour.enabled = value;
        }

        private static void SetTextIfChanged(Text text, string value)
        {
            if (text != null && text.text != value) text.text = value;
        }

        private static void SetSpriteIfChanged(Image image, Sprite value)
        {
            if (image != null && image.sprite != value) image.sprite = value;
        }

        private static void SetColorIfChanged(Graphic graphic, Color value)
        {
            if (graphic != null && graphic.color != value) graphic.color = value;
        }

        private static void SetFillIfChanged(Image image, float value)
        {
            if (image != null && image.fillAmount != value) image.fillAmount = value;
        }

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
            if (calloutRoot != null) SetActiveIfChanged(calloutRoot, true);
            SetActiveIfChanged(calloutText.gameObject, true);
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
                SetActiveIfChanged(activeVitalsRoot, !dialogueOpen);

            // V27 Top-Left Shop Medallion & Magic Crystal Pill
            if (shopButtonRoot != null)
                SetActiveIfChanged(shopButtonRoot, party.ShopUnlocked);
            if (shopTutorialPulseRing != null)
            {
                bool pulse = stage != null && stage.PostAmbushPhase == PostAmbushTutorialPhase.RevealMouseAndOpenShop;
                SetEnabledIfChanged(shopTutorialPulseRing, pulse);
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
                SetActiveIfChanged(crystalPillRoot, showCrystals);
            if (crystalCountText != null && showCrystals && _dirtyCrystals.TrySet(party.MagicCrystals))
                crystalCountText.text = party.MagicCrystals.ToString();

            // V28 Top-Left Team Setup Medallion
            if (teamButtonRoot != null)
                SetActiveIfChanged(teamButtonRoot, party.TeamUnlocked);
            if (teamTutorialPulseRing != null)
            {
                bool pulseTeam = stage != null && stage.PostAmbushPhase == PostAmbushTutorialPhase.OpenTeamAndConfigure;
                SetEnabledIfChanged(teamTutorialPulseRing, pulseTeam);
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
                SetActiveIfChanged(pickupKeycapBadge, !touchPromptsEarly);
            bool showPickup = false;
            if (!dialogueOpen && (stage == null || !stage.IsStorySequenceActive) && party.ActiveHero != null)
            {
                var nearest = LootDrop2D.FindNearestInRange(party.ActiveHero.transform.position);
                if (nearest != null)
                {
                    showPickup = true;
                    if (pickupPromptLabelText != null)
                        SetTextIfChanged(pickupPromptLabelText, Loc.Get(nearest.kind == LootKind.MagicCrystal ? "prompt_pickup_crystal" : "prompt_pickup_potion"));
                    if (pickupPromptIconImg != null)
                        SetSpriteIfChanged(pickupPromptIconImg, nearest.kind == LootKind.MagicCrystal ? crystalIconSprite : potionIconSprite);
                }
            }
            if (pickupPromptRoot != null)
                SetActiveIfChanged(pickupPromptRoot, showPickup);
            bool touchPrompts = Loc.IsTouchPromptMode;
            if (pauseKeycapBadge != null)
                SetActiveIfChanged(pauseKeycapBadge, !touchPrompts);
            if (pickupKeycapBadge != null)
                SetActiveIfChanged(pickupKeycapBadge, !touchPrompts);

            // Active hero vitals
            if (activeHeroNameText != null)
                SetTextIfChanged(activeHeroNameText, Loc.HeroName(party.ActiveHeroId, party.IsActiveHeroTransformed));

            float hpFrac = party.ActiveMaxHp > 0f ? Mathf.Clamp01(party.ActiveHp / party.ActiveMaxHp) : 0f;
            _ghostHpFrac = Mathf.MoveTowards(_ghostHpFrac, hpFrac, Time.unscaledDeltaTime * 0.55f);
            if (_ghostHpFrac < hpFrac) _ghostHpFrac = hpFrac;

            SetFillIfChanged(hpFillImg, hpFrac);
            SetColorIfChanged(hpFillImg, hpFrac < 0.30f ? LowHpColor : HealthyHpColor);
            SetFillIfChanged(hpGhostFillImg, _ghostHpFrac);

            if (hpNumberText != null)
            {
                int hpCeil = Mathf.CeilToInt(party.ActiveHp);
                int hpMax = Mathf.RoundToInt(party.ActiveMaxHp);
                // Evaluate both caches every frame (no short-circuit) so a
                // max-HP change alone is never masked by an unchanged ceil.
                bool hpChanged = _dirtyHpCeil.TrySet(hpCeil);
                bool maxChanged = _dirtyHpMax.TrySet(hpMax);
                if (hpChanged || maxChanged)
                    hpNumberText.text = $"{hpCeil} / {hpMax}";
            }

            float dashFill = party.ActiveHero != null ? party.ActiveHero.DashChargeFill01 : 1f;
            if (dashBarRoot != null)
                SetActiveIfChanged(dashBarRoot, party.AttackAndDodgeUnlocked);
            if (dashChargeImgs != null)
            {
                for (int i = 0; i < dashChargeImgs.Length; i++)
                {
                    if (dashChargeImgs[i] == null) continue;
                    SetActiveIfChanged(dashChargeImgs[i].gameObject, party.AttackAndDodgeUnlocked);
                    if (dashChargeImgs[i].type != Image.Type.Filled)
                        dashChargeImgs[i].type = Image.Type.Filled;
                    if (dashChargeImgs[i].fillMethod != Image.FillMethod.Horizontal)
                        dashChargeImgs[i].fillMethod = Image.FillMethod.Horizontal;
                    SetFillIfChanged(dashChargeImgs[i], i == 0 ? dashFill : 0f);
                    SetColorIfChanged(dashChargeImgs[i], dashFill >= 0.999f
                        ? new Color(0.36f, 0.87f, 0.99f, 0.98f)
                        : new Color(0.32f, 0.62f, 0.78f, 0.82f));
                }
            }

            // Right-Center Genshin Vertical Party Roster (3 dynamic slots)
            if (partyListRoot != null)
            {
                SetActiveIfChanged(partyListRoot, party.PartnerSwapUnlocked);
                if (party.PartnerSwapUnlocked)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        CharacterFormId f = party.PartySlots[i];
                        bool occupied = f != CharacterFormId.None;
                        if (partyRowRoots != null && i < partyRowRoots.Length && partyRowRoots[i] != null)
                            SetActiveIfChanged(partyRowRoots[i], occupied);
                        else if (partyRowButtons != null && i < partyRowButtons.Length && partyRowButtons[i] != null)
                            SetActiveIfChanged(partyRowButtons[i].gameObject, occupied);
                        if (!occupied)
                        {
                            if (partyTabKeyBadges != null && i < partyTabKeyBadges.Length && partyTabKeyBadges[i] != null)
                                SetActiveIfChanged(partyTabKeyBadges[i], false);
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
                SetActiveIfChanged(desktopActionDockRoot, !touchActive && !Loc.IsTouchPromptMode && !dialogueOpen);

            if (potionSlotRoot != null)
            {
                SetActiveIfChanged(potionSlotRoot, party.PotionUnlocked);
                if (party.PotionUnlocked)
                {
                    if (potionCountText != null && _dirtyPotions.TrySet(party.PotionCount))
                        potionCountText.text = $"x{party.PotionCount}";
                    SetColorIfChanged(potionIconImg,
                        party.PotionCount > 0 ? Color.white : new Color(0.45f, 0.48f, 0.54f, 0.62f));
                }
            }
            if (dodgeSkillRoot != null)
                SetActiveIfChanged(dodgeSkillRoot, party.AttackAndDodgeUnlocked);
            SetFillIfChanged(dodgeCdOverlay, Mathf.Clamp01(1f - dashFill));
            bool showActiveSkill = party.ActiveHeroHasSkillUnlocked;
            if (skillSlotRoot != null)
                SetActiveIfChanged(skillSlotRoot, showActiveSkill);
            if (showActiveSkill)
            {
                SetSpriteIfChanged(skillIconImg, party.ActiveFormId == CharacterFormId.LuoClassic ? luoSkillIcon
                    : (party.ActiveFormId == CharacterFormId.ZhuoNinja ? zhuoSkillIcon
                        : (party.ActiveFormId == CharacterFormId.XiaClassic ? xiaFistSkillIcon : xiaWindSkillIcon)));
                bool recastWindow = party.ActiveFormId == CharacterFormId.ZhuoNinja && party.IsZhuoRecastWindowOpen;
                if (skillRecastGlowRing != null)
                {
                    SetEnabledIfChanged(skillRecastGlowRing, recastWindow);
                    if (recastWindow)
                    {
                        float urgency = party.ZhuoRecastWindowRemaining < 1.0f ? 16f : 10f;
                        skillRecastGlowRing.rectTransform.localScale = Vector3.one * (1.0f + 0.12f * Mathf.Sin(Time.unscaledTime * urgency));
                        SetColorIfChanged(skillRecastGlowRing, party.ZhuoRecastWindowRemaining < 1.0f
                            ? new Color(1f, 0.18f, 0.2f, 1f) : new Color(1f, 0.34f, 0.38f, 0.95f));
                    }
                }
                float cdRemain = party.ActiveHeroSkillCooldownRemaining;
                // Recast window: overlay drains with the window; cooldown: normal CD sweep.
                SetFillIfChanged(skillCdOverlay,
                    recastWindow ? party.ZhuoRecastWindowRatio : party.ActiveHeroSkillCooldownRatio);
                SetColorIfChanged(skillCdOverlay, recastWindow
                    ? new Color(0.55f, 0.08f, 0.12f, 0.45f) : new Color(0.05f, 0.08f, 0.14f, 0.76f));
                if (skillCdText != null)
                {
                    bool cooling = cdRemain > 0.05f;
                    SetEnabledIfChanged(skillCdText, recastWindow || cooling);
                    if (recastWindow || cooling)
                    {
                        float shown = recastWindow ? party.ZhuoRecastWindowRemaining : cdRemain;
                        // F1 text only changes per tenth; cache tenths so
                        // unchanged frames skip the string allocation.
                        if (_dirtySkillCdTenths.TrySet(Mathf.FloorToInt(shown * 10f + 0.5f)))
                            skillCdText.text = shown.ToString("F1");
                    }
                }
            }
            if (attackSkillRoot != null)
                SetActiveIfChanged(attackSkillRoot, party.AttackAndDodgeUnlocked);

            // Callout timer
            if (_calloutTimer > 0f)
            {
                _calloutTimer -= Time.unscaledDeltaTime;
                if (_calloutTimer <= 0f)
                {
                    if (calloutRoot != null) SetActiveIfChanged(calloutRoot, false);
                    else if (calloutText != null) SetActiveIfChanged(calloutText.gameObject, false);
                }
            }

            // Top-Center Boss Bar
            if (stage != null)
            {
                bool bossUp = stage.IsBossActive && stage.ActiveBoss != null;
                if (bossBarRoot != null)
                    SetActiveIfChanged(bossBarRoot, bossUp);
                if (bossUp)
                {
                    var b = stage.ActiveBoss;
                    float bossFrac = Mathf.Clamp01(b.Hp / Mathf.Max(1f, b.MaxHp));
                    _bossGhostHpFrac = Mathf.MoveTowards(_bossGhostHpFrac, bossFrac, Time.unscaledDeltaTime * 0.45f);
                    if (_bossGhostHpFrac < bossFrac) _bossGhostHpFrac = bossFrac;
                    SetTextIfChanged(bossNameText, Loc.Get("boss_wushurui"));
                    SetFillIfChanged(bossHpFillImg, bossFrac);
                    SetFillIfChanged(bossHpGhostFillImg, _bossGhostHpFrac);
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
                SetSpriteIfChanged(partyPortraits[index], portrait);
                SetColorIfChanged(partyPortraits[index],
                    isActive ? Color.white : new Color(0.84f, 0.88f, 0.94f, 0.92f));
            }
            if (partyRingBorders != null && index < partyRingBorders.Length && partyRingBorders[index] != null)
                SetColorIfChanged(partyRingBorders[index], isActive ? ActiveRingColor : StandbyRingColor);
            if (partyActiveMarkers != null && index < partyActiveMarkers.Length && partyActiveMarkers[index] != null)
                SetActiveIfChanged(partyActiveMarkers[index], isActive);
            if (partyNameTexts != null && index < partyNameTexts.Length && partyNameTexts[index] != null)
            {
                SetTextIfChanged(partyNameTexts[index], Loc.HeroName(heroId, traitActive));
                SetColorIfChanged(partyNameTexts[index], isActive ? ActiveNameColor : StandbyNameColor);
            }
            if (partyHpFillImgs != null && index < partyHpFillImgs.Length && partyHpFillImgs[index] != null)
            {
                float c = Mathf.Clamp01(hpFrac);
                SetFillIfChanged(partyHpFillImgs[index], c);
                SetColorIfChanged(partyHpFillImgs[index], c < 0.30f ? LowHpColor : HealthyHpColor);
            }
            if (partySwapCdOverlays != null && index < partySwapCdOverlays.Length && partySwapCdOverlays[index] != null)
                SetFillIfChanged(partySwapCdOverlays[index], isActive ? 0f : swapCdRatio);
            if (partyTabKeyBadges != null && index < partyTabKeyBadges.Length && partyTabKeyBadges[index] != null)
                SetActiveIfChanged(partyTabKeyBadges[index], !isActive && !Loc.IsTouchPromptMode);
        }
    }
}
