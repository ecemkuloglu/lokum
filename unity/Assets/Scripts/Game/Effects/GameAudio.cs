using System;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Oyun sesleri. Şimdilik ses dosyası yok: kısa, yumuşak sesler kodla sentezlenir.
    /// Gerçek ses tasarımı geldiğinde yalnızca bu sınıfın klipleri değişir.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        const int SampleRate = 44100;

        AudioSource _source;
        AudioClip _pick, _land, _bump, _exit, _win, _tap, _unlock;
        int _combo;
        float _lastExitTime = -10f;

        public bool Muted { get; set; }

        void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _pick = Synth("pick", 0.05f, t => Tone(t, 1250f, 0.035f) * 0.35f);
            _tap = Synth("tap", 0.05f, t => Tone(t, 900f, 0.03f) * 0.3f);
            _land = Synth("land", 0.09f, t => (Tone(t, 220f - 600f * t, 0.05f) + Noise(t, 0.015f) * 0.25f) * 0.5f);
            _bump = Synth("bump", 0.14f, t => (Tone(t, 140f - 300f * t, 0.07f) + Noise(t, 0.02f) * 0.35f) * 0.6f);
            _exit = Synth("exit", 0.22f, t => (Tone(t, 520f + 1400f * t, 0.09f) + Tone(t, 1040f + 2800f * t, 0.05f) * 0.3f) * 0.45f);
            _win = Synth("win", 0.9f, Arpeggio);
            // Kilit: iki metalik tık ve kısa bir parıltı.
            _unlock = Synth("unlock", 0.4f, t =>
                (Tone(t, 2400f, 0.012f) + Noise(t, 0.006f) * 0.4f) * 0.5f +
                (t > 0.07f ? (Tone(t - 0.07f, 1800f, 0.015f) + Noise(t - 0.07f, 0.008f) * 0.4f) * 0.5f : 0f) +
                (t > 0.12f ? Tone(t - 0.12f, 1568f, 0.12f) * 0.25f + Tone(t - 0.12f, 2093f, 0.1f) * 0.15f : 0f));
        }

        public void Pick() => Play(_pick, 1f);
        public void Tap() => Play(_tap, 1f);

        /// <summary>Blok durdu. <paramref name="hitObstacle"/>: bir engele çarparak durdu (daha tok bir ses).</summary>
        public void Land(bool hitObstacle) => Play(hitObstacle ? _bump : _land, UnityEngine.Random.Range(0.95f, 1.05f));

        /// <summary>Kapıdan çıkış. Art arda çıkışlarda ses yarım ton yükselir (tatmin hissi).</summary>
        public void Exit()
        {
            _combo = Time.time - _lastExitTime < 2.5f ? Mathf.Min(_combo + 1, 8) : 0;
            _lastExitTime = Time.time;
            Play(_exit, Mathf.Pow(2f, _combo / 12f));
        }

        public void Win() => Play(_win, 1f);

        public void Unlock() => Play(_unlock, 1f);

        public void ResetCombo() => _combo = 0;

        void Play(AudioClip clip, float pitch)
        {
            if (Muted || clip == null || _source == null) return;
            _source.pitch = pitch;
            _source.PlayOneShot(clip);
        }

        // --- Sentez ---

        static AudioClip Synth(string name, float duration, Func<float, float> wave)
        {
            int count = Mathf.CeilToInt(duration * SampleRate);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float fadeOut = Mathf.Clamp01((duration - t) / 0.01f); // tık sesi olmasın
                data[i] = Mathf.Clamp(wave(t) * fadeOut, -1f, 1f);
            }
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Üstel sönümlü sinüs; <paramref name="decay"/> saniyede genliği e'de birine iner.</summary>
        static float Tone(float t, float frequency, float decay)
        {
            float attack = Mathf.Clamp01(t / 0.003f);
            return Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t / decay) * attack;
        }

        static float Noise(float t, float decay)
        {
            // Belirlenimci gürültü: her örnek için sabit tohumlu karma.
            int n = Mathf.FloorToInt(t * SampleRate);
            unchecked { n = (n << 13) ^ n; n = n * (n * n * 15731 + 789221) + 1376312589; }
            return (1f - (n & 0x7fffffff) / 1073741824f) * Mathf.Exp(-t / decay);
        }

        /// <summary>Kazanma: do-mi-sol-do arpeji, hafif yankılı.</summary>
        static float Arpeggio(float t)
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            float sum = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float start = i * 0.11f;
                if (t < start) continue;
                float local = t - start;
                float tri = Mathf.PingPong(local * notes[i] * 2f, 1f) * 2f - 1f; // üçgen dalga, sinüsten sıcak
                sum += (tri * 0.6f + Mathf.Sin(2f * Mathf.PI * notes[i] * 2f * local) * 0.15f) * Mathf.Exp(-local / 0.28f) * Mathf.Clamp01(local / 0.004f);
            }
            return sum * 0.3f;
        }
    }
}
