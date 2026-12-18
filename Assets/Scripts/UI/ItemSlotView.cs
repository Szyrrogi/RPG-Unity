using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using RPG.Prototype;
using RPG.Rules;

namespace RPG.UI
{
    /// Slot przedmiotu (plecak, lalka postaci, łup): ikona, ramka w kolorze rzadkości, licznik, podpowiedź.
    /// Gdy `Draggable`, przedmiot można przeciągnąć (przytrzymać i przesunąć) na inny slot albo na portret postaci;
    /// o skutku decyduje właściciel slotu źródłowego (DroppedOnSlot / DroppedOnUnit).
    public class ItemSlotView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private Image rarityFrame;
        [SerializeField] private Image hoverFrame;
        [SerializeField] private Text countText;
        /// Opcjonalna cena pod slotem (tylko w oknie handlu).
        [SerializeField] private Text priceText;

        /// Kliknięcie (lewy / prawy przycisk).
        public Action<PointerEventData.InputButton> Clicked;

        public ItemDef Item { get; private set; }

        /// Czy z tego slotu można przeciągać (ustawia właściciel, np. okno ekwipunku).
        public bool Draggable;

        /// Wywoływane na slocie źródłowym, gdy jego przedmiot upuszczono na inny slot (argument: slot docelowy).
        public Action<ItemSlotView> DroppedOnSlot;

        /// Wywoływane na slocie źródłowym, gdy jego przedmiot upuszczono na portret postaci.
        public Action<Unit> DroppedOnUnit;

        private bool _dragging;

        private string _tipTitle;
        private string _tipBody;
        private Color _tipColor;
        private bool _hover;

        private void Awake()
        {
            hoverFrame.enabled = false;
        }

        public void SetItem(ItemDef def, int count, UnitStats owner)
        {
            Item = def;
            if (def == null)
            {
                SetEmpty(null, "");
                return;
            }

            icon.enabled = true;
            icon.sprite = UiArt.Icon(def.Icon);
            icon.color = Color.white;
            rarityFrame.color = UiColors.Rarity(def.Rarity);
            countText.text = count > 1 ? count.ToString() : "";
            SetTip(ItemInfo.Title(def), ItemInfo.Body(def, owner), UiColors.Rarity(def.Rarity));
        }

        /// Pusty slot z przygaszoną ikoną rodzaju (np. hełm) i nazwą slotu w podpowiedzi.
        public void SetEmpty(string placeholderIcon, string slotName)
        {
            Item = null;
            icon.enabled = !string.IsNullOrEmpty(placeholderIcon);
            if (icon.enabled)
            {
                icon.sprite = UiArt.Icon(placeholderIcon);
                icon.color = new Color(1f, 1f, 1f, 0.16f);
            }
            rarityFrame.color = new Color(0.3f, 0.26f, 0.2f, 1f);
            countText.text = "";
            SetTip(string.IsNullOrEmpty(slotName) ? null : slotName, string.IsNullOrEmpty(slotName) ? null : "<color=#a09a8c>Pusty slot</color>", UiColors.GoldDim);
        }

        /// Dowolna zawartość (np. złoto w skrzyni).
        public void SetCustom(Sprite sprite, string count, string title, string body, Color accent)
        {
            Item = null;
            icon.enabled = sprite != null;
            icon.sprite = sprite;
            icon.color = Color.white;
            rarityFrame.color = accent;
            countText.text = count ?? "";
            SetTip(title, body, accent);
        }

        public void SetPrice(string text)
        {
            if (priceText != null) priceText.text = text ?? "";
        }

        private void SetTip(string title, string body, Color color)
        {
            _tipTitle = title;
            _tipBody = body;
            _tipColor = color;
            if (_hover) ShowTip();
        }

        private void ShowTip()
        {
            if (string.IsNullOrEmpty(_tipTitle) && string.IsNullOrEmpty(_tipBody)) TooltipPanel.Hide(this);
            else TooltipPanel.Show(this, _tipTitle, _tipBody, _tipColor);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Clicked?.Invoke(eventData.button);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hover = true;
            hoverFrame.enabled = true;
            if (DragGhost.Source == null) ShowTip();
        }

        // ------------------------------------------------------------------ przeciąganie

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!Draggable || Item == null || eventData.button != PointerEventData.InputButton.Left)
            {
                eventData.pointerDrag = null;
                return;
            }

            _dragging = true;
            TooltipPanel.Hide(this);
            icon.color = new Color(1f, 1f, 1f, 0.3f);
            DragGhost.Begin(this, icon.sprite, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_dragging) DragGhost.Move(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            _dragging = false;
            DragGhost.End();
            if (Item != null) icon.color = Color.white;
        }

        public void OnDrop(PointerEventData eventData)
        {
            ItemSlotView source = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<ItemSlotView>() : null;
            if (source == null || source == this || !source._dragging) return;
            source.DroppedOnSlot?.Invoke(this);
        }

        /// Wywoływane przez portret postaci, na który upuszczono przedmiot.
        public void DropOnUnit(Unit unit)
        {
            if (_dragging && unit != null) DroppedOnUnit?.Invoke(unit);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
            hoverFrame.enabled = false;
            TooltipPanel.Hide(this);
        }

        private void OnDisable()
        {
            if (_dragging)
            {
                _dragging = false;
                DragGhost.End();
            }
            _hover = false;
            if (hoverFrame != null) hoverFrame.enabled = false;
            TooltipPanel.Hide(this);
        }
    }
}
