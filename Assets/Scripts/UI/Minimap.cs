using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RPG.Combat;
using RPG.Gameplay;
using RPG.Prototype;

namespace RPG.UI
{
    /// Okrągła minimapa w prawym górnym rogu (jak w BG3): mapa obrócona o 45° i spłaszczona jak rzut izometryczny,
    /// kropki drużyny, wrogów, NPC i skrzyń, nazwa miejsca i współrzędne, czerwone zabarwienie w walce, zoom.
    public class Minimap : MonoBehaviour
    {
        [SerializeField] private RectTransform frameRoot;
        [SerializeField] private RectTransform squash;
        [SerializeField] private RectTransform mapImage;
        [SerializeField] private RectTransform dotLayer;
        [SerializeField] private Image dotTemplate;
        [SerializeField] private Image combatTint;
        [SerializeField] private Text locationText;
        [SerializeField] private Text coordsText;
        [SerializeField] private Button zoomInButton;
        [SerializeField] private Button zoomOutButton;
        [SerializeField] private Button[] expandButtons;
        [SerializeField] private string locationName = "Las Księżycowy";
        [SerializeField] private int mapCells = 40;
        [SerializeField] private float cellSize = 10f;

        private struct Marker
        {
            public Transform Target;
            public Color Color;
            public float Size;
        }

        private readonly List<Marker> _markers = new List<Marker>();
        private readonly List<Image> _dots = new List<Image>();
        private float _zoom = 1f;
        private bool _expanded;
        private float _scanTimer;

        private void Awake()
        {
            dotTemplate.gameObject.SetActive(false);
            zoomInButton.onClick.AddListener(() => SetZoom(_zoom + 0.25f));
            zoomOutButton.onClick.AddListener(() => SetZoom(_zoom - 0.25f));
            foreach (Button b in expandButtons) b.onClick.AddListener(ToggleExpand);
            locationText.text = locationName;
            SetZoom(1f);
        }

        public void ToggleExpand()
        {
            _expanded = !_expanded;
            frameRoot.localScale = Vector3.one * (_expanded ? 1.7f : 1f);
            Sfx.Play(SfxId.Click, 0.4f);
        }

        private void SetZoom(float zoom)
        {
            _zoom = Mathf.Clamp(zoom, 0.5f, 2.5f);
            squash.localScale = new Vector3(_zoom, _zoom * 0.5f, 1f);
        }

        private void Update()
        {
            _scanTimer -= Time.unscaledDeltaTime;
            if (_scanTimer <= 0f)
            {
                _scanTimer = 0.5f;
                Scan();
            }

            PartyMember leader = Party.Leader;
            if (leader != null)
            {
                Vector2 local = ToMap(leader.transform.position);
                mapImage.localPosition = -(mapImage.localRotation * new Vector3(local.x, local.y, 0f));
                Vector2Int cell = leader.CurrentCell;
                coordsText.text = $"X: {cell.x}   Y: {cell.y}";
            }

            UpdateDots();

            bool combat = CombatManager.Instance != null && CombatManager.Instance.InCombat;
            Color tint = combatTint.color;
            tint.a = Mathf.MoveTowards(tint.a, combat ? 0.32f : 0f, Time.unscaledDeltaTime);
            combatTint.color = tint;
        }

        /// Pozycja w świecie → piksele mapy (środek mapy = 0,0). Siatka izometryczna: komórka 1 x 0.5 jednostki.
        private Vector2 ToMap(Vector3 world)
        {
            float a = world.x / 0.5f;   // x - y
            float b = world.y / 0.25f;  // x + y
            float fx = (a + b) * 0.5f;
            float fy = (b - a) * 0.5f;
            return new Vector2((fx - mapCells * 0.5f) * cellSize, (fy - mapCells * 0.5f) * cellSize);
        }

        private void Scan()
        {
            _markers.Clear();
            foreach (Unit unit in FindObjectsByType<Unit>(FindObjectsSortMode.None))
            {
                if (unit.Stats == null || !unit.Stats.IsAlive) continue;
                if (unit.IsEnemy)
                {
                    if (unit.Group != null && unit.Group.Resolved) continue;
                    _markers.Add(new Marker { Target = unit.transform, Color = UiColors.Enemy, Size = 9f });
                }
                else if (unit is PartyMember member && member.IsControlled)
                {
                    _markers.Add(new Marker { Target = unit.transform, Color = Color.white, Size = 12f });
                }
                else if (unit is PartyMember)
                {
                    _markers.Add(new Marker { Target = unit.transform, Color = UiColors.Party, Size = 9f });
                }
                else
                {
                    _markers.Add(new Marker { Target = unit.transform, Color = UiColors.Neutral, Size = 10f });
                }
            }

            foreach (Chest chest in FindObjectsByType<Chest>(FindObjectsSortMode.None))
            {
                _markers.Add(new Marker { Target = chest.transform, Color = new Color(0.85f, 0.6f, 0.3f, 1f), Size = 8f });
            }

            foreach (Pickup pickup in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
            {
                _markers.Add(new Marker { Target = pickup.transform, Color = new Color(0.7f, 0.85f, 1f, 1f), Size = 6f });
            }

            // Lider rysowany na końcu (na wierzchu)
            _markers.Sort((x, y) => x.Size.CompareTo(y.Size));
        }

        private void UpdateDots()
        {
            while (_dots.Count < _markers.Count)
            {
                Image dot = Instantiate(dotTemplate, dotLayer);
                dot.gameObject.SetActive(true);
                _dots.Add(dot);
            }

            float radius = Mathf.Min(dotLayer.rect.width, dotLayer.rect.height) * 0.5f - 4f;
            for (int i = 0; i < _dots.Count; i++)
            {
                Image dot = _dots[i];
                bool used = i < _markers.Count && _markers[i].Target != null;
                if (!used)
                {
                    if (dot.gameObject.activeSelf) dot.gameObject.SetActive(false);
                    continue;
                }

                Marker m = _markers[i];
                Vector2 local = ToMap(m.Target.position);
                Vector3 world = mapImage.TransformPoint(new Vector3(local.x, local.y, 0f));
                Vector3 inLayer = dotLayer.InverseTransformPoint(world);
                bool inside = new Vector2(inLayer.x, inLayer.y).magnitude <= radius;

                if (dot.gameObject.activeSelf != inside) dot.gameObject.SetActive(inside);
                if (!inside) continue;

                dot.rectTransform.localPosition = new Vector3(inLayer.x, inLayer.y, 0f);
                dot.rectTransform.sizeDelta = new Vector2(m.Size, m.Size);
                dot.color = m.Color;
                dot.rectTransform.SetSiblingIndex(i);
            }
        }
    }
}
