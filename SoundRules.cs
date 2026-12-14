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
        public const float RainLevel = 0.15f;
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
