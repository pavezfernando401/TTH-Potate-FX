using System;
using BrilliantSkies.Core.Logger;
using BrilliantSkies.Core.Timing;
using BrilliantSkies.Modding;
using BrilliantSkies.Ui.Consoles;
using BrilliantSkies.Ui.Consoles.Examples;
using HarmonyLib;
using UnityEngine;

namespace TTHFerchoFX
{
    // Own mod folder; plugin.json depends on "To the Horizon" so it loads after it (the sounds and the guard use its code).
    public class FerchoPlugin : GamePlugin
    {
        public string name => "TTH Fercho FX";
        public Version version => new Version(1, 0, 0);

        public void OnLoad()
        {
            try
            {
                var harmony = new Harmony("com.fercho.tthfx");
                harmony.Patch(AccessTools.Method(typeof(OptionsMenuUi), "BuildInterface"),
                    postfix: new HarmonyMethod(AccessTools.Method(typeof(FerchoPlugin), nameof(AddMenu))));
                Guard.Install(harmony);
            }
            catch (Exception ex)
            {
                AdvLogger.LogError("TTH FERCHO FX - menu not added: " + ex.Message, (LogOptions)0);
            }
            GameEvents.StartEvent.RegWithEvent((Action)OnStart, false);
        }

        private static void AddMenu(ConsoleWindow __result)
        {
            __result?.AllScreens.Add(new FerchoScreen(__result, FerchoConfig.Get()));
        }

        private void OnStart()
        {
            GameEvents.StartEvent.UnregWithEvent((Action)OnStart);
            try
            {
                var go = new GameObject("TTH Fercho FX");
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.AddComponent<SoundsRunner>();
                go.AddComponent<KillCam>();
                go.AddComponent<Sky>();
                AdvLogger.LogInfo("TTH FERCHO FX - on: sounds, kill cam, sky, GPU guard, options menu", (LogOptions)0);
            }
            catch (Exception ex)
            {
                AdvLogger.LogError("TTH FERCHO FX - could not start: " + ex.Message, (LogOptions)0);
            }
        }

        public void OnSave() { }
    }
}
