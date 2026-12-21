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

        [Header("Top-Right Single Weapon Slot & Potion Slot")]
        public GameObject weaponSlotRoot;
        public Image weaponIconImg;
        public Text weaponNameText;
        public Text movesetSummaryText;
        public GameObject weaponCycleBadge;
        public GameObject ammoBarRoot;
        public Text ammoCountText;
        public GameObject potionSlotRoot;
        public Image potionIconImg;
        public Text potionCountText;
        public Button potionHudButton;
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
            if (potionHudButton != null)
                potionHudButton.onClick.AddListener(() => InputIntentSource.Instance?.TouchHealPotion());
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

            float dashFill = party.ActiveHero != null ? party.ActiveHero.DashChargeFill01 : 1f;
            if (dashChargeImgs != null)
            {
                for (int i = 0; i < dashChargeImgs.Length; i++)
                {
                    if (dashChargeImgs[i] == null) continue;
                    dashChargeImgs[i].type = Image.Type.Filled;
                    dashChargeImgs[i].fillMethod = Image.FillMethod.Horizontal;
                    dashChargeImgs[i].fillAmount = i == 0 ? dashFill : 0f;
                    dashChargeImgs[i].color = dashFill >= 0.999f
                        ? new Color(0.35f, 0.90f, 1f, 0.96f)
                        : new Color(0.36f, 0.56f, 0.68f, 0.78f);
                }
            }

            // V15 Clean HUD: Extra mechanic bars & weapon slot hidden until re-introduced by client!
            if (traitBarRoot != null) traitBarRoot.SetActive(false);
            if (ultBarRoot != null) ultBarRoot.SetActive(false);
            if (standbyPartnerRoot != null) standbyPartnerRoot.SetActive(party.PartnerSwapUnlocked);
            if (weaponSlotRoot != null) weaponSlotRoot.SetActive(false);
            if (weaponCycleBadge != null) weaponCycleBadge.SetActive(false);
            if (ammoBarRoot != null) ammoBarRoot.SetActive(false);
            if (chainPulseBorder != null) chainPulseBorder.gameObject.SetActive(false);
            if (assistPointImgs != null)
            {
                for (int i = 0; i < assistPointImgs.Length; i++)
                    if (assistPointImgs[i] != null) assistPointImgs[i].gameObject.SetActive(false);
            }

            if (swapCooldownOverlay != null)
                swapCooldownOverlay.fillAmount = party.SwapCooldownRatio;

            // Potion Counter Slot (top-right next to Pause, shown once unlocked!)
            if (potionSlotRoot != null)
            {
                potionSlotRoot.SetActive(party.PotionUnlocked);
                if (party.PotionUnlocked)
                {
                    if (potionCountText != null)
                        potionCountText.text = $"[Q] x{party.PotionCount}";
                    if (potionIconImg != null)
                        potionIconImg.color = party.PotionCount > 0 ? Color.white : new Color(0.45f, 0.45f, 0.48f, 0.65f);
                }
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
                    subStageText.gameObject.SetActive(false); // Permanently removed per client spec!

                if (hintText != null)
                    hintText.text = "";

                bool bossUp = stage.IsBossActive && stage.ActiveBoss != null;
                if (bossBarRoot != null)
                    bossBarRoot.SetActive(bossUp);
                if (patrolCounterRoot != null)
                    patrolCounterRoot.SetActive(false);
                if (enemiesLeftText != null)
                    enemiesLeftText.gameObject.SetActive(false);

                if (bossUp)
                {
                    var b = stage.ActiveBoss;
                    if (bossNameText != null) bossNameText.text = Loc.Get("boss_wushurui");
                    if (bossHpFillImg != null) bossHpFillImg.fillAmount = Mathf.Clamp01(b.Hp / Mathf.Max(1f, b.MaxHp));
                    if (bossPoiseFillImg != null && bossPoiseFillImg.transform.parent != null)
                        bossPoiseFillImg.transform.parent.gameObject.SetActive(false);
                }
            }
        }
    }
}
