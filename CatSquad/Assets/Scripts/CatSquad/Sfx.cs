using System.Collections.Generic;
using UnityEngine;

namespace CatSquad
{
    /// <summary>
    /// Звуки: клипы из Resources/Audio, мяуканье из Resources/Audio/Meow.
    /// Если мяуканья нет — синтезируем своё "мяу".
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        static Sfx inst;
        readonly List<AudioSource> pool = new List<AudioSource>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        AudioClip[] meows;
        int next;
        public static float Volume = 0.8f;

        public static void Init()
        {
            if (inst != null) return;
            var go = new GameObject("Sfx");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<Sfx>();
            for (int i = 0; i < 16; i++)
            {
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                inst.pool.Add(s);
            }
            inst.meows = Resources.LoadAll<AudioClip>("Audio/Meow");
            if (inst.meows == null || inst.meows.Length == 0)
                inst.meows = new[] { SynthMeow(0), SynthMeow(1), SynthMeow(2) };
        }

        public static void Play(string name, float vol = 1f, float pitch = 1f, float minGap = 0.04f)
        {
            if (inst == null) return;
            if (!inst.clips.TryGetValue(name, out var clip))
            {
                clip = Resources.Load<AudioClip>("Audio/" + name);
                inst.clips[name] = clip;
            }
            if (clip == null) return;
            if (inst.lastPlayed.TryGetValue(name, out var t) && Time.unscaledTime - t < minGap) return;
            inst.lastPlayed[name] = Time.unscaledTime;
            inst.PlayClip(clip, vol, pitch);
        }

        /// <param name="pitch">1 = обычный котик, меньше — басистый (корабль), больше — котёнок</param>
        public static void Meow(float pitch = 1f, float vol = 1f)
        {
            if (inst == null) return;
            if (inst.lastPlayed.TryGetValue("__meow", out var t) && Time.unscaledTime - t < 0.12f) return;
            inst.lastPlayed["__meow"] = Time.unscaledTime;
            var clip = inst.meows[Random.Range(0, inst.meows.Length)];
            inst.PlayClip(clip, vol, pitch * Random.Range(0.92f, 1.08f));
        }

        void PlayClip(AudioClip clip, float vol, float pitch)
        {
            var s = pool[next];
            next = (next + 1) % pool.Count;
            s.pitch = pitch;
            s.volume = vol * Volume;
            s.clip = clip;
            s.Play();
        }

        static AudioClip SynthMeow(int variant)
        {
            const int rate = 22050;
            float len = 0.45f + variant * 0.08f;
            int n = (int)(rate * len);
            var data = new float[n];
            float phase = 0;
            float baseF = 480 + variant * 90;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                // "м-я-у": тон растёт, потом падает
                float f = baseF * (1f + 0.7f * Mathf.Sin(k * Mathf.PI) - 0.25f * k);
                phase += 2 * Mathf.PI * f / rate;
                float env = Mathf.Clamp01(k * 12f) * Mathf.Clamp01((1 - k) * 4f);
                float vowel = 0.6f + 0.4f * Mathf.Sin(k * Mathf.PI);
                float v = Mathf.Sin(phase) + 0.5f * vowel * Mathf.Sin(2 * phase) + 0.25f * vowel * Mathf.Sin(3 * phase);
                data[i] = v * env * 0.35f;
            }
            var clip = AudioClip.Create("meow_synth_" + variant, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
