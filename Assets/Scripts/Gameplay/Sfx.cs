using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RPG.Gameplay
{
    public enum SfxId { Click, Hit, Crit, Miss, Dice, Coin, Chest, Pickup, LevelUp, Heal, Magic, Error, Turn, Death, Victory, Defeat, Unlock, Thunder, Roar }

    /// Dźwięki generowane w kodzie (bez plików audio): kliknięcia, trafienia, kości, monety, fanfary.
    public class Sfx : MonoBehaviour
    {
        private const int Rate = 44100;

        private static Sfx _instance;
        private AudioSource _source;
        private readonly Dictionary<SfxId, AudioClip> _clips = new Dictionary<SfxId, AudioClip>();

        private void Awake()
        {
            _instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            Build();
        }

        public static void Play(SfxId id, float volume = 0.6f)
        {
            if (_instance == null) return;
            if (_instance._clips.TryGetValue(id, out AudioClip clip))
            {
                _instance._source.pitch = Random.Range(0.95f, 1.05f);
                _instance._source.PlayOneShot(clip, volume);
            }
        }

        private void Build()
        {
            _clips[SfxId.Click] = Make("click", 0.06f, t => Sine(t, 900f) * Decay(t, 60f) * 0.5f);
            _clips[SfxId.Hit] = Make("hit", 0.2f, t => (Noise() * 0.7f + Sine(t, 110f) * 0.7f) * Decay(t, 18f));
            _clips[SfxId.Crit] = Make("crit", 0.4f, t => (Noise() * 0.6f + Sine(t, 85f) * 0.8f) * Decay(t, 9f) + Sine(t, 1500f) * Decay(t, 22f) * 0.3f);
            _clips[SfxId.Miss] = Make("miss", 0.25f, t => Noise() * Mathf.Sin(Mathf.PI * t / 0.25f) * 0.3f);
            _clips[SfxId.Dice] = Make("dice", 0.45f, DiceWave);
            _clips[SfxId.Coin] = Make("coin", 0.3f, t => (Sine(t, 1320f) * Decay(t, 12f) + (t > 0.07f ? Sine(t, 1760f) * Decay(t - 0.07f, 12f) : 0f)) * 0.35f);
            _clips[SfxId.Chest] = Make("chest", 0.45f, t => Saw(t, Mathf.Lerp(230f, 120f, t / 0.45f)) * Decay(t, 4f) * 0.25f + Noise() * 0.12f * Decay(t, 9f));
            _clips[SfxId.Unlock] = Make("unlock", 0.2f, t => (Noise() * 0.5f * Decay(t, 40f) + Sine(t, 2000f) * Decay(t, 30f) * 0.3f) + (t > 0.1f ? Noise() * 0.5f * Decay(t - 0.1f, 50f) : 0f));
            _clips[SfxId.Pickup] = Make("pickup", 0.22f, t => Sine(t, Mathf.Lerp(600f, 1300f, t / 0.22f)) * Decay(t, 7f) * 0.4f);
            _clips[SfxId.LevelUp] = Make("levelup", 0.75f, t => Arpeggio(t, new[] { 523f, 659f, 784f, 1047f }, 0.13f, 5f));
            _clips[SfxId.Victory] = Make("victory", 0.95f, t => Arpeggio(t, new[] { 392f, 523f, 659f, 784f, 1047f }, 0.15f, 4f));
            _clips[SfxId.Defeat] = Make("defeat", 0.9f, t => Arpeggio(t, new[] { 392f, 330f, 262f }, 0.28f, 3f));
            _clips[SfxId.Heal] = Make("heal", 0.55f, t => (Sine(t, 880f) + Sine(t, 1320f) * 0.5f + Sine(t, 1760f) * 0.25f) * Mathf.Sin(Mathf.PI * t / 0.55f) * 0.22f);
            _clips[SfxId.Magic] = Make("magic", 0.4f, t => Sine(t, Mathf.Lerp(1300f, 280f, t / 0.4f)) * Decay(t, 5f) * 0.35f + Noise() * 0.08f * Decay(t, 9f));
            _clips[SfxId.Error] = Make("error", 0.16f, t => Mathf.Sign(Sine(t, 140f)) * Decay(t, 12f) * 0.2f);
            _clips[SfxId.Turn] = Make("turn", 0.3f, t => (Sine(t, 660f) * Decay(t, 12f) + Sine(t, 990f) * Decay(t, 18f) * 0.5f) * 0.35f);
            float low = 0f;
            _clips[SfxId.Thunder] = Make("thunder", 2.6f, t =>
            {
                low += (Noise() - low) * 0.035f;
                float rumble = low * 5f * Decay(t, 1.1f) * (0.75f + 0.25f * Mathf.Sin(t * 13f));
                return Mathf.Clamp(rumble + Noise() * 0.9f * Decay(t, 22f), -1f, 1f) * 0.8f;
            });
            float growl = 0f;
            _clips[SfxId.Roar] = Make("roar", 1.4f, t =>
            {
                growl += (Noise() - growl) * 0.12f;
                float pitch = Mathf.Lerp(95f, 60f, t / 1.4f) * (1f + 0.08f * Mathf.Sin(t * 37f));
                float body = (Saw(t, pitch) * 0.6f + growl * 2.2f) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 1.4f));
                return Mathf.Clamp(body, -1f, 1f) * 0.6f;
            });
            _clips[SfxId.Death] = Make("death", 0.55f, t => Sine(t, Mathf.Lerp(220f, 55f, t / 0.55f)) * Decay(t, 4f) * 0.45f + Noise() * 0.1f * Decay(t, 12f));
        }

        private static float DiceWave(float t)
        {
            float[] bursts = { 0f, 0.07f, 0.13f, 0.2f, 0.3f, 0.36f };
            float v = 0f;
            foreach (float b in bursts)
            {
                float dt = t - b;
                if (dt >= 0f && dt < 0.04f) v += Noise() * Decay(dt, 140f) * 0.7f + Sine(dt, 2400f) * Decay(dt, 160f) * 0.3f;
            }
            return v;
        }

        private static float Arpeggio(float t, float[] notes, float step, float decay)
        {
            int index = Mathf.Min(notes.Length - 1, (int)(t / step));
            float local = t - index * step;
            float tone = Sine(t, notes[index]) + Sine(t, notes[index] * 2f) * 0.3f;
            return tone * Decay(local, decay) * 0.35f;
        }

        private static float Sine(float t, float freq) => Mathf.Sin(2f * Mathf.PI * freq * t);

        private static float Saw(float t, float freq) => ((t * freq) % 1f) * 2f - 1f;

        private static float Noise() => Random.value * 2f - 1f;

        private static float Decay(float t, float k) => Mathf.Exp(-t * k);

        private static AudioClip Make(string name, float duration, Func<float, float> wave)
        {
            int samples = Mathf.CeilToInt(Rate * duration);
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)Rate;
                // Krótkie wyciszenie na końcu, żeby nie trzaskało
                float tail = Mathf.Clamp01((duration - t) / 0.01f);
                data[i] = Mathf.Clamp(wave(t) * tail, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
