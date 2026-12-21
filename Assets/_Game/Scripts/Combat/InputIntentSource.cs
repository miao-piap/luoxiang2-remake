using UnityEngine;
using UnityEngine.InputSystem;
using Luo2.Core;

namespace Luo2.Gameplay
{
    /// <summary>
    /// Unified input intent aggregator supporting Tap Attack vs Hold Charge Signature Skill!
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class InputIntentSource : MonoBehaviour
    {
        public static InputIntentSource Instance { get; private set; }

        private Vector2 _touchMove;
        private bool _touchActive;
        private bool _touchAttackQueued;
        private bool _touchAttackHeld;
        private bool _touchJumpQueued;
        private bool _touchJumpHeld;
        private bool _touchDashQueued;
        private bool _touchSwapQueued;
        private bool _touchWeaponQueued;
        private bool _touchUltimateQueued;
        private bool _touchHealQueued;
        private bool _touchSkillQueued;
        private bool _touchPickupQueued;
        private bool _touchInteractQueued;
        private bool _touchPauseQueued;

        private Vector2 _scriptMove;
        private bool _scriptActive;
        private bool _scriptAttackQueued;
        private bool _scriptChargeAttackQueued;
        private bool _scriptJumpQueued;
        private bool _scriptDashQueued;
        private bool _scriptSwapQueued;
        private bool _scriptWeaponQueued;
        private bool _scriptUltimateQueued;
        private bool _scriptHealQueued;
        private bool _scriptSkillQueued;
        private bool _scriptPickupQueued;
        private bool _scriptInteractQueued;
        private int _scriptSlotQueued = -1;

        private float _attackHoldTimer;
        private bool _chargeDispatchedForCurrentHold;

        public float MoveX { get; private set; }
        public float MoveY { get; private set; }
        public bool DownHeld { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool AttackPressed { get; private set; }
        public bool ChargeSpecialPressed { get; private set; }
        public float ChargeProgress01 => Mathf.Clamp01(_attackHoldTimer / CombatTuning.ChargeHoldThreshold);
        public bool DashPressed { get; private set; }
        public bool SwapPressed { get; private set; }
        public bool CycleWeaponPressed { get; private set; }
        public bool UltimatePressed { get; private set; }
        public bool HealPotionPressed { get; private set; }
        public bool SkillPressed { get; private set; }
        public bool PickupPressed { get; private set; }
        public bool Slot1Pressed { get; private set; }
        public bool Slot2Pressed { get; private set; }
        public bool Slot3Pressed { get; private set; }
        public bool TestTogglePressed { get; private set; }
        public bool AltPressedThisFrame { get; private set; }
        public bool AltHeld { get; private set; }
        public bool IsCursorRevealed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool RawCutsceneAdvancePressed { get; private set; }
        public bool RawCutsceneSkipPressed { get; private set; }

        public bool ControlsEnabled { get; set; } = true;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            float kbX = 0f;
            float kbY = 0f;
            bool kbJumpHeld = false;
            bool kbJumpDown = false;
            bool kbAtkDown = false;
            bool kbAtkHeld = false;
            bool kbDash = false;
            bool kbSwap = false;
            bool kbWpn = false;
            bool kbUlt = false;
            bool kbHeal = false;
            bool kbSkill = false;
            bool kbPickup = false;
            bool kbSlot1 = false;
            bool kbSlot2 = false;
            bool kbSlot3 = false;
            bool kbTestToggle = false;
            bool kbAltDown = false;
            bool kbAltHeld = false;
            bool kbInt = false;
            bool kbPause = false;
            bool kbCutAdv = false;
            bool kbCutSkip = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbX -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbX += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbY += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbY -= 1f;
                // Jump is strictly Space (W/S & Up/Down walk the 2.5D street lane!)
                kbJumpHeld = kb.spaceKey.isPressed;
                kbJumpDown = kb.spaceKey.wasPressedThisFrame;
                kbAtkDown = kb.jKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame;
                kbAtkHeld = kb.jKey.isPressed || kb.zKey.isPressed;
                kbDash = kb.kKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame;
                kbSwap = kb.tabKey.wasPressedThisFrame || kb.lKey.wasPressedThisFrame;
                kbHeal = kb.qKey.wasPressedThisFrame || kb.hKey.wasPressedThisFrame;
                kbSkill = kb.eKey.wasPressedThisFrame;
                kbPickup = kb.fKey.wasPressedThisFrame;
                kbSlot1 = kb.digit1Key.wasPressedThisFrame;
                kbSlot2 = kb.digit2Key.wasPressedThisFrame;
                kbSlot3 = kb.digit3Key.wasPressedThisFrame;
                kbTestToggle = kb.f1Key.wasPressedThisFrame;
                kbAltDown = kb.leftAltKey.wasPressedThisFrame || kb.rightAltKey.wasPressedThisFrame;
                kbAltHeld = kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;
                kbWpn = false;
                kbUlt = false;
                kbInt = kb.eKey.wasPressedThisFrame;
                kbPause = kb.escapeKey.wasPressedThisFrame;
                kbCutAdv = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.jKey.wasPressedThisFrame;
                kbCutSkip = kb.escapeKey.wasPressedThisFrame;
            }

            RawCutsceneAdvancePressed = kbCutAdv;
            RawCutsceneSkipPressed = kbCutSkip;
            AltPressedThisFrame = kbAltDown;
            AltHeld = kbAltHeld;
            TestTogglePressed = kbTestToggle;
            PausePressed = kbPause || _touchPauseQueued;
            _touchPauseQueued = false;

            if (!ControlsEnabled)
            {
                MoveX = MoveY = 0f;
                DownHeld = JumpHeld = false;
                JumpPressed = AttackPressed = ChargeSpecialPressed = DashPressed = SwapPressed = CycleWeaponPressed = UltimatePressed = HealPotionPressed = SkillPressed = PickupPressed = Slot1Pressed = Slot2Pressed = Slot3Pressed = InteractPressed = false;
                _attackHoldTimer = 0f;
                _chargeDispatchedForCurrentHold = false;
                ClearQueuedActions();
                return;
            }

            if (AltPressedThisFrame)
                IsCursorRevealed = !IsCursorRevealed;
            if (AltHeld)
                IsCursorRevealed = true;

            if (_scriptActive)
            {
                MoveX = Mathf.Clamp(_scriptMove.x, -1f, 1f);
                MoveY = Mathf.Clamp(_scriptMove.y, -1f, 1f);
            }
            else if (_touchActive)
            {
                MoveX = Mathf.Clamp(_touchMove.x, -1f, 1f);
                MoveY = Mathf.Clamp(_touchMove.y, -1f, 1f);
            }
            else
            {
                MoveX = kbX;
                MoveY = kbY;
            }

            DownHeld = MoveY < -0.45f;
            JumpHeld = kbJumpHeld || _touchJumpHeld;
            JumpPressed = kbJumpDown || _touchJumpQueued || _scriptJumpQueued;

            // Extra mechanics (Hold Charge, Weapon Cycle, Ultimate) disabled in V15
            ChargeSpecialPressed = false;
            _attackHoldTimer = 0f;
            _chargeDispatchedForCurrentHold = false;

            AttackPressed = kbAtkDown || _touchAttackQueued || _scriptAttackQueued;
            DashPressed = kbDash || _touchDashQueued || _scriptDashQueued;
            SwapPressed = kbSwap || _touchSwapQueued || _scriptSwapQueued;
            CycleWeaponPressed = false;
            UltimatePressed = false;
            HealPotionPressed = kbHeal || _touchHealQueued || _scriptHealQueued;
            SkillPressed = kbSkill || _touchSkillQueued || _scriptSkillQueued;
            PickupPressed = kbPickup || _touchPickupQueued || _scriptPickupQueued;
            Slot1Pressed = kbSlot1 || _scriptSlotQueued == 0;
            Slot2Pressed = kbSlot2 || _scriptSlotQueued == 1;
            Slot3Pressed = kbSlot3 || _scriptSlotQueued == 2;
            InteractPressed = kbInt || _touchInteractQueued || _scriptInteractQueued;

            if ((AttackPressed || DashPressed || SkillPressed) && !AltHeld)
            {
                var st = Chapter1StageDirector.Instance;
                bool keepForShopTut = st != null && st.PostAmbushPhase == PostAmbushTutorialPhase.RevealMouseAndOpenShop;
                if (!keepForShopTut)
                    IsCursorRevealed = false;
            }

            ClearQueuedActions();
        }

