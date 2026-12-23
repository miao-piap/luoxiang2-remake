using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Luo2.Core;
using Luo2.Gameplay;

namespace Luo2.UI
{
    /// <summary>
    /// Galgame-style story backlog: every dialogue / cutscene line shown this
    /// run is recorded; tapping a row replays that line's Japanese voice.
    /// UI is built at runtime on its own overlay canvas so it can open from
    /// the dialogue banner or the pause menu without scene wiring.
    /// </summary>
    public sealed class StoryBacklogView : MonoBehaviour
    {
        public struct Entry
        {
            public string Speaker;
            public string Body;
            public string VoiceKey;
        }

        private static readonly List<Entry> Entries = new List<Entry>();
        private static StoryBacklogView _instance;

        public static int EntryCount => Entries.Count;
        public static bool IsOpen => _instance != null && _instance._root != null && _instance._root.activeSelf;

        private GameObject _root;
        private RectTransform _content;
        private Font _font;
        private Text _titleText;
        private Text _hintText;
        private Text _closeBtnText;

        public static void Record(string speaker, string body, string voiceKey)
        {
            if (string.IsNullOrWhiteSpace(body)) return;
            if (Entries.Count > 0)
            {
                var last = Entries[Entries.Count - 1];
                if (last.Speaker == speaker && last.Body == body) return;
            }
            Entries.Add(new Entry { Speaker = speaker ?? "", Body = body, VoiceKey = voiceKey });
            if (Entries.Count > 200) Entries.RemoveAt(0);
        }

        public static void Open()
        {
            EnsureInstance();
            _instance.Rebuild();
            _instance._root.SetActive(true);
            GameFeelDirector.Instance?.AcquirePause(PauseOwner.StoryBacklog);
        }

        public static void Close()
        {
            if (_instance != null && _instance._root != null) _instance._root.SetActive(false);
            GameFeelDirector.Instance?.ReleasePause(PauseOwner.StoryBacklog);
            AudioDirector.Instance?.StopVoice();
        }

        public static void ClearEntries()
        {
            Close();
            Entries.Clear();
        }

        private void OnDisable()
        {
            GameFeelDirector.Instance?.ReleasePause(PauseOwner.StoryBacklog);
        }

        private void OnDestroy()
        {
            GameFeelDirector.Instance?.ReleasePause(PauseOwner.StoryBacklog);
        }

        private static void EnsureInstance()
        {
            if (_instance != null) return;
            var go = new GameObject("StoryBacklog");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<StoryBacklogView>();
            _instance.Build();
        }

        private Font ResolveFont()
        {
            if (_font != null) return _font;
            var dlg = DialogueBannerView.Instance;
            if (dlg != null && dlg.dialogueBodyText != null) _font = dlg.dialogueBodyText.font;
            if (_font == null)
            {
                var hud = FindFirstObjectByType<HudView>();
                if (hud != null && hud.activeHeroNameText != null) _font = hud.activeHeroNameText.font;
            }
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _font;
        }

        private void Build()
        {
            var canvasGo = new GameObject("BacklogCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            _root = new GameObject("BacklogRoot");
            _root.transform.SetParent(canvasGo.transform, false);
            var rootRt = _root.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            var dim = _root.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.03f, 0.06f, 0.82f);

            var panel = MakeRect("Panel", _root.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1020f, 600f));
            panel.gameObject.AddComponent<Image>().color = new Color(0.07f, 0.09f, 0.14f, 0.97f);

            _titleText = MakeText("Title", panel, Loc.Get("backlog_title"), 30,
                new Color(0.93f, 0.82f, 0.55f), TextAnchor.MiddleLeft);
            _titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _titleText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _titleText.rectTransform.pivot = new Vector2(0f, 1f);
            _titleText.rectTransform.anchoredPosition = new Vector2(36f, -22f);
            _titleText.rectTransform.sizeDelta = new Vector2(600f, 42f);

