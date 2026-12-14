using System;

namespace TTHFerchoFX
{
    // Procedural sounds: filtered noise and envelopes. No Unity, no sound files.
    public static class SoundSynth
    {
        public const int Rate = 32000;

        // farness 0 = overhead crack, 1 = distant rumble (duller, longer, no crack).
        public static float[] Thunder(int seed, float farness)
        {
            var rnd = new Random(seed);
            farness = Clamp01(farness);
            float seconds = 4f + 5f * farness;
            var s = new float[(int)(seconds * Rate)];

            // Crack: a short bright burst, only for close strikes.
            float crack = 1f - Clamp01(farness * 2.5f);
            int crackLen = (int)(0.25f * Rate);
            for (int i = 0; i < crackLen && crack > 0f; i++)
            {
                float t = (float)i / crackLen;
                s[i] += crack * (float)(rnd.NextDouble() * 2 - 1) * (float)Math.Exp(-6f * t);
            }

            // Rumble: brown noise shaped by a few random rolling bursts.
            int bursts = 3 + rnd.Next(4);
            var at = new float[bursts];
            var width = new float[bursts];
            var amp = new float[bursts];
            for (int b = 0; b < bursts; b++)
            {
                at[b] = (float)(rnd.NextDouble() * 0.6 + (b == 0 ? 0.0 : 0.1)) * seconds;
                width[b] = 0.4f + (float)rnd.NextDouble() * (0.8f + 1.5f * farness);
                amp[b] = 0.5f + 0.5f * (float)rnd.NextDouble();
            }
            float brown = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate;
                brown = brown * 0.995f + (float)(rnd.NextDouble() * 2 - 1) * 0.1f;
                float env = 0f;
                for (int b = 0; b < bursts; b++)
                {
                    float d = (t - at[b]) / width[b];
                    env += amp[b] * (float)Math.Exp(-d * d);
                }
                float fade = 1f - (float)i / s.Length;
                s[i] += brown * env * fade * 2.2f;
            }

            // Distance eats the high frequencies.
            LowPass(s, Lerp(2500f, 220f, farness));
            LowPass(s, Lerp(4000f, 300f, farness));
            Normalize(s, 0.9f);
            return s;
        }

        // N-wave: two sharp pressure jumps ("ba-boom") and a short tail.
        public static float[] SonicBoom(int seed)
        {
            var rnd = new Random(seed);
            var s = new float[(int)(1.6f * Rate)];
            float gap = 0.10f + 0.08f * (float)rnd.NextDouble();
            int a = (int)(0.02f * Rate), b = a + (int)(gap * Rate);
            for (int i = a; i < b; i++) s[i] = 1f - 2f * (i - a) / (float)(b - a); // linear ramp +1 -> -1
            float brown = 0f;
            for (int i = b; i < s.Length; i++)
            {
                brown = brown * 0.996f + (float)(rnd.NextDouble() * 2 - 1) * 0.08f;
                float t = (float)(i - b) / Rate;
                s[i] += brown * (float)Math.Exp(-3.5f * t);
            }
            LowPass(s, 1800f);
            Normalize(s, 0.95f);
            return s;
        }

        public enum Bed { Wind, Rain, Surf }

        // Seamless loop (the end crossfades into the start).
        public static float[] Loop(Bed kind, int seed, float seconds)
        {
            var rnd = new Random(seed);
            int n = (int)(seconds * Rate), fade = Rate; // 1 s crossfade
            var raw = new float[n + fade];
            float lp = 0f, brown = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = (float)i / Rate;
                float w = (float)(rnd.NextDouble() * 2 - 1);
                switch (kind)
                {
                    case Bed.Wind: // brown noise breathing in gusts
                        brown = brown * 0.998f + w * 0.04f;
                        raw[i] = brown * (0.6f + 0.4f * (float)Math.Sin(t * 0.9f) * (float)Math.Sin(t * 0.37f + 1f));
                        break;
                    case Bed.Rain: // hiss plus scattered drops
                        lp = lp * 0.7f + w * 0.3f;
                        raw[i] = (w - lp) * 0.35f + (rnd.NextDouble() < 0.0012 ? (float)(rnd.NextDouble() * 2 - 1) * 0.9f : 0f);
                        break;
                    default: // surf: low roar swelling every few seconds
                        brown = brown * 0.997f + w * 0.05f;
                        float swell = 0.5f + 0.5f * (float)Math.Sin(t * 2 * Math.PI / 6.5);
                        raw[i] = brown * (0.35f + 0.65f * swell * swell);
                        break;
                }
            }
            if (kind == Bed.Rain) LowPass(raw, 7000f);
            if (kind == Bed.Wind) LowPass(raw, 900f);
            if (kind == Bed.Surf) LowPass(raw, 1400f);

            var s = new float[n];
            for (int i = 0; i < n; i++) s[i] = raw[i];
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                s[i] = raw[n + i] * (1f - k) + raw[i] * k;
            }
            Normalize(s, 0.8f);
            return s;
        }

        public static void LowPass(float[] s, float cutoffHz)
        {
            float rc = 1f / (2f * (float)Math.PI * cutoffHz), dt = 1f / Rate, a = dt / (rc + dt);
            float y = 0f;
            for (int i = 0; i < s.Length; i++) { y += a * (s[i] - y); s[i] = y; }
        }

        public static void Normalize(float[] s, float peak)
        {
            float max = 0f;
            foreach (float v in s) max = Math.Max(max, Math.Abs(v));
            if (max < 1e-6f) return;
            float k = peak / max;
            for (int i = 0; i < s.Length; i++) s[i] *= k;
        }

        public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
    }
}
