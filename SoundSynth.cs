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
            Normalize(s, 1f);
            SoftClip(s, 1.8f); // denser, ~25 % louder at the same peak
            Normalize(s, 0.95f);
            return s;
        }

        // Two N-waves (bow and tail shock: "BOOM-boom"), then a ~2 s rolling tail with a few echoes.
        public static float[] SonicBoom(int seed)
        {
            var rnd = new Random(seed);
            var s = new float[(int)(3.2f * Rate)];
            float gap = 0.11f + 0.06f * (float)rnd.NextDouble();
            NWave(s, (int)(0.01f * Rate), gap, 1f);
            NWave(s, (int)((0.01f + gap + 0.09f + 0.05f * rnd.NextDouble()) * Rate), gap * 0.9f, 0.75f);

            // Rumble tail: brown noise rolling off over about 2 s.
            float brown = 0f;
            int start = (int)(0.05f * Rate);
            for (int i = start; i < s.Length; i++)
            {
                brown = brown * 0.997f + (float)(rnd.NextDouble() * 2 - 1) * 0.06f;
                float t = (float)(i - start) / Rate;
                s[i] += brown * 1.4f * (float)Math.Exp(-1.6f * t) * Clamp01(t * 8f);
            }
            // Echoes off the sea and hills.
            var dry = (float[])s.Clone();
            foreach (var (delay, gain) in new[] { (0.35f, 0.35f), (0.8f, 0.22f), (1.4f, 0.12f) })
            {
                int off = (int)(delay * Rate);
                for (int i = off; i < s.Length; i++) s[i] += dry[i - off] * gain;
            }
            LowPass(s, 1600f);
            Normalize(s, 1f);
            SoftClip(s, 2.6f); // punchy and loud
            Normalize(s, 0.97f);
            return s;
        }

        private static void NWave(float[] s, int at, float seconds, float amp)
        {
            int len = (int)(seconds * Rate);
            for (int i = 0; i < len && at + i < s.Length; i++) s[at + i] += amp * (1f - 2f * i / (float)len); // +1 -> -1
        }

        // tanh saturation: raises loudness without raising the peak.
        public static void SoftClip(float[] s, float drive)
        {
            float k = (float)Math.Tanh(drive);
            for (int i = 0; i < s.Length; i++) s[i] = (float)Math.Tanh(drive * s[i]) / k;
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
