using System;
using System.Collections;
using UnityEngine;

namespace RPG.Prototype
{
    /// Efekty wizualne postaci: błysk po trafieniu, wypad przy ataku, śmierć (zanik), oddech i kierunek dla
    /// postaci bez animatora (np. wilków). Działa na sprite ciała (Unit.Body).
    public class UnitVisuals : MonoBehaviour
    {
        private SpriteRenderer _sprite;
        private Color _baseColor;
        private Color _flashColor = Color.white;
        private float _flash;
        private float _alpha = 1f;
        private bool _breathe;
        private float _phase;
        private Vector3 _baseScale;
        private Vector3 _lastPos;

        private void Start()
        {
            _sprite = Unit.FindBody(transform);
            if (_sprite == null) _sprite = GetComponentInChildren<SpriteRenderer>();
            _baseColor = _sprite != null ? _sprite.color : Color.white;
            // Malowane postacie (PawnAnimator bez Animatora) mają własny chód i oddech
            _breathe = _sprite != null && _sprite.GetComponent<Animator>() == null && _sprite.GetComponent<PawnAnimator>() == null;
            _phase = UnityEngine.Random.value * 10f;
            _baseScale = _sprite != null ? _sprite.transform.localScale : Vector3.one;
            _lastPos = transform.position;
        }

        public void Flash(Color color, float strength = 1f)
        {
            _flashColor = color;
            _flash = Mathf.Clamp01(strength);
        }

        /// Wypad w stronę celu; w najdalszym punkcie wywołuje `onImpact`.
        public IEnumerator Lunge(Vector3 target, Action onImpact, float distance = 0.35f, float time = 0.11f)
        {
            Vector3 start = transform.position;
            Vector3 dir = target - start;
            dir.z = 0f;
            Vector3 peak = start + (dir.sqrMagnitude > 0.0001f ? dir.normalized * distance : Vector3.zero);

            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(start, peak, t / time);
                yield return null;
            }
            transform.position = peak;
            onImpact?.Invoke();

            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(peak, start, t / time);
                yield return null;
            }
            transform.position = start;
        }

        public void Die()
        {
            StopAllCoroutines();
            StartCoroutine(FadeTo(0.35f, 0.6f));
        }

        public void Revive()
        {
            StopAllCoroutines();
            _alpha = 1f;
        }

        public IEnumerator FadeOut(float time)
        {
            yield return FadeTo(0f, time);
        }

        private IEnumerator FadeTo(float alpha, float time)
        {
            float from = _alpha;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                _alpha = Mathf.Lerp(from, alpha, t / time);
                yield return null;
            }
            _alpha = alpha;
        }

        private void LateUpdate()
        {
            if (_sprite == null) return;

            Color c = Color.Lerp(_baseColor, _flashColor, _flash);
            c.a = _baseColor.a * _alpha;
            _sprite.color = c;
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 4f);

            if (!_breathe) return;

            // Postacie bez animatora: lekki oddech i obrót w stronę ruchu
            float breath = _alpha >= 0.99f ? Mathf.Sin(Time.time * 3f + _phase) * 0.03f : 0f;
            _sprite.transform.localScale = new Vector3(_baseScale.x, _baseScale.y * (1f + breath), _baseScale.z);

            float dx = transform.position.x - _lastPos.x;
            if (Mathf.Abs(dx) > 0.001f) _sprite.flipX = dx > 0f;
            _lastPos = transform.position;
        }
    }
}
