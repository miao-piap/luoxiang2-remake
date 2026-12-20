using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// Pure uGUI HUD (1920x1080 CanvasScaler + SafeAreaFitter, zero OnGUI).
    /// Displays: Active Hero Portrait + HP & ghost trail + Dash charges, Standby Partner Portrait +
    /// 6 Assist Point diamonds + Chain pulse ring, Single Weapon Slot + Nail Ammo, Combo & Callout banners.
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

        [Header("Top-Right Single Weapon Slot & Pause")]
        public Image weaponIconImg;
        public Text weaponNameText;
        public GameObject weaponCycleBadge;
        public GameObject ammoBarRoot;
        public Text ammoCountText;
        public Button pauseButton;

        [Header("Center Callouts & Hints")]
        public Text comboText;
        public Text calloutText;
        public Text hintText;
        public Text enemiesLeftText;

        private float _ghostHpFrac = 1f;
        private float _calloutTimer;

        private void Start()
        {
            if (HeroPartyDirector.Instance != null)
                HeroPartyDirector.Instance.OnCombatCallout += ShowCallout;

            if (pauseButton != null)
                pauseButton.onClick.AddListener(() => InputIntentSource.Instance?.TouchPause());

            Loc.OnLanguageChanged += RefreshStaticText;
            RefreshStaticText();
        }

        private void OnDestroy()
        {
            Loc.OnLanguageChanged -= RefreshStaticText;
            if (HeroPartyDirector.Instance != null)
                HeroPartyDirector.Instance.OnCombatCallout -= ShowCallout;
        }

        public void ShowCallout(string message, Color color)
        {
            if (calloutText == null) return;
            calloutText.text = message;
            calloutText.color = color;
            calloutText.gameObject.SetActive(true);
            _calloutTimer = 1.65f;
        }

        private void RefreshStaticText()
        {
            // Dynamic labels update every frame in LateUpdate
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

            // Single Weapon Slot
            WeaponId wpn = party.CurrentWeapon;
            if (weaponNameText != null)
                weaponNameText.text = Loc.WeaponName(wpn);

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

            // Combo & Callouts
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

            var stage = Chapter1StageDirector.Instance;
            if (stage != null)
            {
                if (hintText != null)
                    hintText.text = Loc.Get(stage.CurrentHintKey);
                if (enemiesLeftText != null)
                    enemiesLeftText.text = Loc.IsZh
                        ? $"剩余受控居民：{stage.TotalEnemiesRemaining}"
                        : $"TRANCED FOES: {stage.TotalEnemiesRemaining}";
            }
        }
    }
}
