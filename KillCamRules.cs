namespace TTHPotateFX
{
    // Pure decision for the kill cam (no Unity), checked outside the game.
    public sealed class KillCamGate
    {
        private float lastShot = -1000f;

        public bool TryStart(float now, float cooldown, float distance, float range, bool enemy, bool visible, bool busy)
        {
            if (busy || !enemy || !visible || distance > range || now - lastShot < cooldown) return false;
            lastShot = now;
            return true;
        }
    }
}
