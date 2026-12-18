using UnityEngine;

namespace RPG.Prototype
{
    /// Biały kontur wokół sprite'a po najechaniu kursorem (jak w BG3): cztery kopie sprite'a przesunięte o piksel,
    /// rysowane tuż za oryginałem. Włącza go CursorController.
    public class HoverOutline : MonoBehaviour
    {
        private static readonly Vector2[] Offsets =
        {
            new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f)
        };

        private static Material _silhouette;

        private SpriteRenderer _source;
        private SpriteRenderer[] _copies;
        private bool _visible;

        /// Materiał rysujący tylko alfę tekstury w kolorze wierzchołka (biała sylwetka).
        private static Material Silhouette
        {
            get
            {
                if (_silhouette == null)
                {
                    Shader shader = Shader.Find("GUI/Text Shader");
                    if (shader != null) _silhouette = new Material(shader) { name = "KonturSylwetka" };
                }
                return _silhouette;
            }
        }

        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            EnsureCopies();
            if (_copies == null) return;
            foreach (SpriteRenderer copy in _copies) copy.enabled = visible;
            if (visible) Sync();
        }

        private void EnsureCopies()
        {
            if (_copies != null) return;
            _source = Unit.FindBody(transform);
            if (_source == null) _source = GetComponentInChildren<SpriteRenderer>();
            if (_source == null) return;

            _copies = new SpriteRenderer[Offsets.Length];
            for (int i = 0; i < Offsets.Length; i++)
            {
                var go = new GameObject("Kontur");
                go.transform.SetParent(_source.transform, false);
                go.AddComponent<NoDepthSort>();
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                if (Silhouette != null) sr.sharedMaterial = Silhouette;
                sr.color = new Color(1f, 1f, 1f, 0.9f);
                sr.enabled = false;
                _copies[i] = sr;
            }
        }

        private void LateUpdate()
        {
            if (_visible) Sync();
        }

        private void Sync()
        {
            if (_source == null || _copies == null) return;

            // Kopie są dziećmi sprite'a, więc przesunięcie o 1.5 piksela tekstury liczymy w jego układzie lokalnym
            float ppu = _source.sprite != null ? _source.sprite.pixelsPerUnit : 64f;
            float step = 1.5f / ppu;

            for (int i = 0; i < _copies.Length; i++)
            {
                SpriteRenderer copy = _copies[i];
                copy.sprite = _source.sprite;
                copy.flipX = _source.flipX;
                copy.sortingOrder = _source.sortingOrder - 1;
                copy.transform.localPosition = new Vector3(Offsets[i].x * step, Offsets[i].y * step, 0f);
                Color c = copy.color;
                c.a = 0.9f * _source.color.a;
                copy.color = c;
            }
        }
    }
}
