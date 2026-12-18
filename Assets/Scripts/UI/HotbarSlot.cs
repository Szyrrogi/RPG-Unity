using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RPG.Gameplay;

namespace RPG.UI
{
    /// Slot hotbara (akcja, zdolność, przedmiot): ikona, numer klawisza, licznik, przyciemnienie gdy niedostępny,
    /// złota ramka gdy wybrany (tryb celowania).
    public class HotbarSlot : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image icon;
        [SerializeField] private Text keyText;
        [SerializeField] private Text countText;
        [SerializeField] private Image disabledOverlay;
        [SerializeField] private Image selectedFrame;
        [SerializeField] private Image hoverFrame;

        public Action Clicked;
        public bool Interactable { get; private set; }

        private string _title;
        private string _body;
        private bool _hover;

        private void Awake()
        {
            hoverFrame.enabled = false;
        }

        public void Set(Sprite sprite, string key, string count, string title, string body, bool interactable, bool selected)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            keyText.text = key ?? "";
            countText.text = count ?? "";
            disabledOverlay.enabled = !interactable;
            selectedFrame.enabled = selected;
            Interactable = interactable;
            _title = title;
            _body = body;
            if (_hover) TooltipPanel.Show(this, _title, _body);
        }

        public void Press()
        {
            if (Interactable)
            {
                Clicked?.Invoke();
            }
            else
            {
                Sfx.Play(SfxId.Error, 0.35f);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Press();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hover = true;
            hoverFrame.enabled = true;
            TooltipPanel.Show(this, _title, _body);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
            hoverFrame.enabled = false;
            TooltipPanel.Hide(this);
        }

        private void OnDisable()
        {
            _hover = false;
            if (hoverFrame != null) hoverFrame.enabled = false;
            TooltipPanel.Hide(this);
        }
    }
}
