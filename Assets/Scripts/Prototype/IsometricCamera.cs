using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace RPG.Prototype
{
    /// Kamera ortograficzna: podąża za celem, kółko = zoom, strzałki / środkowy przycisk = przesuwanie,
    /// F = powrót do drużyny. Drgania przy trafieniach i zbliżenie na rozmówcę w dialogu (jak w BG3).
    [RequireComponent(typeof(Camera))]
    public class IsometricCamera : MonoBehaviour
    {
        [SerializeField] private float minSize = 3f;
        [SerializeField] private float maxSize = 9f;
        [SerializeField] private float followSpeed = 6f;
        [SerializeField] private float panSpeed = 7f;

        public static IsometricCamera Instance { get; private set; }

        private Camera _cam;
        private Transform _target;
        private bool _snapped;
        private Vector3 _pan;
        private Vector3 _shakeLast;
        private float _shakeTime;
        private float _shakeDuration;
        private float _shakeStrength;

        /// Rozmiar wybrany przez gracza (kółko myszy).
        private float _userSize;

        /// Zbliżenie na rozmowę (null = brak).
        private Transform _focus;
        private float _focusSize;

        public Transform Target => _target;

        public void SetTarget(Transform target)
        {
            _target = target;
            _pan = Vector3.zero;
        }

        /// Zbliża kamerę na punkt między celem a rozmówcą (dialog).
        public void Focus(Transform focus, float size)
        {
            _focus = focus;
            _focusSize = size;
        }

        public void Release()
        {
            _focus = null;
        }

        public static void Shake(float strength, float duration)
        {
            if (Instance == null) return;
            float current = Instance._shakeStrength * (Instance._shakeTime / Mathf.Max(0.01f, Instance._shakeDuration));
            Instance._shakeStrength = Mathf.Max(current, strength);
            Instance._shakeDuration = duration;
            Instance._shakeTime = duration;
        }

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            _userSize = _cam.orthographicSize;
        }

        private void Start()
        {
            if (_target == null)
            {
                PartyMember leader = PartyMember.Controlled;
                if (leader != null) _target = leader.transform;
            }
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            bool focused = _focus != null;
            if (!focused) HandleInput();

            Vector3 anchor = focused ? Vector3.Lerp(_target.position, _focus.position, 0.5f) : _target.position;
            Vector3 desired = new Vector3(anchor.x, anchor.y + 0.4f, transform.position.z) + (focused ? Vector3.zero : _pan);
            Vector3 current = transform.position - _shakeLast;
            float k = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
            Vector3 position = _snapped ? Vector3.Lerp(current, desired, k) : desired;
            _snapped = true;

            float targetSize = focused ? _focusSize : _userSize;
            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetSize, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));

            Vector3 shake = Vector3.zero;
            if (_shakeTime > 0f)
            {
                _shakeTime -= Time.unscaledDeltaTime;
                float fade = Mathf.Clamp01(_shakeTime / Mathf.Max(0.01f, _shakeDuration));
                Vector2 r = Random.insideUnitCircle * _shakeStrength * fade;
                shake = new Vector3(r.x, r.y, 0f);
            }

            _shakeLast = shake;
            transform.position = position + shake;
        }

        private void HandleInput()
        {
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (Mouse.current != null)
            {
                float scroll = Mouse.current.scroll.ReadValue().y;
                if (!overUi && Mathf.Abs(scroll) > 0.01f)
                {
                    _userSize = Mathf.Clamp(_userSize - Mathf.Sign(scroll) * 0.5f, minSize, maxSize);
                }

                if (Mouse.current.middleButton.isPressed)
                {
                    Vector2 delta = Mouse.current.delta.ReadValue();
                    float unitsPerPixel = _cam.orthographicSize * 2f / Mathf.Max(1, Screen.height);
                    _pan -= new Vector3(delta.x, delta.y, 0f) * unitsPerPixel;
                }
            }

            if (Keyboard.current != null)
            {
                Vector3 dir = Vector3.zero;
                if (Keyboard.current.leftArrowKey.isPressed) dir.x -= 1f;
                if (Keyboard.current.rightArrowKey.isPressed) dir.x += 1f;
                if (Keyboard.current.upArrowKey.isPressed) dir.y += 1f;
                if (Keyboard.current.downArrowKey.isPressed) dir.y -= 1f;
                _pan += dir * panSpeed * (_cam.orthographicSize / 5f) * Time.unscaledDeltaTime;

                if (Keyboard.current.fKey.wasPressedThisFrame) _pan = Vector3.zero;
            }
        }
    }
}
