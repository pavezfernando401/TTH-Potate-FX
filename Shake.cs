using System.Collections.Generic;
using BrilliantSkies.Core.Logger;
using BrilliantSkies.Effects.Explosions;
using BrilliantSkies.Ftd.Cameras;
using HarmonyLib;
using UnityEngine;

namespace TTHFerchoFX
{
    // Explosions near the camera add "trauma"; the camera turns a little by trauma squared, so small hits
    // barely move it and big close ones jolt it. Applied after the game places the camera, undone before
    // it does so next frame, so it never drifts the view.
    [DefaultExecutionOrder(10000)]
    public class Shake : MonoBehaviour
    {
        private static readonly object gate = new object();
        private static readonly List<(float size, Vector3 pos)> hits = new List<(float, Vector3)>();
        private static float testAt = -1f;
        private float trauma;
        private readonly List<(Transform t, Quaternion q)> applied = new List<(Transform, Quaternion)>();

        public static void Install(Harmony h)
        {
            var m = AccessTools.Method(typeof(ExplosionVisualiser), nameof(ExplosionVisualiser.MakeExplosion));
            h.Patch(m, postfix: new HarmonyMethod(typeof(Shake), nameof(OnExplosion)));
        }

        public static void Test() => testAt = Time.unscaledTime + 2f;

        private static void OnExplosion(float size, Vector3 gameWorldPosition)
        {
            lock (gate) if (hits.Count < 64) hits.Add((size, gameWorldPosition));
        }

        // Runs before the game moves the camera: take our turn back out.
        public void Undo()
        {
            foreach (var (t, q) in applied) if (t != null) t.rotation = t.rotation * Quaternion.Inverse(q);
            applied.Clear();
        }

        private void LateUpdate()
        {
            Undo();
            var cfg = FerchoConfig.Get().D;
            Camera cam = Camera.main;
            lock (gate)
            {
                if (cam != null && cfg.ShakeOn)
                    foreach (var (size, pos) in hits)
                        trauma += cfg.ShakeStrength * ShakeRules.Kick(size, Vector3.Distance(pos, cam.transform.position));
                hits.Clear();
            }
            if (testAt > 0f && Time.unscaledTime >= testAt) { testAt = -1f; trauma += 0.9f; }
            trauma = Mathf.Clamp01(trauma - ShakeRules.Decay * Time.unscaledDeltaTime);
            if (trauma <= 0f || cam == null || Time.timeScale <= 0f) return;

            float a = ShakeRules.MaxDegrees * trauma * trauma, t = Time.unscaledTime * 22f;
            Quaternion q = Quaternion.Euler(a * (Mathf.PerlinNoise(t, 0.1f) * 2f - 1f),
                                            a * (Mathf.PerlinNoise(0.2f, t) * 2f - 1f),
                                            0.6f * a * (Mathf.PerlinNoise(t, t * 0.7f) * 2f - 1f));
            var cm = CameraManager.GetSingleton();
            Turn(cam.transform, q);
            if (cm != null && cm.backgroundCamera != null && !cm.backgroundCamera.transform.IsChildOf(cam.transform))
                Turn(cm.backgroundCamera.transform, q);
        }

        private void Turn(Transform t, Quaternion q)
        {
            t.rotation = t.rotation * q;
            applied.Add((t, q));
        }
    }

    [DefaultExecutionOrder(-10000)]
    public class ShakeUndo : MonoBehaviour
    {
        public Shake shake;
        private void Update() { if (shake != null) shake.Undo(); }
    }
}
