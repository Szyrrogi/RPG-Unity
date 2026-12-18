using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RPG.Prototype;

namespace RPG.Gameplay
{
    /// Efekty: unoszące się napisy (obrażenia, łup), banery na środku ekranu, znacznik kliknięcia i pociski.
    public class Fx : MonoBehaviour
    {
        [SerializeField] private RectTransform popupLayer;
        [SerializeField] private Text bannerText;

        private class PopupItem
        {
            public RectTransform Rect;
            public Text Text;
            public Outline Outline;
            public Vector3 World;
            public float Age;
            public float Life;
            public float Scale;
            public float Rise = 0.9f;
        }

        private class MarkerItem
        {
            public SpriteRenderer Renderer;
            public float Age;
        }

        private static Fx _instance;

        private readonly List<PopupItem> _popups = new List<PopupItem>();
        private readonly List<MarkerItem> _markers = new List<MarkerItem>();
        private Font _font;
        private Sprite _markerSprite;
        private float _bannerAge;
        private float _bannerLife;
        private Color _bannerColor;

        private void Awake()
        {
            _instance = this;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bannerText.text = "";
            bannerText.color = new Color(1f, 1f, 1f, 0f);
        }

        /// Napis unoszący się nad punktem w świecie.
        public static void Popup(Vector3 world, string text, Color color, float size = 1f)
        {
            if (_instance == null) return;
            _instance.SpawnPopup(world, text, color, size);
        }

        /// Kwestia wypowiedziana przez postać: mniejsza, zawijana, wisi nad głową kilka sekund.
        public static void Speech(Vector3 world, string text, Color color)
        {
            if (_instance == null) return;
            _instance.SpawnPopup(world, text, color, 0.62f);
            PopupItem p = _instance._popups[_instance._popups.Count - 1];
            p.Life = Mathf.Clamp(1.5f + text.Length * 0.06f, 3f, 6f);
            p.Rise = 0.2f;
            p.World = world;
            p.Text.horizontalOverflow = HorizontalWrapMode.Wrap;
            p.Rect.sizeDelta = new Vector2(360f, 80f);
        }

        public static void Banner(string text, Color color, float seconds = 1.6f)
        {
            if (_instance == null) return;
            _instance.bannerText.text = text;
            _instance._bannerColor = color;
            _instance._bannerAge = 0f;
            _instance._bannerLife = seconds;
        }

        /// Pulsujący romb w miejscu kliknięcia.
        public static void Marker(Vector3 world, Color color)
        {
            if (_instance == null) return;
            if (_instance._markerSprite == null)
            {
                _instance._markerSprite = ProceduralSprites.Diamond(new Color(1f, 1f, 1f, 0.15f), Color.white);
            }

            var go = new GameObject("ZnacznikRuchu");
            go.transform.position = world;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _instance._markerSprite;
            sr.color = color;
            sr.sortingOrder = -8500;
            _instance._markers.Add(new MarkerItem { Renderer = sr });
        }

        /// Pocisk lecący od `from` do `to` (yield return w korutynie walki).
        public static IEnumerator Projectile(Vector3 from, Vector3 to, Color color, float duration)
        {
            var go = new GameObject("Pocisk");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.Orb(color);
            sr.sortingOrder = 5000;
            go.transform.localScale = Vector3.one * 1.4f;

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                Vector3 pos = Vector3.Lerp(from, to, k);
                pos.y += Mathf.Sin(k * Mathf.PI) * 0.4f;
                go.transform.position = pos;
                yield return null;
            }
            Destroy(go);
        }

        private void SpawnPopup(Vector3 world, string text, Color color, float size)
        {
            var go = new GameObject("Napis", typeof(RectTransform));
            go.transform.SetParent(popupLayer, false);
            var label = go.AddComponent<Text>();
            label.font = _font;
            label.text = text;
            label.fontSize = Mathf.RoundToInt(30 * size);
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(400f, 60f);

            // Lekki rozrzut, żeby kilka napisów naraz się nie nakładało
            Vector3 jitter = new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0f, 0.1f), 0f);
            _popups.Add(new PopupItem { Rect = rect, Text = label, Outline = outline, World = world + jitter, Life = 1.3f, Scale = size });
        }

        private void Update()
        {
            Camera cam = Camera.main;
            float dt = Time.unscaledDeltaTime;

            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                PopupItem p = _popups[i];
                p.Age += dt;
                if (p.Age >= p.Life || cam == null)
                {
                    Destroy(p.Rect.gameObject);
                    _popups.RemoveAt(i);
                    continue;
                }

                float k = p.Age / p.Life;
                Vector3 world = p.World + Vector3.up * (p.Rise * (1f - (1f - k) * (1f - k)));
                Vector3 screen = cam.WorldToScreenPoint(world);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(popupLayer, screen, null, out Vector2 local))
                {
                    p.Rect.anchoredPosition = local;
                }

                float pop = p.Age < 0.12f ? Mathf.Lerp(1.6f, 1f, p.Age / 0.12f) : 1f;
                p.Rect.localScale = Vector3.one * pop;
                float alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                Color c = p.Text.color;
                c.a = alpha;
                p.Text.color = c;
                Color oc = p.Outline.effectColor;
                oc.a = 0.85f * alpha;
                p.Outline.effectColor = oc;
            }

            for (int i = _markers.Count - 1; i >= 0; i--)
            {
                MarkerItem m = _markers[i];
                m.Age += dt;
                if (m.Renderer == null || m.Age > 0.6f)
                {
                    if (m.Renderer != null) Destroy(m.Renderer.gameObject);
                    _markers.RemoveAt(i);
                    continue;
                }
                float k = m.Age / 0.6f;
                m.Renderer.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.25f, k);
                Color c = m.Renderer.color;
                c.a = 1f - k;
                m.Renderer.color = c;
            }

            if (_bannerLife > 0f)
            {
                _bannerAge += dt;
                float a;
                if (_bannerAge < 0.2f) a = _bannerAge / 0.2f;
                else if (_bannerAge > _bannerLife - 0.4f) a = Mathf.Clamp01((_bannerLife - _bannerAge) / 0.4f);
                else a = 1f;

                Color bc = _bannerColor;
                bc.a = a;
                bannerText.color = bc;
                float s = _bannerAge < 0.2f ? Mathf.Lerp(1.25f, 1f, _bannerAge / 0.2f) : 1f;
                bannerText.rectTransform.localScale = Vector3.one * s;

                if (_bannerAge >= _bannerLife)
                {
                    _bannerLife = 0f;
                    bannerText.color = new Color(1f, 1f, 1f, 0f);
                }
            }
        }
    }
}
