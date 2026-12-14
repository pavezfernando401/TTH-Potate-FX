using System;
using System.Reflection;
using BrilliantSkies.Core.Logger;
using HarmonyLib;
using ToTheHorizon;
using ToTheHorizon.Perf;
using ToTheHorizon.Photo;
using UnityEngine;

namespace TTHFerchoFX
{
    public static class Guard
    {
        public static void Install(Harmony harmony)
        {
            try
            {
                var tick = AccessTools.Method(typeof(TTH_FrameBudget), "Tick");
                harmony.Patch(tick, postfix: new HarmonyMethod(AccessTools.Method(typeof(Guard), nameof(Postfix))));
                AdvLogger.LogInfo("TTH FERCHO FX - GPU GUARD: on (GPU spike >= " + GuardRules.SpikeMs + " ms -> budget level 2 for "
                    + GuardRules.HoldSeconds + " s; storm -> level 1 at least)", (LogOptions)0);
            }
            catch (Exception ex)
            {
                AdvLogger.LogError("TTH FERCHO FX - GPU GUARD: could not hook TTH_FrameBudget.Tick, guard off: " + ex.Message, (LogOptions)0);
            }
        }
        private static readonly FieldInfo fastSince = AccessTools.Field(typeof(TTH_FrameBudget), "fastSince");
        private static float holdUntil = -1f;
        private static float pendingMs; // a long frame whose card wait may only show up next frame
        private static int lastFloor;
        private static int logged;

        public static void Postfix(TTH_MConfig cfg)
        {
            try
            {
                float frameMs = Time.unscaledDeltaTime * 1000f;
                float waitMs = TTH_FrameClock.LastWaitMs;
                float now = Time.unscaledTime;

                if (GuardRules.WorthLogging(frameMs))
                    Log("frame " + frameMs.ToString("0") + " ms (card wait " + waitMs.ToString("0") + " ms)");

                if (cfg == null || !cfg.FrameBudget || TTH_GpuCheck.Running || TTH_PhotoMode.Active)
                {
                    lastFloor = 0;
                    return;
                }

                bool spike = GuardRules.IsGpuSpike(frameMs, waitMs) || GuardRules.IsGpuSpike(pendingMs, waitMs);
                pendingMs = (frameMs >= GuardRules.SpikeMs && !spike) ? frameMs : 0f;
                if (spike)
                {
                    if (now >= holdUntil)
                        Log("GPU spike, frame budget held at level 2 for " + GuardRules.HoldSeconds + " s");
                    holdUntil = now + GuardRules.HoldSeconds;
                }

                int floor = GuardRules.Floor(now < holdUntil, TTH_FrameBudget.StormMode);
                if (floor != lastFloor && floor > 0)
                    Log("floor level " + floor + (floor == 1 ? " (storm in view)" : " (after GPU spike)"));
                lastFloor = floor;
                if (floor == 0)
                    return;

                if (TTH_FrameBudget.Level < floor)
                    TTH_FrameBudget.Level = floor;
                if (TTH_FrameBudget.Level == floor && fastSince != null)
                    fastSince.SetValue(null, -1f); // keeps TTH from stepping down below the floor
            }
            catch (Exception)
            {
            }
        }

        private static void Log(string text)
        {
            if (logged >= 60) return;
            logged++;
            AdvLogger.LogInfo("TTH FERCHO FX - GPU GUARD: " + text, (LogOptions)128);
        }
    }
}
