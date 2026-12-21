using UnityEngine;

namespace Blue.Core
{
    /// <summary>
    /// Ses efektleri çalışma zamanında sentezlenir (depoda .wav/.ogg yok).
    /// WebGL'de tarayıcı ilk kullanıcı etkileşimine kadar sesi kısar; Unity bunu
    /// kendisi yönetir.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        const int SampleRate = 44100;

        AudioSource _source;

        AudioClip _pickup;
        AudioClip _hit;
        AudioClip _dash;
        AudioClip _start;
        AudioClip _gameOver;
        AudioClip _kill;

        public void Initialize()
        {
            if (_source != null)
            {
                return;
            }

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f; // 2B: konumdan bağımsız
            _source.volume = 0.55f;

            _pickup = MakeTone("blue_pickup", 720f, 1240f, 0.14f, 0.55f, false);
            _kill = MakeTone("blue_kill", 380f, 110f, 0.20f, 0.60f, true);
            _hit = MakeTone("blue_hit", 210f, 70f, 0.34f, 0.70f, true);
            _dash = MakeNoiseSweep("blue_dash", 0.18f, 0.35f);
            _start = MakeTone("blue_start", 420f, 880f, 0.28f, 0.50f, false);
            _gameOver = MakeTone("blue_over", 520f, 90f, 0.75f, 0.60f, false);
        }

        public void PlayPickup()
        {
            Play(_pickup, 1f);
        }

        public void PlayHit()
        {
            Play(_hit, 1f);
        }

        public void PlayDash()
        {
            Play(_dash, 0.8f);
        }

        public void PlayKill()
        {
            Play(_kill, 0.9f);
        }

        public void PlayStart()
        {
            Play(_start, 1f);
        }

        public void PlayGameOver()
        {
            Play(_gameOver, 1f);
        }

        void Play(AudioClip clip, float volume)
        {
            if (_source == null || clip == null)
            {
                return;
            }
            _source.PlayOneShot(clip, volume);
        }

        /// <summary>Frekansı zamanla kayan, üstel sönümlemeli basit bir ton.</summary>
        static AudioClip MakeTone(string name, float startFrequency, float endFrequency, float duration, float volume, bool square)
        {
            int sampleCount = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            var samples = new float[sampleCount];
            float phase = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float frequency = Mathf.Lerp(startFrequency, endFrequency, t);
                phase += 2f * Mathf.PI * frequency / SampleRate;

                float wave = square ? Mathf.Sign(Mathf.Sin(phase)) : Mathf.Sin(phase);
                float envelope = Mathf.Pow(1f - t, 2.2f);
                samples[i] = wave * envelope * volume;
            }

            return CreateClip(name, samples);
        }

        /// <summary>Dalış için alçak geçiren filtrelenmiş gürültü.</summary>
        static AudioClip MakeNoiseSweep(string name, float duration, float volume)
        {
            int sampleCount = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            var samples = new float[sampleCount];
            float smoothed = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float noise = Random.Range(-1f, 1f);
                smoothed = Mathf.Lerp(smoothed, noise, 0.35f - 0.3f * t);
                float envelope = Mathf.Sin(Mathf.PI * t);
                samples[i] = smoothed * envelope * volume;
            }

            return CreateClip(name, samples);
        }

        static AudioClip CreateClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
