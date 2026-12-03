using System;
using System.Collections.Generic;
using UnityEngine;

namespace WattVerse
{
    // Every sound is synthesized at startup: chiptune SFX, a looping chiptune track and a sea bed.
    // Volumes go through one static gain layer (Music / SFX) that the settings sliders drive.
    public class SynthAudio : MonoBehaviour
    {
        public static SynthAudio I { get; private set; }
        const int SR = 22050;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource music, sea;
        readonly List<AudioSource> sfx = new List<AudioSource>();
        int next;
        readonly Dictionary<string, float> lastPlay = new Dictionary<string, float>();

        public float MusicVol { get; private set; } = 0.5f;
        public float SfxVol { get; private set; } = 0.8f;

        void Awake()
        {
            I = this;
            clips["click"] = Make(0.05f, (t, i) => Sq(t, 1400) * Env(t, 0.002f, 0.05f) * 0.25f + Noise() * Env(t, 0.001f, 0.015f) * 0.15f);
            clips["place"] = Make(0.16f, (t, i) => (t < 0.06f ? Sq(t, 523) : Sq(t, 784)) * Env(t, 0.003f, 0.16f) * 0.3f + Tri(t, 110) * Env(t, 0.002f, 0.08f) * 0.4f);
            clips["coin"] = Make(0.22f, (t, i) => (t < 0.06f ? Sq(t, 988) : Sq(t, 1319)) * Env(t, 0.002f, 0.22f) * 0.25f);
            clips["chop"] = Make(0.25f, (t, i) => Noise() * Env(t, 0.001f, 0.12f) * 0.5f + Sine(t, 90 - t * 120) * Env(t, 0.002f, 0.2f) * 0.6f);
            clips["explode"] = Make(0.9f, (t, i) => Brown() * Env(t, 0.002f, 0.9f) * 1.4f + Sine(t, 60 - t * 40) * Env(t, 0.002f, 0.6f) * 0.7f);
            clips["upgrade"] = Make(0.36f, (t, i) => Sq(t, Arp(t, 0.07f, 523, 659, 784, 1047)) * Env(t, 0.003f, 0.36f) * 0.22f);
            clips["research"] = Make(0.5f, (t, i) => (Sine(t, Arp(t, 0.06f, 784, 988, 1175, 1568, 1976)) * 0.5f + Sq(t, Arp(t, 0.06f, 784, 988, 1175, 1568, 1976) * 2) * 0.08f) * Env(t, 0.003f, 0.5f) * 0.45f);
            clips["error"] = Make(0.22f, (t, i) => Sq(t, t < 0.1f ? 196 : 147) * Env(t, 0.003f, 0.22f) * 0.22f);
            clips["sting"] = Make(0.6f, (t, i) => Sq(t, Arp(t, 0.12f, 523, 659, 784, 1047)) * Env(t, 0.003f, 0.6f) * 0.22f + Tri(t, 131) * Env(t, 0.01f, 0.6f) * 0.25f);
            clips["win"] = Make(1.8f, (t, i) => Sq(t, Arp(t, 0.15f, 523, 659, 784, 659, 784, 1047, 1319, 1568, 2093)) * Env(t, 0.003f, 1.8f) * 0.22f + Tri(t, Arp(t, 0.6f, 131, 175, 196)) * 0.3f * Env(t, 0.01f, 1.8f));
            clips["refuel"] = Make(0.2f, (t, i) => Sq(t, 300 + t * 2000) * Env(t, 0.002f, 0.2f) * 0.18f);
            clips["sell"] = Make(0.4f, (t, i) => (Sq(t, Arp(t, 0.05f, 1319, 1568, 1976, 2637)) * 0.2f + Noise() * 0.05f) * Env(t, 0.002f, 0.4f));
            clips["alarm"] = Make(0.5f, (t, i) => Sq(t, (t % 0.25f) < 0.125f ? 880 : 660) * Env(t, 0.005f, 0.5f) * 0.15f);

            music = gameObject.AddComponent<AudioSource>();
            music.clip = MakeMusic(); music.loop = true; music.playOnAwake = false;
            sea = gameObject.AddComponent<AudioSource>();
            sea.clip = MakeSea(); sea.loop = true; sea.playOnAwake = false;
            for (int i = 0; i < 10; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                sfx.Add(s);
            }
        }

        public void StartLoops()
        {
            if (!music.isPlaying) music.Play();
            if (!sea.isPlaying) sea.Play();
            Apply();
        }

        public void SetVolumes(float m, float s) { MusicVol = m; SfxVol = s; Apply(); }

        void Apply()
        {
            music.volume = MusicVol * 0.45f;
            sea.volume = SfxVol * 0.25f;
        }

        public void Play(string name, float pitchVar = 0.06f, float vol = 1f, float minGap = 0.03f)
        {
            if (!clips.TryGetValue(name, out var clip)) return;
            float now = Time.unscaledTime;
            if (lastPlay.TryGetValue(name, out var lp) && now - lp < minGap) return;
            lastPlay[name] = now;
            var s = sfx[next]; next = (next + 1) % sfx.Count;
            s.pitch = 1f + UnityEngine.Random.Range(-pitchVar, pitchVar);
            s.volume = SfxVol * vol;
            s.PlayOneShot(clip);
        }

