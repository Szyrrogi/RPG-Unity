using UnityEngine;

namespace RPG.Gameplay
{
    /// Szum deszczu generowany w kodzie (bez pliku audio): przefiltrowany szum z kroplami, zapętlony.
    /// `muffled` = słychać deszcz zza ścian (wnętrze karczmy).
    [RequireComponent(typeof(AudioSource))]
    public class RainAmbience : MonoBehaviour
    {
        [SerializeField] private float volume = 0.35f;
        [SerializeField] private bool muffled;

        private void Start()
        {
            var source = GetComponent<AudioSource>();
            source.clip = CreateClip(muffled);
            source.loop = true;
            source.volume = volume;
            source.spatialBlend = 0f;
            source.Play();
        }

        private static AudioClip CreateClip(bool muffled)
        {
            const int rate = 22050;
            const int seconds = 4;
            int count = rate * seconds;
            var data = new float[count];
            var rng = new System.Random(7);

            // Szum o różnej barwie: niskie dudnienie + szelest, przy wnętrzu mocno przytłumiony
            float low = 0f;
            float mid = 0f;
            float cutLow = muffled ? 0.02f : 0.05f;
            float cutMid = muffled ? 0.08f : 0.35f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                low += (white - low) * cutLow;
                mid += (white - mid) * cutMid;
                data[i] = low * 2.2f + mid * (muffled ? 0.25f : 0.45f);
            }

            // Pojedyncze krople
            int drops = muffled ? 60 : 260;
            for (int d = 0; d < drops; d++)
            {
                int start = rng.Next(count);
                float amp = 0.15f + (float)rng.NextDouble() * (muffled ? 0.1f : 0.35f);
                int length = 120 + rng.Next(300);
                for (int k = 0; k < length; k++)
                {
                    float env = Mathf.Exp(-k / (length * 0.25f));
                    data[(start + k) % count] += ((float)rng.NextDouble() * 2f - 1f) * amp * env;
                }
            }

            // Płynne zapętlenie: przenikanie końca w początek
            int fade = rate / 4;
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                data[i] = data[i] * t + data[count - fade + i] * (1f - t);
            }
            var trimmed = new float[count - fade];
            System.Array.Copy(data, trimmed, trimmed.Length);

            float peak = 0.001f;
            foreach (float v in trimmed) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < trimmed.Length; i++) trimmed[i] = trimmed[i] / peak * 0.8f;

            AudioClip clip = AudioClip.Create("Deszcz", trimmed.Length, 1, rate, false);
            clip.SetData(trimmed, 0);
            return clip;
        }
    }
}
