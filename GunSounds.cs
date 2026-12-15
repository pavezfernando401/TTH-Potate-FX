using System;
using System.Collections.Generic;
using BrilliantSkies.Effects.GunSounds;
using BrilliantSkies.Effects.SoundSystem;
using BrilliantSkies.Ftd.Game.Pools;
using HarmonyLib;
using UnityEngine;

namespace TTHPotateFX
{
    // Gunfire: deeper by calibre close up (the game's own sound, re-pitched), and a distant thump far away
    // where the game no longer plays anything.
    public static class GunSounds
    {
        public struct Shot { public Vector3 pos; public float mm; }
        private static readonly object gate = new object();
        public static readonly List<Shot> Fired = new List<Shot>();
        [ThreadStatic] private static float pitch;

        public static void Install(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(GunSoundSystem), nameof(GunSoundSystem.PlaySound)),
                prefix: new HarmonyMethod(typeof(GunSounds), nameof(GunPrefix)), postfix: new HarmonyMethod(typeof(GunSounds), nameof(GunPostfix)));
            h.Patch(AccessTools.Method(typeof(AdvSoundManager), nameof(AdvSoundManager.PlaySound)),
                prefix: new HarmonyMethod(typeof(GunSounds), nameof(RequestPrefix)));
            h.Patch(AccessTools.Method(typeof(PooledCramProjectile), nameof(PooledCramProjectile.ActivateHere)),
                postfix: new HarmonyMethod(typeof(GunSounds), nameof(CramPostfix)));
        }

        private static void GunPrefix(Vector3 gameWorldPosition, float gaugeMeters)
        {
            float mm = gaugeMeters * 1000f;
            pitch = PotateConfig.Get().D.DeeperGuns ? SoundRules.GunPitch(mm) : 1f;
            Add(gameWorldPosition, mm);
        }

        private static void GunPostfix() => pitch = 0f;

        // Only while GunSoundSystem is playing: that request is the gun's own sound.
        private static void RequestPrefix(SoundRequest request)
        {
            if (pitch > 0f && request != null) request.Pitch *= pitch;
        }

        private static void CramPostfix(Vector3 position, float diameter) => Add(position, diameter * 1000f);

        private static void Add(Vector3 pos, float mm)
        {
            lock (gate) if (Fired.Count < 64) Fired.Add(new Shot { pos = pos, mm = mm });
        }

        public static void Take(List<Shot> into)
        {
            lock (gate) { into.AddRange(Fired); Fired.Clear(); }
        }
    }
}
