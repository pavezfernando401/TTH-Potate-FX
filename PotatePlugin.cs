using System;
using BrilliantSkies.Core.Logger;
using BrilliantSkies.Core.Timing;
using BrilliantSkies.Modding;
using BrilliantSkies.Ui.Consoles;
using BrilliantSkies.Ui.Consoles.Examples;
using HarmonyLib;
using UnityEngine;

namespace TTHPotateFX
{
    // Own mod folder; plugin.json depends on "To the Horizon" so it loads after it (the sounds and the guard use its code).
    public class PotatePlugin : GamePlugin
    {
        public string name => "TTH Potate FX";
        public Version version => new Version(1, 0, 0);

        public void OnLoad()
        {
            try
            {
                var harmony = new Harmony("com.potate.tthfx");
                harmony.Patch(AccessTools.Method(typeof(OptionsMenuUi), "BuildInterface"),
                    postfix: new HarmonyMethod(AccessTools.Method(typeof(PotatePlugin), nameof(AddMenu))));
                Guard.Install(harmony);
                try { GunSounds.Install(harmony); }
                catch (Exception ex) { AdvLogger.LogError("TTH POTATE FX - gun sound patch failed: " + ex.Message, (LogOptions)0); }
                try { Shake.Install(harmony); }
                catch (Exception ex) { AdvLogger.LogError("TTH POTATE FX - camera shake patch failed: " + ex.Message, (LogOptions)0); }
                harmony.Patch(AccessTools.Method(typeof(ToTheHorizon.Clouds.TTH_Weather), "Sample"),
                    postfix: new HarmonyMethod(AccessTools.Method(typeof(Dev), nameof(Dev.WeatherPostfix))));
            }
            catch (Exception ex)
            {
                AdvLogger.LogError("TTH POTATE FX - a patch failed (menu or weather): " + ex.Message, (LogOptions)0);
            }
            GameEvents.StartEvent.RegWithEvent((Action)OnStart, false);
        }

        private static void AddMenu(ConsoleWindow __result)
        {
            __result?.AllScreens.Add(new PotateScreen(__result, PotateConfig.Get()));
        }

        private void OnStart()
        {
            GameEvents.StartEvent.UnregWithEvent((Action)OnStart);
            try
            {
                var go = new GameObject("TTH Potate FX");
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.AddComponent<SoundsRunner>();
                go.AddComponent<KillCam>();
                go.AddComponent<Sky>();
                go.AddComponent<EngineRange>();
                go.AddComponent<ShakeUndo>().shake = go.AddComponent<Shake>();
                AdvLogger.LogInfo("TTH POTATE FX - on: sounds, gunfire, shell whistles, underwater, engine range, camera shake, kill cam, sky, GPU guard, options menu", (LogOptions)0);
            }
            catch (Exception ex)
            {
                AdvLogger.LogError("TTH POTATE FX - could not start: " + ex.Message, (LogOptions)0);
            }
        }

        public void OnSave() { }
    }
}
