using System;

namespace TTHPotateFX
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

        // Incoming shell whistle. size 0 = small calibre (short high zip) ... 1 = 500 mm (long deep roar).
        // The loudest point (the shell passing) sits at WhistlePeak of the clip.
        public const float WhistlePeak = 0.4f;
        public static float WhistleSeconds(float size) => 0.45f + 1.3f * Clamp01(size);

        public static float[] Whistle(int seed, float size)
        {
            var rnd = new Random(seed);
            size = Clamp01(size);
            float len = WhistleSeconds(size);
            var s = new float[(int)(len * Rate)];
            float f0 = Lerp(2600f, 420f, (float)Math.Sqrt(size));
            double phase = 0;
            float lp = 0f, brown = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / s.Length;
                // Doppler: higher while closing, drops as it passes.
                float pass = (float)(1.0 / (1.0 + Math.Exp(-(t - WhistlePeak) * 14.0)));
                float f = f0 * (1.18f - 0.36f * pass);
                phase += 2 * Math.PI * f / Rate;
                float env = t < WhistlePeak ? (float)Math.Pow(t / WhistlePeak, 2.2) : (float)Math.Exp(-(t - WhistlePeak) * (5f - 2.5f * size));
                float w = (float)(rnd.NextDouble() * 2 - 1);
                lp += 0.25f * (w - lp);
                brown = brown * 0.996f + w * 0.05f;
                float tone = (float)Math.Sin(phase) * (0.55f - 0.25f * size);
                float hiss = lp * (0.6f + 0.3f * size);
                float roar = brown * 3.5f * size * size; // big shells tear the air
                s[i] = (tone + hiss + roar) * env;
            }
            LowPass(s, Lerp(9000f, 2200f, size));
            Normalize(s, 1f);
            SoftClip(s, 1.5f);
            Normalize(s, 0.95f);
            return s;
        }

        // CRAM shell: a slow, heavy "freight train" rush.
        public static float[] CramRush(int seed)
        {
            var rnd = new Random(seed);
            var s = new float[(int)(2.2f * Rate)];
            float brown = 0f, lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / s.Length;
                float env = t < WhistlePeak ? (float)Math.Pow(t / WhistlePeak, 1.6) : (float)Math.Exp(-(t - WhistlePeak) * 3f);
                float w = (float)(rnd.NextDouble() * 2 - 1);
                brown = brown * 0.997f + w * 0.05f;
                lp += 0.08f * (w - lp);
                float wobble = 1f + 0.25f * (float)Math.Sin(i * 2 * Math.PI * 7.0 / Rate);
                s[i] = (brown * 4f + lp * 1.2f) * env * wobble;
            }
            LowPass(s, 900f);
            Normalize(s, 1f);
            SoftClip(s, 2f);
            Normalize(s, 0.95f);
            return s;
        }

        // Under water: hull creak (low groaning partials gliding down) and a sonar ping with two echoes.
        public static float[] Creak(int seed)
        {
            var rnd = new Random(seed);
            var s = new float[(int)(1.6f * Rate)];
            float f = 55f + 40f * (float)rnd.NextDouble();
            double ph = 0;
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / s.Length;
                ph += 2 * Math.PI * f * (1f - 0.25f * t) / Rate;
                float env = (float)Math.Sin(Math.PI * t) * (0.7f + 0.3f * (float)Math.Sin(t * 37f));
                s[i] = env * (float)(Math.Sin(ph) + 0.5 * Math.Sin(2.01 * ph) + 0.3 * Math.Sin(3.03 * ph) + 0.15 * (rnd.NextDouble() * 2 - 1));
            }
            LowPass(s, 600f);
            Normalize(s, 0.9f);
            return s;
        }

        // A cannon heard from far away: the crack is gone, only a low thump and the rolling echo remain.
        public static float[] DistantGun(int seed, float size)
        {
            var rnd = new Random(seed);
            size = Clamp01(size);
            var s = new float[(int)((1.4f + 1.4f * size) * Rate)];
            float f = Lerp(95f, 42f, size), brown = 0f;
            double ph = 0;
            for (int i = 0; i < s.Length; i++)
            {
                float t = (float)i / Rate;
                float atk = Math.Min(1f, t / 0.012f);
                float body = atk * (float)Math.Exp(-t * Lerp(9f, 4f, size));
                float tail = atk * (float)Math.Exp(-t * Lerp(3.2f, 1.6f, size));
                ph += 2 * Math.PI * f * (1f - 0.3f * Math.Min(1f, t * 2f)) / Rate;
                float w = (float)(rnd.NextDouble() * 2 - 1);
                brown = brown * 0.995f + w * 0.05f;
                s[i] = (float)Math.Sin(ph) * body + brown * 3f * (0.6f * body + 0.5f * tail);
            }
            foreach (var (at, gain) in new[] { (0.45f, 0.3f), (1.0f, 0.18f) }) // rolling echo off the sea and hills
            {
                int o = (int)(at * Rate);
                for (int i = s.Length - 1; i >= o; i--) s[i] += gain * s[i - o];
            }
            LowPass(s, Lerp(700f, 380f, size));
            Normalize(s, 1f);
            SoftClip(s, 1.8f);
            Normalize(s, 0.95f);
            return s;
        }

        // A short burst of rising bubbles.
        public static float[] Bubbles(int seed)
        {
            var rnd = new Random(seed);
            var s = new float[(int)(1.5f * Rate)];
            int n = 6 + rnd.Next(6);
            for (int b = 0; b < n; b++)
            {
                int o = (int)(rnd.NextDouble() * 1.2 * Rate);
                float f = 250f + 500f * (float)rnd.NextDouble(), amp = 0.4f + 0.6f * (float)rnd.NextDouble();
                double ph = 0;
                for (int i = 0; o + i < s.Length && i < 0.12f * Rate; i++)
                {
                    float t = (float)i / Rate;
                    ph += 2 * Math.PI * f * (1f + 4f * t) / Rate; // a bubble's pitch rises as it closes
                    s[o + i] += amp * (float)Math.Exp(-t * 35f) * (float)Math.Sin(ph);
                }
            }
            Normalize(s, 0.8f);
            return s;
        }

        public static float[] Ping()
        {
            var s = new float[(int)(3.2f * Rate)];
            foreach (var (at, gain) in new[] { (0f, 1f), (0.9f, 0.35f), (1.8f, 0.15f) })
            {
                int o = (int)(at * Rate);
                for (int i = 0; o + i < s.Length && i < 1.3f * Rate; i++)
                {
                    float t = (float)i / Rate;
                    float env = Math.Min(1f, t / 0.005f) * (float)Math.Exp(-t * 3.2f);
                    s[o + i] += gain * env * (float)Math.Sin(2 * Math.PI * 650.0 * t);
                }
            }
            Normalize(s, 0.8f);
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
