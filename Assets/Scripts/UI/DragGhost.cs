using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI
{
    /// Ikona przedmiotu przy kursorze podczas przeciągania (na kanwie bez raycastera, nad oknami).
    [RequireComponent(typeof(Image))]
    public class DragGhost : MonoBehaviour
    {
        private static DragGhost _instance;
        private Image _image;

        /// Slot, z którego teraz przeciągamy (null, gdy nic nie jest przeciągane).
        public static ItemSlotView Source { get; private set; }

        private void Awake()
        {
            _instance = this;
            _image = GetComponent<Image>();
            _image.raycastTarget = false;
            gameObject.SetActive(false);
        }

        public static void Begin(ItemSlotView source, Sprite sprite, Vector2 screenPosition)
        {
            Source = source;
            if (_instance == null) return;
            _instance._image.sprite = sprite;
            _instance.gameObject.SetActive(true);
            _instance.transform.SetAsLastSibling();
            Move(screenPosition);
        }

        public static void Move(Vector2 screenPosition)
        {
            if (_instance == null) return;
            _instance.transform.position = screenPosition;
        }

        public static void End()
        {
            Source = null;
            if (_instance != null) _instance.gameObject.SetActive(false);
        }
    }
}
