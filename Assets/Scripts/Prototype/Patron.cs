using UnityEngine;
using RPG.Gameplay;

namespace RPG.Prototype
{
    /// Gość karczmy albo mieszkaniec: co jakiś czas sam rzuca zdanie nad głową,
    /// a po kliknięciu odpowiada jednym z przygotowanych zdań (bez okna dialogu).
    public class Patron : WorldInteractable
    {
        [SerializeField] private string displayName = "Gość";
        [SerializeField] private string actionText = "Kliknij, aby zagadać";
        [SerializeField] private string[] lines = new string[0];
        [SerializeField] private float minDelay = 10f;
        [SerializeField] private float maxDelay = 28f;

        private static readonly Color LineColor = new Color(0.95f, 0.9f, 0.78f, 1f);
        private float _next;
        private int _last = -1;

        public override string Title => displayName;

        public override string HoverText => $"<b>{displayName}</b>\n<color=#c8c8c8>{actionText}</color>";

        public override int InteractRange => 2;

        protected override void Start()
        {
            base.Start();
            _next = Time.time + Random.Range(2f, maxDelay);
        }

        private void Update()
        {
            if (lines.Length == 0 || Time.time < _next) return;
            _next = Time.time + Random.Range(minDelay, maxDelay);

            // Tylko gdy widać gościa na ekranie, żeby nie zasypywać ekranu napisami z daleka
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 v = cam.WorldToViewportPoint(transform.position);
            if (v.x < 0.05f || v.x > 0.95f || v.y < 0.1f || v.y > 0.9f) return;
            Say(false);
        }

        public override void Interact(PartyMember leader)
        {
            Say(true);
        }

        private void Say(bool toLog)
        {
            if (lines.Length == 0) return;
            int index = Random.Range(0, lines.Length);
            if (lines.Length > 1 && index == _last) index = (index + 1) % lines.Length;
            _last = index;

            Fx.Speech(transform.position + Vector3.up * 1.05f, lines[index], LineColor);
            if (toLog) RPG.UI.GameLog.Add($"<color=#e6d6a8>{displayName}:</color> {lines[index]}");
        }
    }
}
