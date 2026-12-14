using System;
using System.Collections.Generic;
using System.Reflection;
using BrilliantSkies.Core.Logger;
using BrilliantSkies.PlayerProfiles;
using ToTheHorizon;
using ToTheHorizon.Clouds;
using ToTheHorizon.FFTWave;
using ToTheHorizon.Weather;
using UnityEngine;

namespace TTHFerchoFX
{
    public class SoundsRunner : MonoBehaviour
    {
        private struct Pending { public float at; public AudioClip clip; public float volume; public float pan; public float pitch; }

        private readonly List<Pending> pending = new List<Pending>();
        private readonly Dictionary<MainConstruct, BoomDetector> booms = new Dictionary<MainConstruct, BoomDetector>();
        private readonly List<MainConstruct> gone = new List<MainConstruct>();
        private AudioClip[] thunder; // index 0 = close crack ... last = far rumble
        private AudioClip[] boom;
        private AudioSource[] shots;
        private AudioSource wind, rain, surf;
        private readonly List<AudioLowPassFilter> filters = new List<AudioLowPassFilter>();
        private FieldInfo cloudsInstance, flashField, flashStormField;
        private float lastFlash;
        private int played;
        private System.Random rnd = new System.Random();

        public static SoundsRunner Instance;

        // Developer buttons: play right now, in front of the camera.
        public void TestThunder(bool far) => Queue(0f, thunder[far ? thunder.Length - 1 : 0], Master() * SoundRules.ThunderLevel * (far ? 0.6f : 1f), 0f, 1f);
        public void TestBoom() => Queue(0f, boom[rnd.Next(boom.Length)], Master() * SoundRules.BoomLevel, 0f, 1f);
        private static float Master() => 1f;

        private void Start()
        {
            Instance = this;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            thunder = new AudioClip[4];
            for (int i = 0; i < thunder.Length; i++)
                thunder[i] = Clip("tth_thunder" + i, SoundSynth.Thunder(100 + i, i / (float)(thunder.Length - 1)));
            boom = new[] { Clip("tth_boom0", SoundSynth.SonicBoom(7)), Clip("tth_boom1", SoundSynth.SonicBoom(8)) };

            shots = new AudioSource[4];
            for (int i = 0; i < shots.Length; i++) shots[i] = Source(null, false);
            wind = Source(Clip("tth_wind", SoundSynth.Loop(SoundSynth.Bed.Wind, 1, 14f)), true);
            rain = Source(Clip("tth_rain", SoundSynth.Loop(SoundSynth.Bed.Rain, 2, 10f)), true);
            surf = Source(Clip("tth_surf", SoundSynth.Loop(SoundSynth.Bed.Surf, 3, 13f)), true);

            cloudsInstance = typeof(TTH_CloudsSingleton).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
            flashField = typeof(TTH_CloudsSingleton).GetField("flash", BindingFlags.Instance | BindingFlags.NonPublic);
            flashStormField = typeof(TTH_CloudsSingleton).GetField("flashStorm", BindingFlags.Instance | BindingFlags.NonPublic);
            AdvLogger.LogInfo("TTH FERCHO FX - SOUNDS: on (thunder " + (flashField != null && flashStormField != null ? "hooked" : "NOT found")
                + ", sonic booms, wind/rain/surf); sounds made in " + sw.ElapsedMilliseconds + " ms", (LogOptions)0);
        }

        private AudioSource Source(AudioClip loop, bool looping)
        {
            // Each source on its own child so it can have its own low-pass filter.
            var child = new GameObject("src");
            child.transform.SetParent(transform, false);
            var s = child.AddComponent<AudioSource>();
            s.spatialBlend = 0f; // we pan and fade by distance ourselves
            s.playOnAwake = false;
            s.loop = looping;
            s.clip = loop;
            s.volume = 0f;
            var f = child.AddComponent<AudioLowPassFilter>();
            f.cutoffFrequency = 22000f;
            filters.Add(f);
            if (looping) s.Play();
            return s;
        }

        private static AudioClip Clip(string clipName, float[] samples)
        {
            var c = AudioClip.Create(clipName, samples.Length, 1, SoundSynth.Rate, false);
            c.SetData(samples, 0);
            return c;
        }

