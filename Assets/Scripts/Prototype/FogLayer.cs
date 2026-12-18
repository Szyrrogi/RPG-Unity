using UnityEngine;

namespace RPG.Prototype
{
    /// Warstwa mgły: powtarzalny sprite (tryb Tiled) dryfujący po świecie. Wzór jest przypięty do świata i przesuwa się
    /// z wiatrem, a sam obiekt przeskakuje o całe kafle za kamerą, więc mgła nigdy się nie kończy.
    /// Sprite jest oświetlany (Sprite-Lit), więc przy latarniach mgła jaśnieje.
    [RequireComponent(typeof(SpriteRenderer))]
    public class FogLayer : MonoBehaviour
    {
        [SerializeField] private Vector2 drift = new Vector2(0.25f, 0.06f);
        /// Rozmiar jednego kafla wzoru w jednostkach świata.
        [SerializeField] private float tile = 8f;
        /// Wolne „oddychanie” gęstości mgły (ułamek przezroczystości).
        [SerializeField] private float pulse = 0.2f;

        private SpriteRenderer _sr;
        private Color _base;
        private Camera _cam;
        private float _phase;

        private void Start()
        {
            _sr = GetComponent<SpriteRenderer>();
            _base = _sr.color;
            _phase = Random.value * 10f;
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Vector2 origin = drift * Time.time;
            Vector2 cam = _cam.transform.position;
            Vector2 rel = cam - origin;
            Vector2 snapped = origin + new Vector2(Mathf.Floor(rel.x / tile) * tile, Mathf.Floor(rel.y / tile) * tile);
            transform.position = new Vector3(snapped.x, snapped.y, 0f);

            float a = _base.a * (1f + Mathf.Sin(Time.time * 0.25f + _phase) * pulse);
            _sr.color = new Color(_base.r, _base.g, _base.b, a);
        }
    }
}
