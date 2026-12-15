using System;
using System.Collections.Generic;
using BrilliantSkies.Core.Logger;
using BrilliantSkies.Ftd.Avatar;
using BrilliantSkies.Ftd.Cameras;
using ToTheHorizon.Photo;
using UnityEngine;

namespace TTHPotateFX
{
    public class KillCam : MonoBehaviour
    {
        private const float ScanEvery = 0.5f; // s; a few dozen vehicles, costs microseconds

        private sealed class Watched { public Vector3 pos; public bool enemy; public bool seen; }

        private readonly Dictionary<MainConstruct, Watched> alive = new Dictionary<MainConstruct, Watched>();
        private readonly List<MainConstruct> lost = new List<MainConstruct>();
        private readonly KillCamGate gate = new KillCamGate();
        private float nextScan;
        private int errors;

        // Running shot.
        private OrbitMode mode;
        private Transform anchor;
        private GameObject slowToken;
        private MainConstruct target;
        private Vector3 centre;
        private float radius, angle, endsAt;

        public static KillCam Instance;
        private void Awake() => Instance = this;

        // Developer button: shot on the nearest vehicle, any team, no cooldown.
        public void TestShot() => testAt = Time.unscaledTime + 2f; // time to close the menu first

        private float testAt = -1f, startedAt;

        private void RunTest()
        {
            testAt = -1f;
            if (mode != null) return;
            Camera cam = Camera.main;
            var list = StaticConstructablesManager.Constructables;
            if (cam == null || list == null) return;
            MainConstruct best = null; float bestD = float.MaxValue;
            foreach (var mc in list)
            {
                if (mc == null || ((AllConstruct)mc).Destroyed || ((AllConstruct)mc).myTransform == null) continue;
                float d = Vector3.Distance(cam.transform.position, ((AllConstruct)mc).myTransform.position);
                if (d < bestD) { bestD = d; best = mc; }
            }
            if (best != null) StartShot(best, ((AllConstruct)best).myTransform.position, cam, bestD, PotateConfig.Get().D);
        }

        private void Update()
        {
            try
            {
                if (testAt > 0f && Time.unscaledTime >= testAt) RunTest();
                if (mode != null) { RunShot(); return; }
                if (Time.unscaledTime < nextScan) return;
                nextScan = Time.unscaledTime + ScanEvery;
                Scan();
            }
            catch (Exception ex)
            {
                if (errors++ < 3) AdvLogger.LogError("TTH POTATE FX - KILL CAM: " + ex.GetType().Name + ": " + ex.Message, (LogOptions)0);
                EndShot();
            }
        }

        private void Scan()
        {
            var list = StaticConstructablesManager.Constructables;
            if (list == null) return;
            var cfg = PotateConfig.Get().D;
            Camera cam = Camera.main;
            foreach (var w in alive.Values) w.seen = false;

            for (int i = 0; i < list.Count; i++)
            {
                MainConstruct mc = list[i];
                if (mc == null) continue;
                bool dead = ((AllConstruct)mc).Destroyed || mc.State == enumConstructableState.dead || mc.State == enumConstructableState.scrapping;
                if (dead)
                {
                    if (alive.TryGetValue(mc, out var was)) { alive.Remove(mc); Died(mc, was, cfg, cam); }
                    continue;
                }
                Transform t = ((AllConstruct)mc).myTransform;
                if (t == null) continue;
                if (!alive.TryGetValue(mc, out var w))
                {
                    w = new Watched();
                    alive.Add(mc, w);
                }
                w.pos = t.position;
                w.enemy = mc.GetTeam() != GAME_STATE.MyTeam;
                w.seen = true;
            }

            // Vanished from the list without a dead state (blown apart at once).
            lost.Clear();
            foreach (var kv in alive) if (!kv.Value.seen) lost.Add(kv.Key);
            bool massRemoval = lost.Count > 3; // map change or loading, not a kill
            foreach (var mc in lost) { var w = alive[mc]; alive.Remove(mc); if (!massRemoval) Died(null, w, cfg, cam); }
        }

        private void Died(MainConstruct mc, Watched w, PotateConfig.Data cfg, Camera cam)
        {
            if (cam == null) return;
            Vector3 v = cam.WorldToViewportPoint(w.pos);
            bool visible = v.z > 0f && v.x > -0.05f && v.x < 1.05f && v.y > -0.05f && v.y < 1.05f;
            float d = Vector3.Distance(cam.transform.position, w.pos);
            if (!gate.TryStart(Time.unscaledTime, cfg.KillCamCooldown, d, cfg.KillCamRange, w.enemy, visible, Busy(cfg)))
                return;
            StartShot(mc, w.pos, cam, d, cfg);
        }

