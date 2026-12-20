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
        public Sprite xiaPortrait;
        public Sprite hammerSprite;
        public Sprite wrenchSprite;
        public Sprite pistolSprite;

        [Header("Top-Left Party Widgets")]
        public Image activePortraitImg;
        public Text activeHeroNameText;
        public Image hpGhostFillImg;
        public Image hpFillImg;
        public Text hpNumberText;
        public Image[] dashChargeImgs;

        public Image standbyPortraitImg;
        public Image swapCooldownOverlay;
        public Image chainPulseBorder;
        public Image[] assistPointImgs;

        [Header("Top-Right Single Weapon Slot & Hero Moveset Tag")]
        public Image weaponIconImg;
        public Text weaponNameText;
        public Text movesetSummaryText;
        public GameObject weaponCycleBadge;
        public GameObject ammoBarRoot;
        public Text ammoCountText;
        public Button pauseButton;

        [Header("Top-Center Boss Bar & Counter")]
        public GameObject bossBarRoot;
        public Text bossNameText;
        public Image bossHpFillImg;
        public Image bossPoiseFillImg;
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
            calloutText.text = message;
            calloutText.color = color;
            calloutText.gameObject.SetActive(true);
            _calloutTimer = 1.75f;
        }

        private void LateUpdate()
        {
            var party = HeroPartyDirector.Instance;
            if (party == null) return;

            bool isLuo = party.ActiveHeroId == HeroId.Luo;
            if (activePortraitImg != null)
                activePortraitImg.sprite = isLuo ? luoPortrait : xiaPortrait;
            if (standbyPortraitImg != null)
                standbyPortraitImg.sprite = isLuo ? xiaPortrait : luoPortrait;

            if (activeHeroNameText != null)
                activeHeroNameText.text = Loc.HeroName(party.ActiveHeroId);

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
                    assistPointImgs[i].color = i < party.AssistPoints
                        ? new Color(1f, 0.82f, 0.24f, 1f)
                        : new Color(0.24f, 0.22f, 0.30f, 0.65f);
                }
            }

            // Single Weapon Slot + Distinct Hero×Weapon Moveset Summary!
            WeaponId wpn = party.CurrentWeapon;
            if (weaponNameText != null)
                weaponNameText.text = Loc.WeaponName(wpn);
            if (movesetSummaryText != null)
                movesetSummaryText.text = party.GetCurrentMovesetBanner();

            if (weaponIconImg != null)
            {
                Sprite wSpr = wpn switch
                {
                    WeaponId.Hammer => hammerSprite,
                    WeaponId.Wrench => wrenchSprite,
                    WeaponId.NailPistol => pistolSprite,
                    _ => null
                };
                weaponIconImg.sprite = wSpr;
                weaponIconImg.enabled = wSpr != null;
            }

            if (weaponCycleBadge != null)
                weaponCycleBadge.SetActive(party.UnlockedWeapons.Count >= 2);

            if (ammoBarRoot != null)
            {
                bool showAmmo = wpn == WeaponId.NailPistol;
                ammoBarRoot.SetActive(showAmmo);
                if (showAmmo && ammoCountText != null)
                    ammoCountText.text = $"{party.NailAmmo} / {CombatTuning.NailPistolMaxAmmo}";
            }

            // Style Rank + Combo Counter
            string rank = party.StyleRank;
            if (styleRankText != null)
            {
                bool hasRank = !string.IsNullOrEmpty(rank);
                styleRankText.gameObject.SetActive(hasRank);
                if (hasRank)
                {
                    styleRankText.text = rank;
                    styleRankText.color = rank.StartsWith("S")
                        ? new Color(1f, 0.82f, 0.18f)
                        : new Color(0.42f, 0.92f, 1f);
                }
            }

            if (comboText != null)
            {
                bool showCombo = party.ComboHits >= 2;
                comboText.gameObject.SetActive(showCombo);
                if (showCombo)
                    comboText.text = $"{party.ComboHits} HITS!";
            }

            if (_calloutTimer > 0f)
            {
                _calloutTimer -= Time.unscaledDeltaTime;
                if (_calloutTimer <= 0f && calloutText != null)
                    calloutText.gameObject.SetActive(false);
            }

            // Top-Center Boss Bar vs Patrol Counter
            var stage = Chapter1StageDirector.Instance;
            if (stage != null)
            {
                if (hintText != null)
                    hintText.text = Loc.Get(stage.CurrentHintKey);

                bool bossUp = stage.IsBossActive && stage.ActiveBoss != null;
                if (bossBarRoot != null)
                    bossBarRoot.SetActive(bossUp);
                if (enemiesLeftText != null)
                    enemiesLeftText.gameObject.SetActive(!bossUp);

                if (bossUp)
                {
                    var b = stage.ActiveBoss;
                    if (bossNameText != null) bossNameText.text = Loc.Get("boss_captain");
                    if (bossHpFillImg != null) bossHpFillImg.fillAmount = Mathf.Clamp01(b.Hp / Mathf.Max(1f, b.MaxHp));
                    if (bossPoiseFillImg != null) bossPoiseFillImg.fillAmount = Mathf.Clamp01(b.Poise / Mathf.Max(1f, b.MaxPoise));
                }
                else if (enemiesLeftText != null)
                {
                    enemiesLeftText.text = Loc.IsZh
                        ? $"街头受控巡逻：{stage.TotalEnemiesRemaining}"
                        : $"TRANCED PATROLS: {stage.TotalEnemiesRemaining}";
                }
            }
        }
    }
}
