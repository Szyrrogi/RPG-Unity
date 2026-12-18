using System.Collections.Generic;
using UnityEngine;

namespace RPG.Prototype
{
    /// Sortowanie głębokości w izometrii: obiekty wyżej na ekranie rysują się wcześniej.
    /// Obsługuje wszystkie sprite'y w dzieciach (np. cień + korona drzewa), zachowując ich wzajemną kolejność.
    /// Pomija sprite'y oznaczone NoDepthSort (pierścień, kontur).
    public class DepthSort : MonoBehaviour
    {
        [SerializeField] private int bias;
        [SerializeField] private bool isStatic;

        private SpriteRenderer[] _renderers;
        private int[] _offsets;

        /// Bieżąca bazowa kolejność rysowania (dla elementów dopasowujących się do postaci).
        public int BaseOrder => -Mathf.RoundToInt(transform.position.y * 100f) + bias;

        private void Start()
        {
            Cache();
            Apply();
            if (isStatic) enabled = false;
        }

        private void LateUpdate()
        {
            Apply();
        }

        public void Cache()
        {
            var list = new List<SpriteRenderer>();
            foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.GetComponent<NoDepthSort>() == null) list.Add(r);
            }

            _renderers = list.ToArray();
            _offsets = new int[_renderers.Length];
            int min = int.MaxValue;
            foreach (SpriteRenderer r in _renderers) min = Mathf.Min(min, r.sortingOrder);
            for (int i = 0; i < _renderers.Length; i++) _offsets[i] = _renderers[i].sortingOrder - min;
        }

        public void Apply()
        {
            if (_renderers == null) Cache();

            int baseOrder = BaseOrder;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null) _renderers[i].sortingOrder = baseOrder + _offsets[i];
            }
        }

        /// Do użycia w edytorze (bez Start): ustawia kolejność od razu.
        public static void ApplyNow(GameObject go)
        {
            DepthSort sort = go.GetComponent<DepthSort>();
            if (sort == null) return;
            sort.Cache();
            sort.Apply();
        }
    }
}
