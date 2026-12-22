using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Luo2.UI
{
    /// <summary>
    /// V32 Reversible Mobile UI Scale & Readability Adapter:
    /// - Desktop (!IsMobileLayoutActive): keeps exact 1920x1080 match=0.5 layout and original font sizes.
    /// - Android/Mobile (IsMobileLayoutActive): switches CanvasScaler to 1500x844 matchHeight=1.0 (~1.28x global boost)
    ///   and enlarges body/dialogue/quest/HUD text + container heights so mobile players read effortlessly with zero clipping.
    /// </summary>
    public sealed class MobileUiAdapter : MonoBehaviour
    {
        public static MobileUiAdapter Instance { get; private set; }
        public static bool ForceMobileLayoutForTest;
        public static bool IsMobileLayoutActive => Application.isMobilePlatform || ForceMobileLayoutForTest;

        public CanvasScaler canvasScaler;
        public RectTransform tutorialCardRt;
        public RectTransform tutorialBodyRt;
        public RectTransform dialogueScrimRt;
        public RectTransform dialogueContentRt;
        public RectTransform dialogueBodyRt;
        public RectTransform cutsceneScrimRt;
        public RectTransform cutsceneContentRt;
        public RectTransform cutsceneBodyRt;
        public RectTransform activeVitalsRt;
        public RectTransform partyRosterRt;

        private readonly Dictionary<Text, int> _baseFontSizes = new Dictionary<Text, int>();
        private readonly Dictionary<RectTransform, Vector2> _baseSizes = new Dictionary<RectTransform, Vector2>();
        private readonly Dictionary<RectTransform, Vector2> _basePos = new Dictionary<RectTransform, Vector2>();
        private bool _lastAppliedMobile;
        private bool _initialized;

        private void Awake()
        {
            Instance = this;
            CacheBaseMetrics();
            ApplyLayout();
        }

        private void Update()
        {
            bool cur = IsMobileLayoutActive;
            if (!_initialized || cur != _lastAppliedMobile)
                ApplyLayout();
        }

        private void CacheBaseMetrics()
        {
            if (_initialized) return;
            _initialized = true;

            var texts = GetComponentsInChildren<Text>(includeInactive: true);
            foreach (var t in texts)
            {
                if (t != null && !_baseFontSizes.ContainsKey(t))
                    _baseFontSizes[t] = t.fontSize;
            }

            CacheSize(tutorialCardRt);
            CacheSize(tutorialBodyRt);
            CacheSize(dialogueScrimRt);
            CacheSize(dialogueContentRt);
            CacheSize(dialogueBodyRt);
            CacheSize(cutsceneScrimRt);
            CacheSize(cutsceneContentRt);
            CacheSize(cutsceneBodyRt);
            CacheSize(activeVitalsRt);
            CacheSize(partyRosterRt);
            CachePos(partyRosterRt);
        }

        private void CachePos(RectTransform rt)
        {
            if (rt != null && !_basePos.ContainsKey(rt))
                _basePos[rt] = rt.anchoredPosition;
        }

        private void RestorePos(RectTransform rt)
        {
            if (rt != null && _basePos.TryGetValue(rt, out var pos))
                rt.anchoredPosition = pos;
        }

        private void CacheSize(RectTransform rt)
        {
            if (rt != null && !_baseSizes.ContainsKey(rt))
                _baseSizes[rt] = rt.sizeDelta;
        }

        private void RestoreSize(RectTransform rt)
        {
            if (rt != null && _baseSizes.TryGetValue(rt, out var sz))
                rt.sizeDelta = sz;
        }

        public void ApplyLayout()
        {
            CacheBaseMetrics();
            bool mob = IsMobileLayoutActive;
            _lastAppliedMobile = mob;

            if (canvasScaler != null)
            {
                if (mob)
                {
                    canvasScaler.referenceResolution = new Vector2(1500f, 844f);
                    canvasScaler.matchWidthOrHeight = 1.0f;
                }
                else
                {
                    canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
                    canvasScaler.matchWidthOrHeight = 0.5f;
                }
            }

            foreach (var kv in _baseFontSizes)
            {
                var txt = kv.Key;
                if (txt == null) continue;
                int baseSz = kv.Value;
                if (!mob)
                {
                    txt.fontSize = baseSz;
                    continue;
                }

                string nm = txt.name;
                if (nm == "DialogueBody" || nm == "CutsceneBody")
                    txt.fontSize = baseSz + 5;
                else if (nm == "TutTitle" || nm == "TutBody")
                    txt.fontSize = baseSz + 5;
                else if (nm == "ActiveHeroName" || nm == "HpNumbers" || nm == "NoticeBodyText" || nm == "TitleVersionText")
                    txt.fontSize = baseSz + 4;
                else if (nm == "FormDesc" || nm == "FormStatus")
                    txt.fontSize = baseSz + 2;
                else if (nm == "Label" && txt.transform.parent != null && txt.transform.parent.name.StartsWith("Pad_"))
                    txt.fontSize = baseSz + 4;
                else if (baseSz <= 24)
                    txt.fontSize = baseSz + 3;
                else if (baseSz <= 32)
                    txt.fontSize = baseSz + 2;
                else
                    txt.fontSize = baseSz;
            }

            if (mob)
            {
                if (tutorialCardRt != null) tutorialCardRt.sizeDelta = new Vector2(560f, 122f);
                if (dialogueScrimRt != null) dialogueScrimRt.sizeDelta = new Vector2(0f, 272f);
                if (dialogueContentRt != null) dialogueContentRt.sizeDelta = new Vector2(1140f, 184f);
                if (dialogueBodyRt != null) dialogueBodyRt.sizeDelta = new Vector2(0f, 96f);
                if (cutsceneScrimRt != null) cutsceneScrimRt.sizeDelta = new Vector2(0f, 304f);
                if (cutsceneContentRt != null) cutsceneContentRt.sizeDelta = new Vector2(1240f, 182f);
                if (cutsceneBodyRt != null) cutsceneBodyRt.sizeDelta = new Vector2(1090f, 112f);
                if (activeVitalsRt != null) activeVitalsRt.sizeDelta = new Vector2(440f, 74f);
                if (partyRosterRt != null)
                {
                    partyRosterRt.sizeDelta = new Vector2(276f, 268f);
                    partyRosterRt.anchoredPosition = new Vector2(-18f, 168f);
                }
            }
            else
            {
                RestoreSize(tutorialCardRt);
                RestoreSize(dialogueScrimRt);
                RestoreSize(dialogueContentRt);
                RestoreSize(dialogueBodyRt);
                RestoreSize(cutsceneScrimRt);
                RestoreSize(cutsceneContentRt);
                RestoreSize(cutsceneBodyRt);
                RestoreSize(activeVitalsRt);
                RestoreSize(partyRosterRt);
                RestorePos(partyRosterRt);
            }

            Canvas.ForceUpdateCanvases();
        }
    }
}