        private static bool Busy(PotateConfig.Data cfg)
        {
            if (!cfg.KillCamOn || Time.timeScale <= 0f) return true;
            if (TTH_VideoMode.Active || TTH_PhotoMode.Active) return true;
            var ui = ClientInterface.GetInterface();
            var build = ui?.Get_I_All_cBuild();
            if (build != null && (build.IsActive() || build.IsActiveInventory())) return true;
            var cm = CameraManager.GetSingleton();
            return cm == null || cm.CamControl == null;
        }

        private void StartShot(MainConstruct mc, Vector3 pos, Camera cam, float dist, PotateConfig.Data cfg)
        {
            target = mc;
            centre = pos;
            radius = Mathf.Clamp(dist * 0.35f, 60f, 220f);
            Vector3 from = cam.transform.position - pos;
            angle = Mathf.Atan2(from.z, from.x);
            endsAt = Time.unscaledTime + cfg.KillCamSeconds;
            startedAt = Time.unscaledTime;

            var go = new GameObject("Potate KillCam");
            anchor = go.transform;
            PlaceAnchor();
            mode = new OrbitMode(anchor);
            CameraManager.GetSingleton().CamControl.AddCameraMode(mode);

            if (cfg.KillCamSlowMotion)
            {
                // The game's own slow motion, timed in game seconds: at 1/3 speed 0.4x lasts about the whole shot in real time.
                // It ramps down, holds and ramps back, and ends early if the token goes.
                slowToken = new GameObject("Potate SlowMo");
                GameSpeedManager.Instance.TimeSpeedChange(new SlowDownTime(0.4f * cfg.KillCamSeconds, 3f, 0.15f, 0.6f, slowToken.transform));
            }
            AdvLogger.LogInfo("TTH POTATE FX - KILL CAM: enemy down " + dist.ToString("0") + " m away", (LogOptions)128);
        }

        private void RunShot()
        {
            var cm = CameraManager.GetSingleton();
            bool stillOurs = cm != null && cm.CamControl != null && cm.CamControl.CurrentMode == mode;
            bool cancel = Input.anyKeyDown && Time.unscaledTime - startedAt > 0.5f;
            if (!stillOurs || Time.unscaledTime >= endsAt || cancel) { EndShot(); return; }

            if (target != null && !((AllConstruct)target).Destroyed && ((AllConstruct)target).myTransform != null)
                centre = Vector3.Lerp(centre, ((AllConstruct)target).myTransform.position, 0.2f);
            angle += 0.35f * Time.unscaledDeltaTime; // ~20 degrees a second, smooth even in slow motion
            PlaceAnchor();
        }

        private void PlaceAnchor()
        {
            Vector3 p = centre + new Vector3(Mathf.Cos(angle) * radius, radius * 0.35f, Mathf.Sin(angle) * radius);
            anchor.SetPositionAndRotation(p, Quaternion.LookRotation(centre - p, Vector3.up));
        }

        private void EndShot()
        {
            if (mode != null) mode.valid = false; // the game pops it and returns to the camera you had
            mode = null;
            target = null;
            if (slowToken != null) Destroy(slowToken);
            slowToken = null;
            if (anchor != null) Destroy(anchor.gameObject, 1f); // let the game's smooth exit finish first
            anchor = null;
        }

        private void OnDestroy() => EndShot();

        private sealed class OrbitMode : ICameraMode
        {
            private readonly Transform anchor;
            public bool valid = true;

            public OrbitMode(Transform anchor) { this.anchor = anchor; }

            public bool Valid => valid && anchor != null;
            public bool SmoothEntrance => true;
            public bool SmoothExit => true;
            public Transform Transform => anchor;
            public Vector3 BasePosition { get => anchor != null ? anchor.position : Vector3.zero; set { } }
            public Vector3 LocalPositionRelativeToTransform => Vector3.zero;
            public Quaternion LocalRotationRelativeToTransform => Quaternion.identity;
            public void Enter(ICameraMode previousMode) { }
            public void Exit() { valid = false; }
            public void Supersede(ICameraMode nextMode) { }
            public void Reenter() { }
            public void LateUpdateFromCamControllerWhenActive() { }
        }
    }
}