            _hintText = MakeText("Hint", panel, Loc.Get("backlog_hint"), 17,
                new Color(0.75f, 0.78f, 0.85f), TextAnchor.MiddleLeft);
            _hintText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _hintText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _hintText.rectTransform.pivot = new Vector2(0f, 1f);
            _hintText.rectTransform.anchoredPosition = new Vector2(36f, -66f);
            _hintText.rectTransform.sizeDelta = new Vector2(700f, 28f);

            var closeBtn = MakeButton("Close", panel, Loc.Get("backlog_close"), 20,
                new Color(0.16f, 0.19f, 0.27f, 1f), new Color(0.95f, 0.93f, 0.88f));
            _closeBtnText = closeBtn.GetComponentInChildren<Text>();
            var closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-28f, -24f);
            closeRt.sizeDelta = new Vector2(150f, 52f);
            closeBtn.onClick.AddListener(Close);

            // Scroll area
            var viewport = MakeRect("Viewport", panel, new Vector2(0.5f, 0.5f), new Vector2(0f, -48f), new Vector2(948f, 452f));
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.03f);
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            _content = MakeRect("Content", viewport, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(948f, 0f));
            _content.pivot = new Vector2(0.5f, 1f);
            var layout = _content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 10, 10);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = _content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = _content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;

            _root.SetActive(false);
        }

        private void Rebuild()
        {
            if (_titleText != null) _titleText.text = Loc.Get("backlog_title");
            if (_hintText != null) _hintText.text = Loc.Get("backlog_hint");
            if (_closeBtnText != null) _closeBtnText.text = Loc.Get("backlog_close");

            for (int i = _content.childCount - 1; i >= 0; i--)
                Destroy(_content.GetChild(i).gameObject);

            if (Entries.Count == 0)
            {
                var empty = MakeText("Empty", _content, Loc.Get("backlog_empty"), 20,
                    new Color(0.75f, 0.78f, 0.85f), TextAnchor.MiddleCenter);
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
                return;
            }

            foreach (var e in Entries)
            {
                bool hasVoice = AudioDirector.Instance != null && AudioDirector.Instance.HasVoice(e.VoiceKey);
                string label = (hasVoice ? "♪ " : "") +
                               (string.IsNullOrEmpty(e.Speaker) ? "" : e.Speaker + "：") + e.Body;
                var btn = MakeButton("Row", _content, label, 20,
                    new Color(1f, 1f, 1f, 0.05f), new Color(0.94f, 0.92f, 0.86f));
                var text = btn.GetComponentInChildren<Text>();
                text.alignment = TextAnchor.MiddleLeft;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                var le = btn.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = EstimateRowHeight(label);
                string key = e.VoiceKey;
                btn.onClick.AddListener(() =>
                {
                    if (!string.IsNullOrEmpty(key)) AudioDirector.Instance?.PlayVoice(key);
                });
            }
            // Start scrolled to the latest line.
            var scroll = _content.parent.GetComponent<ScrollRect>();
            Canvas.ForceUpdateCanvases();
            if (scroll != null) scroll.verticalNormalizedPosition = 0f;
        }

        private static float EstimateRowHeight(string label)
        {
            int lines = Mathf.Max(1, Mathf.CeilToInt(label.Length / 38f));
            return 34f + lines * 26f;
        }

        private RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private Text MakeText(string name, Transform parent, string content, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(400f, 40f);
            var t = go.AddComponent<Text>();
            t.font = ResolveFont();
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.text = content;
            t.raycastTarget = false;
            return t;
        }

        private Button MakeButton(string name, Transform parent, string label, int fontSize, Color bg, Color fg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.14f);
            colors.pressedColor = new Color(0.93f, 0.82f, 0.55f, 0.35f);
            btn.colors = colors;
            var t = MakeText("Label", go.transform, label, fontSize, fg, TextAnchor.MiddleCenter);
            var trt = t.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16f, 6f);
            trt.offsetMax = new Vector2(-16f, -6f);
            return btn;
        }
    }
}
