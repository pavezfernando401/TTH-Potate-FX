namespace TTHPotateFX
{
    public static class ShakeRules
    {
        // size is the game's explosion size (about its radius in metres).
        public static float Reach(float size) => 60f + 30f * size;
        public static float Kick(float size, float metres)
        {
            float k = 1f - metres / Reach(size);
            if (k <= 0f) return 0f;
            return System.Math.Min(1f, 0.15f + size / 10f) * k * k;
        }
        public const float Decay = 1.4f;   // trauma lost per second
        public const float MaxDegrees = 1.875f; // 25 % softer than the first version, by request
    }
}
