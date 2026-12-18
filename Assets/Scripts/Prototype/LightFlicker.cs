using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RPG.Prototype
{
    /// Migotanie światła 2D (latarnia, kominek, okno ze świecą).
    [RequireComponent(typeof(Light2D))]
    public class LightFlicker : MonoBehaviour
    {
        [SerializeField] private float amount = 0.15f;
        [SerializeField] private float speed = 3f;

        private Light2D _light;
        private float _base;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _base = _light.intensity;
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(_seed, Time.time * speed) * 2f - 1f;
            _light.intensity = _base * (1f + n * amount);
        }
    }
}