        private void Update()
        {
            try
            {
                Camera cam = Camera.main;
                if (cam == null) { SetAmbience(0f, 0f, 0f, 0f); return; }
                Vector3 camPos = cam.transform.position;
                Vector3 origin = TTH_Main.Origin;
                float altitude = camPos.y - origin.y;
                FerchoConfig.Data cfg = FerchoConfig.Get().D;
                // The game already scales every sound by its effects volume (AudioListener.volume); do not apply it twice.
                float master = cfg.SoundsOn ? 1f : 0f;
                bool paused = Time.timeScale <= 0f;

                // Under the sea everything is muffled.
                float cutoff = altitude < 0f ? 700f : 22000f;
                foreach (var f in filters) f.cutoffFrequency = cutoff;

                float storm = TTH_Weather.Towers; // storm clouds: louder wind and heavier rain on top of the plain rain bed
                SetAmbience(paused ? 0f : master,
                    cfg.WindVolume * SoundRules.Wind(TTH_Sea.WindSpeed, altitude) * (1f + 1.5f * storm),
                    cfg.RainVolume * SoundRules.Rain(TTH_Weather.Rain, altitude) * (1f + 0.7f * storm),
                    cfg.SurfVolume * SoundRules.Surf(TTH_Sea.SeaHs, altitude));
                if (paused || master <= 0f) return;

                ListenForLightning(camPos, origin, cam.transform.right, master * cfg.ThunderVolume);
                ListenForBooms(camPos, cam.transform.right, master * cfg.BoomVolume);
                PlayDue();
            }
            catch (Exception ex)
            {
                if (played++ < 3) AdvLogger.LogError("TTH FERCHO FX - SOUNDS: " + ex.GetType().Name + ": " + ex.Message, (LogOptions)0);
            }
        }

        private void SetAmbience(float master, float w, float r, float s)
        {
            float k = Mathf.Clamp01(Time.unscaledDeltaTime * 0.8f); // ~1 s glide
            wind.volume = Mathf.Lerp(wind.volume, Mathf.Clamp01(master * SoundRules.WindLevel * w), k);
            rain.volume = Mathf.Lerp(rain.volume, Mathf.Clamp01(master * SoundRules.RainLevel * r), k);
            surf.volume = Mathf.Lerp(surf.volume, Mathf.Clamp01(master * SoundRules.SurfLevel * s), k);
        }

        private void ListenForLightning(Vector3 camPos, Vector3 origin, Vector3 right, float master)
        {
            object clouds = cloudsInstance?.GetValue(null);
            if (clouds == null || flashField == null || flashStormField == null) return;
            float flash = (float)flashField.GetValue(clouds);
            bool newFlash = flash > lastFlash + 0.5f;
            lastFlash = flash;
            if (!newFlash) return;

            int id = (int)(float)flashStormField.GetValue(clouds);
            for (int i = 0; i < TTH_WeatherDriver.DrawnCount; i++)
            {
                StormCell c = TTH_WeatherDriver.Drawn[i];
                if (c.Id != id) continue;
                // Storm cells live in weather space: frame position minus the frame's origin.
                Vector3 strike = new Vector3(c.X, 0.5f * (c.Base + c.Top), c.Z) + origin;
                Vector3 to = strike - camPos;
                float d = to.magnitude;
                float vol = SoundRules.ThunderVolume(d);
                if (vol <= 0.01f) return;
                int pick = Mathf.Clamp(Mathf.RoundToInt(SoundRules.ThunderFarness(d) * (thunder.Length - 1)), 0, thunder.Length - 1);
                Queue(SoundRules.Delay(d), thunder[pick], master * SoundRules.ThunderLevel * vol,
                    Vector3.Dot(to.normalized, right), 0.85f + 0.25f * (float)rnd.NextDouble());
                return;
            }
        }

        private void ListenForBooms(Vector3 camPos, Vector3 right, float master)
        {
            var list = StaticConstructablesManager.Constructables;
            float now = Time.time;
            gone.Clear();
            foreach (var key in booms.Keys)
                if (key == null || ((AllConstruct)key).Destroyed) gone.Add(key);
            foreach (var key in gone) booms.Remove(key);
            if (list == null) return;

            for (int i = 0; i < list.Count; i++)
            {
                MainConstruct mc = list[i];
                if (mc == null || ((AllConstruct)mc).Destroyed) continue;
                Transform t = ((AllConstruct)mc).myTransform;
                if (t == null) continue;
                Vector3 to = t.position - camPos;
                float d = to.magnitude;
                float speed = ((AllConstruct)mc).Velocity.magnitude;
                if (!booms.TryGetValue(mc, out var det))
                {
                    if (speed < SoundRules.BoomSpeed * 0.8f) continue; // only watch fast ones
                    det = new BoomDetector();
                    booms.Add(mc, det);
                }
                if (det.Update(d, speed, now))
                    Queue(0f, boom[rnd.Next(boom.Length)], master * SoundRules.BoomLevel * SoundRules.BoomVolume(d),
                        Vector3.Dot(to.normalized, right), 0.95f + 0.1f * (float)rnd.NextDouble());
            }
        }

        private void Queue(float delay, AudioClip clip, float volume, float pan, float pitch)
        {
            if (pending.Count >= 12) return;
            pending.Add(new Pending { at = Time.time + delay, clip = clip, volume = volume, pan = Mathf.Clamp(pan, -1f, 1f) * 0.8f, pitch = pitch });
        }

        private void PlayDue()
        {
            float now = Time.time;
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].at > now) continue;
                AudioSource free = null;
                foreach (var s in shots) if (!s.isPlaying) { free = s; break; }
                if (free == null) free = shots[0];
                free.clip = pending[i].clip;
                free.volume = Mathf.Clamp01(pending[i].volume);
                free.panStereo = pending[i].pan;
                free.pitch = pending[i].pitch;
                free.Play();
                pending.RemoveAt(i);
            }
        }
    }
}
