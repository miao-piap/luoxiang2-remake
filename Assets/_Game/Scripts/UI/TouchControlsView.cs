using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// True Floating Joystick + Right-hand Action Button Cluster:
    /// - Touching anywhere in the left 44% zone snaps the joystick base directly under the finger.
    /// - Deadzone 0.13 per PLANNING-BOOK.md; supports downward push + Attack for Luo's Air Slam!
    /// - Genuine GraphicRaycaster targets verified by EventSystem.RaycastAll.
    /// </summary>
    public sealed class TouchControlsView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public GameObject touchLayerRoot;
        public RectTransform joystickZoneRect;
        public RectTransform joyBaseRect;
        public RectTransform joyKnobRect;
        public float maxRadiusPx = 82f;
        public float deadzone = 0.13f;

        public ActionPadButton attackPad;
        public ActionPadButton dashPad;
        public ActionPadButton swapPad;
        public ActionPadButton weaponPad;
        public ActionPadButton ultPad;
        public ActionPadButton potionPad;
        public ActionPadButton skillPad;
        public ActionPadButton pickupPad;

        public Image attackChargeRing;
        public Image swapHighlightRing;
        public Text swapLabelText;
        public Image ultReadyRing;
        public Text ultLabelText;
        public Text potionLabelText;
        public Image skillIconImg;
        public Sprite luoSkillIcon;
        public Sprite xiaWindSkillIcon;
        public Sprite xiaFistSkillIcon;
        public Sprite zhuoSkillIcon;
        public Image skillCdOverlay;
        public Text skillLabelText;
        public Text pickupLabelText;

        public Image swapPartnerIcon;
        public Sprite luoPortrait;
        public Sprite xiaPortrait;

        private Vector2 _homeAnchoredPos = new Vector2(210f, 185f);
        private int _activePointerId = -999;
        private Canvas _parentCanvas;
        private CanvasGroup _touchCanvasGroup;

        private void Awake()
        {
            _parentCanvas = GetComponentInParent<Canvas>();
            if (touchLayerRoot != null)
            {
                _touchCanvasGroup = touchLayerRoot.GetComponent<CanvasGroup>();
                if (_touchCanvasGroup == null)
                    _touchCanvasGroup = touchLayerRoot.AddComponent<CanvasGroup>();
            }
            WireButtons();
            RefreshVisibility();
        }

        private void WireButtons()
        {
            if (attackPad != null)
                attackPad.OnPressChanged = down => InputIntentSource.Instance?.TouchAttack(down);
            if (dashPad != null)
                dashPad.OnPressChanged = down => { if (down) InputIntentSource.Instance?.TouchDash(); };
            if (swapPad != null)
                swapPad.OnPressChanged = down => { if (down) InputIntentSource.Instance?.TouchSwap(); };
            if (weaponPad != null)
                weaponPad.OnPressChanged = down => { if (down) InputIntentSource.Instance?.TouchCycleWeapon(); };
            if (ultPad != null)
                ultPad.OnPressChanged = down => { if (down) InputIntentSource.Instance?.TouchUltimate(); };
            if (potionPad != null)
                potionPad.OnPressChanged = down => { if (down) InputIntentSource.Instance?.TouchHealPotion(); };
            if (skillPad != null)
                skillPad.OnPressChanged = down => InputIntentSource.Instance?.TouchSkill(down);
            if (pickupPad != null)
                pickupPad.OnPressChanged = down => { if (down) InputIntentSource.Instance?.TouchPickup(); };
        }

        public void RefreshVisibility()
        {
            bool show = Application.isMobilePlatform || SaveService.Data.showTouchOnDesktop;
            if (touchLayerRoot != null)
                touchLayerRoot.SetActive(show);
            if (!show)
                ReleaseAllTouch();
        }

        public void SetForceVisible(bool visible)
        {
            SaveService.SetShowTouchOnDesktop(visible);
            RefreshVisibility();
        }

        private void LateUpdate()
        {
            if (touchLayerRoot == null) return;
            if (!touchLayerRoot.activeSelf)
            {
                // Panels hide the layer directly (shop/team/pause/title);
                // a stick or pad held at that moment never gets its
                // pointer-up, so drop held state here.
                if (_activePointerId != -999
                    || (attackPad != null && attackPad.IsPressed)
                    || (skillPad != null && skillPad.IsPressed))
                    ReleaseAllTouch();
                return;
            }

            // V32: Hide & release touch raycasts during dialogue so tapping anywhere advances cleanly!
            bool dialogueOpen = DialogueBannerView.Instance != null && DialogueBannerView.Instance.IsDialogueVisible;
            if (_touchCanvasGroup != null)
            {
                if (dialogueOpen)
                {
                    if (_touchCanvasGroup.blocksRaycasts) ReleaseAllTouch();
                    _touchCanvasGroup.alpha = 0f;
                    _touchCanvasGroup.blocksRaycasts = false;
                    _touchCanvasGroup.interactable = false;
                    return;
                }
                _touchCanvasGroup.alpha = 1f;
                _touchCanvasGroup.blocksRaycasts = true;
                _touchCanvasGroup.interactable = true;
            }

            if (attackChargeRing != null)
                attackChargeRing.enabled = false;

            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                if (swapPartnerIcon != null)
                    swapPartnerIcon.sprite = party.ActiveHeroId == HeroId.Luo ? xiaPortrait : luoPortrait;

                if (weaponPad != null) weaponPad.gameObject.SetActive(false);
                if (ultPad != null) ultPad.gameObject.SetActive(false);
                if (attackPad != null) attackPad.gameObject.SetActive(party.AttackAndDodgeUnlocked);
                if (dashPad != null) dashPad.gameObject.SetActive(party.AttackAndDodgeUnlocked);
                if (swapHighlightRing != null) swapHighlightRing.enabled = false;
                if (ultReadyRing != null) ultReadyRing.enabled = false;

                if (swapPad != null)
                {
                    swapPad.gameObject.SetActive(party.PartnerSwapUnlocked);
                    swapPad.transform.localScale = Vector3.one;
                }
                if (swapLabelText != null)
                    swapLabelText.text = party.ShieldFightSwapLocked
                        ? (Loc.IsZh ? "锁定" : "LOCK")
                        : (party.StorySwapLocked ? (Loc.IsZh ? "锁定" : "LOCK") : (Loc.IsZh ? "换人" : "SWAP"));
                if (swapPad != null && swapPad.backgroundImg != null)
                    swapPad.backgroundImg.color = party.IsSwapLocked
                        ? new Color(0.28f, 0.28f, 0.32f, 0.75f) : swapPad.idleColor;

                if (potionPad != null)
                {
                    potionPad.gameObject.SetActive(party.PotionUnlocked);
                    Color c = party.PotionCount > 0
                        ? new Color(0.14f, 0.24f, 0.22f, 0.88f)
                        : new Color(0.12f, 0.14f, 0.20f, 0.65f);
                    potionPad.idleColor = c;
                    if (potionPad.backgroundImg != null) potionPad.backgroundImg.color = c;
                }
                if (potionLabelText != null)
                    potionLabelText.text = $"{Loc.Get("hud_potion")} {party.PotionCount}";

                bool showActiveSkill = party.ActiveHeroHasSkillUnlocked;
                if (skillPad != null)
                    skillPad.gameObject.SetActive(showActiveSkill);
                if (showActiveSkill)
                {
                    if (skillIconImg != null)
                        skillIconImg.sprite = party.ActiveFormId == CharacterFormId.LuoClassic ? luoSkillIcon
                            : (party.ActiveFormId == CharacterFormId.ZhuoNinja ? zhuoSkillIcon
                            : (party.ActiveFormId == CharacterFormId.XiaClassic ? xiaFistSkillIcon : xiaWindSkillIcon));
                    float cdRemain = party.ActiveHeroSkillCooldownRemaining;
                    bool recastWindow = party.ActiveFormId == CharacterFormId.ZhuoNinja && party.IsZhuoRecastWindowOpen;
                    if (skillCdOverlay != null)
                    {
                        skillCdOverlay.fillAmount = recastWindow ? party.ZhuoRecastWindowRatio : party.ActiveHeroSkillCooldownRatio;
                        skillCdOverlay.color = recastWindow
                            ? new Color(0.55f, 0.08f, 0.12f, 0.45f) : new Color(0.05f, 0.08f, 0.14f, 0.76f);
                    }
                    if (skillLabelText != null)
                        skillLabelText.text = recastWindow
                            ? party.ZhuoRecastWindowRemaining.ToString("F1")
                            : (cdRemain > 0.05f ? cdRemain.ToString("F1") : (Loc.IsZh ? "技能" : "SKILL"));
                }

                if (pickupPad != null)
                {
                    var nearest = party.ActiveHero != null ? LootDrop2D.FindNearestInRange(party.ActiveHero.transform.position) : null;
                    bool showPick = nearest != null;
                    pickupPad.gameObject.SetActive(showPick);
                    if (showPick && pickupLabelText != null)
                        pickupLabelText.text = Loc.IsZh ? "拾取" : "PICK";
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (joystickZoneRect == null || joyBaseRect == null) return;
            if (_activePointerId != -999) return; // first finger owns the stick
            _activePointerId = eventData.pointerId;
            Camera cam = _parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _parentCanvas.worldCamera : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)joyBaseRect.parent, eventData.position, cam, out Vector2 localPt))
            {
                joyBaseRect.anchoredPosition = localPt;
            }
            if (joyKnobRect != null) joyKnobRect.anchoredPosition = Vector2.zero;
            InputIntentSource.Instance?.SetTouchStick(true, Vector2.zero);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId || joyBaseRect == null) return;
            Camera cam = _parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _parentCanvas.worldCamera : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)joyBaseRect.parent, eventData.position, cam, out Vector2 localPt))
            {
                Vector2 delta = localPt - joyBaseRect.anchoredPosition;
                Vector2 clamped = Vector2.ClampMagnitude(delta, maxRadiusPx);
                if (joyKnobRect != null) joyKnobRect.anchoredPosition = clamped;

                Vector2 norm = clamped / Mathf.Max(1f, maxRadiusPx);
                if (norm.magnitude < deadzone)
                    norm = Vector2.zero;
                InputIntentSource.Instance?.SetTouchStick(true, norm);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            ResetStick();
        }

        private void ResetStick()
        {
            _activePointerId = -999;
            if (joyBaseRect != null) joyBaseRect.anchoredPosition = _homeAnchoredPos;
            if (joyKnobRect != null) joyKnobRect.anchoredPosition = Vector2.zero;
            InputIntentSource.Instance?.SetTouchStick(false, Vector2.zero);
        }

        /// <summary>
        /// Release the stick and every action pad. Called whenever the
        /// touch layer is hidden, dialogue takes the screen, or the app
        /// loses focus, so no held input can stick across the switch.
        /// </summary>
        public void ReleaseAllTouch()
        {
            ResetStick();
            attackPad?.ForceRelease();
            dashPad?.ForceRelease();
            swapPad?.ForceRelease();
            weaponPad?.ForceRelease();
            ultPad?.ForceRelease();
            potionPad?.ForceRelease();
            skillPad?.ForceRelease();
            pickupPad?.ForceRelease();
        }

        private void OnDisable() => ReleaseAllTouch();

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ReleaseAllTouch();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ReleaseAllTouch();
        }
    }
}
