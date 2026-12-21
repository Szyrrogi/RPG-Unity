using System.Collections;
using UnityEngine;

namespace RPG.Prototype
{
    /// Animacja postaci. Dwa tryby:
    /// - z Animatorem (elf z paczki): kierunek i chód przez parametry x, y, Walk; wyzwalacze Slash, Damage, Dead;
    /// - malowana postać (bohaterowie w stylu komiksu): rysunki postoju (przód i tył) oraz opcjonalne klatki chodu
    ///   (walkFront/walkBack); gdy brak klatek chodu, ruch zastępuje kołysanie w kodzie. Dodatkowo: oddech,
    ///   odwrócenie w stronę ruchu, wychylenie przy ciosie, odrzut po trafieniu, upadek.
    public class PawnAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite front;
        [SerializeField] private Sprite back;
        [SerializeField] private Sprite[] walkFront;
        [SerializeField] private Sprite[] walkBack;
        /// Tempo odtwarzania klatek chodu (klatki/s).
        [SerializeField] private float walkFps = 8f;
        /// Wysokość kroku (jednostki świata) i tempo kroków (rad/s).
        [SerializeField] private float stepHeight = 0.05f;
        [SerializeField] private float stepSpeed = 12f;
        [SerializeField] private float stepTilt = 3.5f;

        private Animator _anim;
        private SpriteRenderer _sprite;
        private Vector3 _last;
        private bool _dead;
        private bool _facingBack;
        private bool _flip;
        private float _walk;       // 0..1, płynne przejście chód/postój
        private float _stepPhase;
        private float _walkFrameTime;
        private float _breathPhase;
        private float _lean;       // dodatkowe wychylenie (cios, trafienie), stopnie
        private float _fall;       // 0..1 upadek
        private Vector3 _basePos;
        private Coroutine _action;

        /// Rysunek do portretu (zawsze przód).
        public Sprite PortraitSprite => front;
        public bool IsPainted => _anim == null && front != null;

        private void Awake()
        {
            _anim = GetComponent<Animator>();
            _sprite = GetComponent<SpriteRenderer>();
            _last = transform.position;
            _basePos = transform.localPosition;
            _breathPhase = Random.value * 10f;
            if (IsPainted)
            {
                _sprite.sprite = front;
                _flip = _sprite.flipX;
            }
        }

        private void LateUpdate()
        {
            Vector3 delta = transform.position - _last;
            _last = transform.position;
            bool moving = delta.sqrMagnitude > 1e-6f && !_dead;

            if (_anim != null)
            {
                AnimatorUpdate(delta, moving);
                return;
            }
            if (!IsPainted) return;

            if (moving)
            {
                // Na ekranie „w górę” = od kamery: widać plecy. Lewo/prawo: odbicie rysunku.
                if (Mathf.Abs(delta.y) > 1e-4f) _facingBack = delta.y > 0f;
                if (Mathf.Abs(delta.x) > 1e-4f) _flip = delta.x < 0f;
            }

            float dt = Time.deltaTime;
            _walk = Mathf.MoveTowards(_walk, moving ? 1f : 0f, dt * 6f);
            if (_walk > 0f) _stepPhase += dt * stepSpeed;
            else _stepPhase = 0f;
            _breathPhase += dt * 2.2f;

            Sprite idleSprite = _facingBack ? back : front;
            Sprite[] walkFrames = _facingBack ? walkBack : walkFront;
            bool hasWalkFrames = walkFrames != null && walkFrames.Length > 0;
            if (_walk > 0.05f && hasWalkFrames)
            {
                _walkFrameTime += dt * Mathf.Max(1f, walkFps);
                int idx = Mathf.FloorToInt(_walkFrameTime) % walkFrames.Length;
                _sprite.sprite = walkFrames[idx] != null ? walkFrames[idx] : idleSprite;
            }
            else
            {
                _walkFrameTime = 0f;
                _sprite.sprite = idleSprite;
            }
            _sprite.flipX = _flip;

            float bobScale = hasWalkFrames ? 0.25f : 1f;
            float bob = Mathf.Abs(Mathf.Sin(_stepPhase)) * stepHeight * bobScale * _walk;
            float tilt = hasWalkFrames ? 0f : Mathf.Sin(_stepPhase) * stepTilt * _walk;
            float breath = Mathf.Sin(_breathPhase) * 0.012f * (1f - _walk) * (1f - _fall);

            float lean = _lean * (_flip ? -1f : 1f);
            float fallAngle = _fall * 82f * (_flip ? 1f : -1f);
            transform.localRotation = Quaternion.Euler(0f, 0f, tilt + lean + fallAngle);
            transform.localPosition = _basePos + new Vector3(0f, bob - _fall * 0.05f, 0f);
            transform.localScale = new Vector3(1f - breath * 0.5f, 1f + breath, 1f);
        }

        private void AnimatorUpdate(Vector3 delta, bool moving)
        {
            if (_dead)
            {
                _anim.SetBool("Walk", false);
                return;
            }
            if (moving)
            {
                // Animacja ma cztery kierunki: wybieramy dominujący ruch
                float x = 0f;
                float y = 0f;
                if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)) x = Mathf.Sign(delta.x);
                else y = Mathf.Sign(delta.y);
                _anim.SetFloat("x", x);
                _anim.SetFloat("y", y);
            }
            _anim.SetBool("Walk", moving);
        }

        public void Trigger(string trigger)
        {
            if (trigger == "Dead") _dead = true;
            if (_anim != null)
            {
                _anim.SetTrigger(trigger);
                return;
            }
            if (!IsPainted) return;

            if (_action != null) StopCoroutine(_action);
            switch (trigger)
            {
                case "Slash": _action = StartCoroutine(LeanPulse(-14f, 0.08f, 0.22f)); break;
                case "Damage": _action = StartCoroutine(LeanPulse(9f, 0.05f, 0.25f)); break;
                case "Item": _action = StartCoroutine(LeanPulse(-5f, 0.1f, 0.2f)); break;
                case "Dead": _action = StartCoroutine(Fall()); break;
            }
        }

        /// Wraca do stanu początkowego (po śmierci).
        public void Revive()
        {
            _dead = false;
            if (_anim != null)
            {
                _anim.Rebind();
                _anim.Update(0f);
                return;
            }
            if (_action != null) StopCoroutine(_action);
            _fall = 0f;
            _lean = 0f;
        }

        private IEnumerator LeanPulse(float angle, float up, float down)
        {
            for (float t = 0f; t < up; t += Time.deltaTime)
            {
                _lean = Mathf.Lerp(0f, angle, t / up);
                yield return null;
            }
            for (float t = 0f; t < down; t += Time.deltaTime)
            {
                _lean = Mathf.Lerp(angle, 0f, t / down);
                yield return null;
            }
            _lean = 0f;
            _action = null;
        }

        private IEnumerator Fall()
        {
            _lean = 0f;
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                float k = t / 0.45f;
                _fall = k * k;
                yield return null;
            }
            _fall = 1f;
            _action = null;
        }
    }
}
