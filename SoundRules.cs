namespace TTHFerchoFX
{
    // Tuning knobs and pure decisions (no Unity), checked outside the game.
    public static class SoundRules
    {
        public const float SpeedOfSound = 343f;     // m/s
        public const float ThunderMaxRange = 25000f; // farther flashes stay silent
        public const float BoomSpeed = 125f;         // game-feel, not physics: FtD aircraft rarely reach 340 m/s
        public const float BoomRange = 3000f;        // closest pass nearer than this is heard
        public const float BoomCooldown = 6f;        // s per vehicle

        // Loudness of each layer (times the game's own "Sound volume").
        public const float ThunderLevel = 1.0f;
        public const float BoomLevel = 1.0f;
        public const float WindLevel = 0.60f;
        public const float RainLevel = 0.12f;
        public const float SurfLevel = 0.55f;

        public static float Delay(float metres) => metres / SpeedOfSound;

        public static float ThunderVolume(float metres)
        {
            if (metres >= ThunderMaxRange) return 0f;
            float v = 1f / (1f + System.Math.Max(0f, metres - 1500f) / 6000f);
            float edge = SoundSynth.Clamp01((ThunderMaxRange - metres) / 5000f); // fade out over the last 5 km
            return v * edge;
        }

        public static float ThunderFarness(float metres) => SoundSynth.Clamp01((metres - 500f) / 12000f);

        public static float BoomVolume(float metres) => 1f / (1f + metres / 1500f);

        // Shell whistles come in 10 calibre steps: 0-50 mm, 50-100 mm, ... 450-500 mm and up.
        public const int WhistleSizes = 10;
        public static int WhistleBucket(float diameterMetres) => Clamp((int)(diameterMetres * 1000f / 50f), 0, WhistleSizes - 1);
        // A shell is heard if it passes closer than this; bigger shells from further away.
        public static float WhistleRange(int bucket) => 25f + 12f * bucket;
        // Moderate: small calibres a quiet zip, 500 mm clearly louder; fades with the miss distance.
        public static float WhistleVolume(int bucket, float miss)
        {
            float k = 1f - miss / WhistleRange(bucket);
            return k <= 0f ? 0f : (0.22f + 0.055f * bucket) * (float)System.Math.Pow(k, 1.3);
        }
        public const float CramRange = 120f;

        // Gunfire. The game picks a clip per calibre but plays them at about the same pitch; we lower it
        // with the calibre: 50 mm and under unchanged, 500 mm about a fifth deeper.
        public static float GunPitch(float mm) => 1f - 0.22f * Clamp01f((mm - 50f) / 450f);
        // Where the game stops playing a gun (its volume check: MinDistance / d < 0.03).
        public static float GameGunReach(float mm) => (5f + 2f * GameGunStep(mm)) / 0.03f;
        private static int GameGunStep(float mm) => mm < 40f ? 0 : Clamp((int)((mm - 40f) / 23f) + 1, 1, 20);
        // Our distant layer: rises as the game's sound fades out, heard to 1.5 km (small) .. 6 km (500 mm).
        public static float FarGunRange(float mm) => 1500f + 9f * System.Math.Min(mm, 500f);
        public static float FarGunVolume(float mm, float metres)
        {
            float k = 1f - metres / FarGunRange(mm);
            if (k <= 0f) return 0f;
            float fadeIn = Clamp01f(metres / GameGunReach(mm));
            return (0.3f + 0.5f * Clamp01f(mm / 500f)) * fadeIn * k * k;
        }
        public const int FarGunSizes = 5;
        public static int FarGunSize(float mm) => Clamp((int)(Clamp01f(mm / 500f) * (FarGunSizes - 1) + 0.5f), 0, FarGunSizes - 1);
        private static float Clamp01f(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);

        // Ambience targets, 0..1. altitude = camera height over the sea in metres.
        public static float Wind(float windSpeed, float altitude)
        {
            float w = SoundSynth.Clamp01((windSpeed - 2f) / 18f);
            return w * (0.55f + 0.45f * SoundSynth.Clamp01(altitude / 600f));
        }

        public static float Rain(float rain, float altitude) =>
            SoundSynth.Clamp01(rain) * (1f - 0.6f * SoundSynth.Clamp01(altitude / 1500f));

        public static float Surf(float waveHeight, float altitude) =>
            SoundSynth.Clamp01(0.15f + waveHeight / 5f) * (1f - SoundSynth.Clamp01(altitude / 250f));
    }

    // Fires once when a supersonic vehicle passes its closest point to the listener.
    public sealed class BoomDetector
    {
        private float prevDist = -1f;
        private bool approaching;
        private float lastBoom = -1000f;

        public bool Update(float dist, float speed, float now)
        {
            bool fire = false;
            if (prevDist >= 0f)
            {
                if (dist < prevDist) approaching = true;
                else if (approaching && dist > prevDist)
                {
                    fire = speed >= SoundRules.BoomSpeed && prevDist < SoundRules.BoomRange
                           && now - lastBoom > SoundRules.BoomCooldown;
                    if (fire) lastBoom = now;
                    approaching = false;
                }
            }
            prevDist = dist;
            return fire;
        }
    }
}
