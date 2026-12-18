using UnityEngine;
using UnityEngine.UI;
using RPG.Prototype;

namespace RPG.UI
{
    /// Portret "na żywo": obraz w interfejsie kopiuje bieżącą klatkę animacji postaci.
    /// Tryb popiersia przybliża górę postaci (głowa i ramiona), jak portrety w BG3. Musi leżeć w masce.
    [RequireComponent(typeof(Image))]
    public class LivePortrait : MonoBehaviour
    {
        /// Wysokość klatki elfa (px). Klatki ataku są większe, ale postać ma w nich tę samą wielkość.
        private const float BaseFrame = 32f;

        [SerializeField] private bool bust = true;

        private Image _image;
        private RectTransform _rect;
        private Unit _unit;
        private SpriteRenderer _body;
        private PawnAnimator _painted;

        public Unit Target
        {
            get => _unit;
            set
            {
                _unit = value;
                _body = value != null ? value.Body : null;
                _painted = null;
            }
        }

        private void Awake()
        {
            _image = GetComponent<Image>();
            _rect = (RectTransform)transform;
            _image.preserveAspect = true;
            _image.raycastTarget = false;
        }

        private void LateUpdate()
        {
            if (_body == null && _unit != null) _body = _unit.Body;
            Sprite sprite = _body != null ? _body.sprite : null;
            if (_painted == null && _body != null) _painted = _body.GetComponent<PawnAnimator>();
            if (_painted != null && _painted.PortraitSprite != null) sprite = _painted.PortraitSprite;
            if (sprite == null)
            {
                if (_image.enabled) _image.enabled = false;
                return;
            }

            if (!_image.enabled) _image.enabled = true;
            _image.sprite = sprite;

            Color c = _body.color;
            c.a = 1f;
            if (_unit != null && _unit.Stats != null && !_unit.Stats.IsAlive) c = new Color(0.35f, 0.35f, 0.35f, 1f);
            _image.color = c;

            Frame(sprite);
        }

        private void Frame(Sprite sprite)
        {
            var parent = _rect.parent as RectTransform;
            if (parent == null) return;
            float f = Mathf.Min(parent.rect.width, parent.rect.height);
            float h = sprite.rect.height;
            bool character = h <= 48f && sprite.rect.width <= 48f;
            bool painted = h >= 120f;

            _rect.anchorMin = new Vector2(0.5f, 0.5f);
            _rect.anchorMax = new Vector2(0.5f, 0.5f);
            _rect.pivot = new Vector2(0.5f, 0.5f);

            if (painted)
            {
                // Malowana postać: popiersie = górne ~40% rysunku (kaptur, twarz, ramiona)
                float aspect = sprite.rect.width / h;
                float height = bust ? f * 2.5f : f * 1.05f;
                _rect.sizeDelta = new Vector2(height * aspect, height);
                _rect.anchoredPosition = bust ? new Vector2(0f, f * 0.5f - height * 0.5f + f * 0.02f) : Vector2.zero;
            }
            else if (character)
            {
                // Postać ma 32 px wysokości niezależnie od klatki; zoom liczony względem niej
                float zoom = bust ? 2.3f : 1.05f;
                float size = f * zoom * (h / BaseFrame);
                _rect.sizeDelta = new Vector2(size, size);
                // Góra postaci tuż pod górną krawędzią ramki (popiersie) albo cała postać na środku
                _rect.anchoredPosition = bust ? new Vector2(0f, f * 0.56f - f * zoom * 0.5f) : Vector2.zero;
            }
            else
            {
                float size = f * (bust ? 1.25f : 1f);
                _rect.sizeDelta = new Vector2(size, size);
                _rect.anchoredPosition = Vector2.zero;
            }

            Vector3 scale = _rect.localScale;
            float sx = _body.flipX && !painted ? -1f : 1f;
            if (!Mathf.Approximately(scale.x, sx)) _rect.localScale = new Vector3(sx, 1f, 1f);
        }
    }
}
