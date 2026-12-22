using System;
using UnityEngine;

namespace Luo2.Core
{
    /// <summary>
    /// Decoupled event bridge from Luo2.Gameplay -> Luo2.UI (keeps asmdef graph strictly acyclic!).
    /// </summary>
    public static class GameplayUiEvents
    {
        public static event Action<Vector3, string, Color, int, float> OnFloatingText;
        public static event Action<HeroId?, string, string, float, bool, string> OnShowDialogue;
        public static event Action<string, string, string> OnShowBossIntro;
        public static event Action<bool, string, string> OnSetTutorialCard;
        public static event Action OnTriggerParryFreeze;
        public static event Action<float, float, Action> OnScreenFadeTransition;
        public static event Action OnDialogueDismissed;
        public static event Action OnClearDialogue;
        public static event Action<string, Action> OnPlayStoryCutscene;

        public static void EmitFloatingText(Vector3 worldPos, string label, Color color, int fontSize = 26, float duration = 0.65f)
            => OnFloatingText?.Invoke(worldPos, label, color, fontSize, duration);

        public static void EmitDialogue(HeroId? speakerHero, string speakerName, string body, float autoSeconds = 3.8f, bool isMandatory = false, string voiceKey = null)
            => OnShowDialogue?.Invoke(speakerHero, speakerName, body, autoSeconds, isMandatory, voiceKey);

        public static void EmitBossIntro(string bossTitle, string subtitle, string tauntLine)
            => OnShowBossIntro?.Invoke(bossTitle, subtitle, tauntLine);

        public static void EmitTutorialCard(bool visible, string title, string body)
            => OnSetTutorialCard?.Invoke(visible, title, body);

        public static void EmitParryFreeze()
            => OnTriggerParryFreeze?.Invoke();

        public static void EmitScreenFadeTransition(float fadeOutSec, float fadeInSec, Action onMidpoint)
            => OnScreenFadeTransition?.Invoke(fadeOutSec, fadeInSec, onMidpoint);

        public static void EmitDialogueDismissed()
            => OnDialogueDismissed?.Invoke();

        public static void EmitClearDialogue()
            => OnClearDialogue?.Invoke();

        public static void EmitPlayStoryCutscene(string sceneId, Action onComplete)
            => OnPlayStoryCutscene?.Invoke(sceneId, onComplete);
    }
}
