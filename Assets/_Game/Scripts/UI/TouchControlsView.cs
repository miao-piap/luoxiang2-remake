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
        public ActionPadButton jumpPad;
        public ActionPadButton dashPad;
        public ActionPadButton swapPad;
        public ActionPadButton weaponPad;
        public ActionPadButton ultPad;

        public Image attackChargeRing;
        public Image swapHighlightRing;
        public Text swapLabelText;
        public Image ultReadyRing;
        public Text ultLabelText;

        public Image swapPartnerIcon;
        public Sprite luoPortrait;
        public Sprite xiaPortrait;

        private Vector2 _homeAnchoredPos = new Vector2(210f, 185f);
        private int _activePointerId = -999;
        private Canvas _parentCanvas;

        private void Awake()
        {
            _parentCanvas = GetComponentInParent<Canvas>();
            WireButtons();
            RefreshVisibility();
        }

        private void WireButtons()
        {
            if (attackPad != null)
                attackPad.OnPressChanged = down => InputIntentSource.Instance?.TouchAttack(down);
            if (jumpPad != null)
                jumpPad.OnPressChanged = down => InputIntentSource.Instance?.TouchJump(down);
            if (dashPad != null)
                dashPad.OnPressChanged = down => { if (down) InputIntentSource.Instance?.TouchDash(); };
            if (swapPad != null)
                swapPad.OnPressChanged = down => { if (down) InputIntentSource.Instance?.TouchSwap(); };
            if (weaponPad != null)
                weaponPad.OnPressChanged = down => { if (down) InputIntentSource.Instance?.TouchCycleWeapon(); };
            if (ultPad != null)
                ultPad.OnPressChanged = down => { if (down) InputIntentSource.Instance?.TouchUltimate(); };
        }

        public void RefreshVisibility()
        {
            bool show = Application.isMobilePlatform || SaveService.Data.showTouchOnDesktop;
            if (touchLayerRoot != null)
                touchLayerRoot.SetActive(show);
            if (!show)
                ResetStick();
        }

        public void SetForceVisible(bool visible)
        {
            SaveService.SetShowTouchOnDesktop(visible);
            RefreshVisibility();
        }

        private void LateUpdate()
        {
            if (touchLayerRoot == null || !touchLayerRoot.activeSelf) return;

            var input = InputIntentSource.Instance;
            if (attackChargeRing != null)
            {
                float charge = input != null ? input.ChargeProgress01 : 0f;
                bool charging = charge > 0.02f;
                attackChargeRing.enabled = charging;
                attackChargeRing.fillAmount = charge;
            }

            var party = HeroPartyDirector.Instance;
            if (party != null)
            {
                if (swapPartnerIcon != null)
                    swapPartnerIcon.sprite = party.ActiveHeroId == HeroId.Luo ? xiaPortrait : luoPortrait;

                bool rageLocked = party.ActiveHeroId == HeroId.Luo && party.IsLuoRedHot;
                if (weaponPad != null)
                    weaponPad.gameObject.SetActive(party.UnlockedWeapons.Count >= 2 && !rageLocked);
                if (swapPad != null)
                    swapPad.gameObject.SetActive(party.PartnerSwapUnlocked);
                if (ultPad != null)
                    ultPad.gameObject.SetActive(party.UltimateUnlocked);

                bool parryReady = party.IsGoldParryAvailableNearHero;
                bool chainReady = party.IsChainReady;
                bool highlightSwap = parryReady || chainReady;
                if (swapHighlightRing != null)
                {
                    swapHighlightRing.enabled = highlightSwap;
                    if (highlightSwap)
                    {
                        float s = 1.06f + 0.10f * Mathf.Sin(Time.unscaledTime * 14f);
                        swapHighlightRing.rectTransform.localScale = new Vector3(s, s, 1f);
                        swapHighlightRing.color = new Color(1f, 0.86f, 0.18f, 0.98f);
                    }
                }
                if (swapPad != null)
                    swapPad.transform.localScale = highlightSwap
                        ? Vector3.one * (1.12f + 0.04f * Mathf.Sin(Time.unscaledTime * 14f))
                        : Vector3.one;
                if (swapLabelText != null)
                {
                    if (parryReady) swapLabelText.text = Loc.IsZh ? "金闪!" : "PARRY!";
                    else if (chainReady) swapLabelText.text = Loc.IsZh ? "连携!" : "CHAIN!";
                    else swapLabelText.text = Loc.IsZh ? "换人" : "SWAP";
                }

                bool ultReady = party.IsUltimateReady;
                if (ultReadyRing != null)
                {
                    ultReadyRing.enabled = ultReady;
                    if (ultReady)
                    {
                        float s = 1.06f + 0.10f * Mathf.Sin(Time.unscaledTime * 12f);
                        ultReadyRing.rectTransform.localScale = new Vector3(s, s, 1f);
                    }
                }
                if (ultPad != null)
                {
                    Color c = ultReady
                        ? new Color(1f, 0.78f, 0.22f, 0.96f)
                        : new Color(0.46f, 0.30f, 0.68f, 0.76f);
                    ultPad.idleColor = c;
                    if (ultPad.backgroundImg != null) ultPad.backgroundImg.color = c;
                }
                if (ultLabelText != null)
                {
                    ultLabelText.text = ultReady
                        ? (Loc.IsZh ? "大招!" : "ULT!")
                        : (Loc.IsZh ? "ULT" : "ULT");
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (joystickZoneRect == null || joyBaseRect == null) return;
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
    }
}
