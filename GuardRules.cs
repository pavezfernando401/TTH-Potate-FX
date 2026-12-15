namespace TTHPotateFX
{
    // Pure decision rules (no Unity), so they can be checked outside the game.
    public static class GuardRules
    {
        public const float SpikeMs = 150f;     // one frame this long, mostly waiting on the card = danger sign
        public const float SpikeWaitShare = 0.6f;
        public const float IgnoreAboveMs = 3000f; // loading screens, alt-tab: not a GPU problem
        public const float LogAboveMs = 100f;
        public const float HoldSeconds = 90f;

        public static bool IsGpuSpike(float frameMs, float waitMs)
        {
            return frameMs >= SpikeMs && frameMs <= IgnoreAboveMs && waitMs >= SpikeWaitShare * frameMs;
        }

        public static bool WorthLogging(float frameMs)
        {
            return frameMs >= LogAboveMs && frameMs <= IgnoreAboveMs;
        }

        // Lowest frame-budget level allowed: 2 after a GPU spike, 1 inside a storm, else no floor.
        public static int Floor(bool holdingAfterSpike, bool storm)
        {
            return holdingAfterSpike ? 2 : (storm ? 1 : 0);
        }
    }
}
