using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RPG.UI
{
    /// Podpowiedź po najechaniu na element interfejsu (przyciski, karty). Tekst stały albo liczony na bieżąco.
    public class HoverTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private string title;
        [SerializeField, TextArea] private string body;

        public Func<string> TitleProvider;
        public Func<string> BodyProvider;

        public void Set(string newTitle, string newBody)
        {
            title = newTitle;
            body = newBody;
            TitleProvider = null;
            BodyProvider = null;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            string t = TitleProvider != null ? TitleProvider() : title;
            string b = BodyProvider != null ? BodyProvider() : body;
            if (string.IsNullOrEmpty(t) && string.IsNullOrEmpty(b)) return;
            TooltipPanel.Show(this, t, b);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            TooltipPanel.Hide(this);
        }

        private void OnDisable()
        {
            TooltipPanel.Hide(this);
        }
    }
}