        // ---------------------------------------------------------------- synthesis helpers
        static readonly System.Random rng = new System.Random(7);
        static float brownState;
        static float Noise() => (float)(rng.NextDouble() * 2 - 1);
        static float Brown() { brownState = Mathf.Clamp(brownState + Noise() * 0.12f, -1, 1); brownState *= 0.995f; return brownState; }
        static float Sine(float t, float f) => Mathf.Sin(2 * Mathf.PI * f * t);
        static float Sq(float t, float f) => (t * f) % 1f < 0.5f ? 1f : -1f;
        static float Tri(float t, float f) { float p = (t * f) % 1f; return 4f * Mathf.Abs(p - 0.5f) - 1f; }
        static float Arp(float t, float step, params float[] notes) => notes[Mathf.Min(notes.Length - 1, (int)(t / step))];

        // attack/decay envelope with 5ms edges so nothing clicks
        static float Env(float t, float attack, float length)
        {
            if (t < attack) return t / attack;
            float d = 1f - (t - attack) / Mathf.Max(0.0001f, length - attack);
            d = Mathf.Clamp01(d);
            float tail = Mathf.Clamp01((length - t) / 0.005f);
            return d * d * tail;
        }

        static AudioClip Make(float seconds, Func<float, int, float> f)
        {
            int n = Mathf.CeilToInt(seconds * SR);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)SR, i), -1f, 1f);
            var c = AudioClip.Create("sfx", n, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }

        // 16-bar chiptune loop: C - Am - F - G, square lead, triangle bass, noise hats
        static AudioClip MakeMusic()
        {
            const float bpm = 112f;
            float beat = 60f / bpm;
            int bars = 16;
            float len = bars * 4 * beat;
            int n = Mathf.CeilToInt(len * SR);
            var data = new float[n];
            float[][] chords =
            {
                new[] { 261.6f, 329.6f, 392.0f }, new[] { 220.0f, 261.6f, 329.6f },
                new[] { 174.6f, 220.0f, 261.6f }, new[] { 196.0f, 246.9f, 293.7f },
            };
            float[] scale = { 523.3f, 587.3f, 659.3f, 784.0f, 880.0f, 1046.5f };
            var r = new System.Random(42);
            // melody: one note per eighth, seeded walk on a pentatonic scale, phrases repeat every 4 bars
            int eighths = bars * 8;
            var mel = new int[32];
            int pos = 2;
            for (int i = 0; i < 32; i++) { pos = Mathf.Clamp(pos + r.Next(-2, 3), 0, scale.Length - 1); mel[i] = r.NextDouble() < 0.2 ? -1 : pos; }
            float e8 = beat / 2f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                int bar = (int)(t / (4 * beat)) % bars;
                var ch = chords[bar % 4];
                float inBeat = t % beat;
                int e = (int)(t / e8);
                float inE = t % e8;
                // bass: root on beats, octave on offbeats
                float bassF = ch[0] / 2f * ((e % 2 == 1) ? 2f : 1f);
                float bass = Tri(t, bassF) * 0.28f * Mathf.Clamp01(1f - inE / e8 * 0.6f);
                // arpeggio pad
                int ai = (int)(t / (beat / 4f)) % 3;
                float arp = Sq(t, ch[ai] * 2f) * 0.045f;
                // lead (rests in bars 13-16 B-section variation)
                int m = mel[(e % 32)];
                if (bar >= 8) m = mel[(e + 8) % 32];
                float lead = 0;
                if (m >= 0)
                {
                    float f = scale[m];
                    float env = Mathf.Clamp01(inE / 0.004f) * Mathf.Clamp01(1f - inE / e8 * 0.8f);
                    float vib = 1f + 0.004f * Mathf.Sin(2 * Mathf.PI * 6 * t);
                    lead = ((t * f * vib) % 1f < 0.25f ? 1f : -1f) * 0.09f * env;
                }
                // hats on offbeat eighths, kick on beat 1 and 3
                float hat = (e % 2 == 1) ? Noise() * 0.05f * Mathf.Exp(-inE * 60f) : 0f;
                int beatIdx = (int)(t / beat) % 4;
                float kick = (beatIdx == 0 || beatIdx == 2) ? Mathf.Sin(2 * Mathf.PI * (60f + 90f * Mathf.Exp(-inBeat * 30f)) * inBeat) * 0.35f * Mathf.Exp(-inBeat * 12f) : 0f;
                float v = bass + arp + lead + hat + kick;
                // loop seam fade
                float edge = Mathf.Min(t, len - t);
                if (edge < 0.01f) v *= edge / 0.01f;
                data[i] = Mathf.Clamp(v, -1f, 1f);
            }
            var c = AudioClip.Create("music", n, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }

        static AudioClip MakeSea()
        {
            float len = 8f;
            int n = (int)(len * SR);
            var data = new float[n];
            float b = 0, lp = 0;
            var r = new System.Random(3);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                b = Mathf.Clamp(b + (float)(r.NextDouble() * 2 - 1) * 0.05f, -1, 1) * 0.998f;
                lp += (b - lp) * 0.08f;
                float swell = 0.55f + 0.45f * Mathf.Sin(2 * Mathf.PI * t / len * 2);
                float edge = Mathf.Min(t, len - t);
                data[i] = lp * 0.9f * swell * Mathf.Clamp01(edge / 0.3f);
            }
            var c = AudioClip.Create("sea", n, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }
    }
}