        private void ClearQueuedActions()
        {
            _touchAttackQueued = _touchJumpQueued = _touchDashQueued = false;
            _touchSwapQueued = _touchWeaponQueued = _touchUltimateQueued = _touchHealQueued = _touchSkillQueued = _touchPickupQueued = _touchInteractQueued = false;
            _scriptAttackQueued = _scriptChargeAttackQueued = _scriptJumpQueued = _scriptDashQueued = false;
            _scriptSwapQueued = _scriptWeaponQueued = _scriptUltimateQueued = _scriptHealQueued = _scriptSkillQueued = _scriptPickupQueued = _scriptInteractQueued = false;
            _scriptSlotQueued = -1;
        }

        // --- Touch UI Hooks ---
        public void SetTouchStick(bool active, Vector2 stick)
        {
            _touchActive = active;
            _touchMove = active ? stick : Vector2.zero;
        }

        public void TouchAttack(bool down)
        {
            _touchAttackHeld = down;
            if (down) _touchAttackQueued = true;
        }

        public void TouchJump(bool down)
        {
            _touchJumpHeld = down;
            if (down) _touchJumpQueued = true;
        }

        public void TouchDash() => _touchDashQueued = true;
        public void TouchSwap() => _touchSwapQueued = true;
        public void TouchCycleWeapon() => _touchWeaponQueued = true;
        public void TouchUltimate() => _touchUltimateQueued = true;
        public void TouchHealPotion() => _touchHealQueued = true;
        public void TouchSkill() => _touchSkillQueued = true;
        public void TouchPickup() => _touchPickupQueued = true;
        public void TouchInteract() => _touchInteractQueued = true;
        public void TouchPause() => _touchPauseQueued = true;
        public void SetCursorRevealed(bool revealed) => IsCursorRevealed = revealed;

        // --- Automated Playtest Hooks ---
        public void SetScriptMove(bool active, Vector2 move)
        {
            _scriptActive = active;
            _scriptMove = active ? move : Vector2.zero;
        }

        public void ScriptAttack() => _scriptAttackQueued = true;
        public void ScriptChargeSpecial() => _scriptChargeAttackQueued = true;
        public void ScriptJump() => _scriptJumpQueued = true;
        public void ScriptDash() => _scriptDashQueued = true;
        public void ScriptSwap() => _scriptSwapQueued = true;
        public void ScriptCycleWeapon() => _scriptWeaponQueued = true;
        public void ScriptUltimate() => _scriptUltimateQueued = true;
        public void ScriptHealPotion() => _scriptHealQueued = true;
        public void ScriptSkill() => _scriptSkillQueued = true;
        public void ScriptPickup() => _scriptPickupQueued = true;
        public void ScriptToggleCursorReveal(bool revealed) => IsCursorRevealed = revealed;
        public void ScriptSlot(int slotIndex) => _scriptSlotQueued = slotIndex;
        public void ScriptInteract() => _scriptInteractQueued = true;
    }
}
