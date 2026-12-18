using UnityEngine;
using RPG.Dialogue;

namespace RPG.UI
{
    /// Chowa HUD eksploracji (portrety, hotbar, minimapę, przyciski) na czas rozmowy, jak w BG3.
    [RequireComponent(typeof(CanvasGroup))]
    public class HudFader : MonoBehaviour
    {
        private CanvasGroup _group;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
        }

        private void Update()
        {
            bool hidden = DialogueManager.IsOpen;
            float target = hidden ? 0f : 1f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, target, Time.unscaledDeltaTime * 5f);
            _group.interactable = !hidden;
            _group.blocksRaycasts = !hidden;
        }
    }
}
