using System;

namespace TTHFerchoFX
{
    // Pure numbers for the sky effects (no Unity), checked outside the game. sunY = sine of the sun's elevation.
    public static class SkyRules
    {
        public const float WakeLife = 14f;   // s a glowing wake lasts
        public const float WakeMinSpeed = 2f; // m/s

        static float Smooth(float a, float b, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }

        // 0 by day, 1 at night (sun a few degrees under the horizon).
        public static float Night(float sunY) => Smooth(0.02f, -0.12f, sunY);

        // Faint pale moon by day, full at night.
        public static float MoonAlpha(float sunY) => 0.25f + 0.75f * Night(sunY);

        // Needs rain, and the sun up but lower than 42 degrees behind you.
        public static float Rainbow(float sunY, float rain, bool underwater)
        {
            if (underwater || sunY <= 0.02f) return 0f;
            return Smooth(0.08f, 0.35f, rain) * Smooth(0.02f, 0.1f, sunY) * (1f - Smooth(0.5f, 0.67f, sunY));
        }

        // Brightness of a wake patch of this age.
        public static float Wake(float age, float night)
        {
            if (age >= WakeLife || age < 0f) return 0f;
            float k = 1f - age / WakeLife;
            return night * k * k;
        }
    }
}
