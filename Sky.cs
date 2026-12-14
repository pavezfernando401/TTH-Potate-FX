using System;
using System.Collections.Generic;
using BrilliantSkies.Core.Logger;
using BrilliantSkies.Environments;
using BrilliantSkies.Ftd.Cameras;
using ToTheHorizon;
using ToTheHorizon.Clouds;
using UnityEngine;
using UnityEngine.Rendering;

namespace TTHFerchoFX
{
    // Moon, rainbow and glowing wakes, drawn with procedural meshes (no textures) through command buffers
    // on the main camera: moon and rainbow right after the sky so To the Horizon's clouds still cover them,
    // wakes before the image effects so they bloom.
    public class Sky : MonoBehaviour
    {
        private bool logged;

        private const float MoonRadiusDeg = 1.6f; // bigger than the real 0.26 degrees, reads well on screen
        private const int MaxPoints = 70;      // per wake, one every 0.2 s = 14 s
        private const float SampleEvery = 0.2f;
        // To the Horizon's cloud pass (AfterImageEffectsOpaque) repaints the whole sky, so anything drawn before it is lost.
        // Moon and rainbow go after it, before the transparent sea (which then hides what is under the horizon);
        // wakes go right after the sea.
        private const CameraEvent SkyEvent = CameraEvent.BeforeForwardAlpha;
        private const CameraEvent SeaEvent = CameraEvent.AfterForwardAlpha;

        private sealed class Trail { public Vector3[] p = new Vector3[MaxPoints]; public float[] t = new float[MaxPoints]; public int n; public float seen; }

        private Camera cam;
        private CommandBuffer skyCmd, seaCmd;
        private Material blend, additive, rainbowMat, reflectMat;
        private Mesh moon, rainbow, wakes, path;
        private Vector3 moonDir;
        private float moonLight;
        private readonly Dictionary<MainConstruct, Trail> trails = new Dictionary<MainConstruct, Trail>();
        private readonly List<MainConstruct> drop = new List<MainConstruct>();
        private readonly List<Vector3> v = new List<Vector3>();
        private readonly List<Color> c = new List<Color>();
        private readonly List<int> tri = new List<int>();
        private float nextSample;
        private int errors;

        private void Start()
        {
            Shader sh = Shader.Find("Hidden/Internal-Colored");
            if (sh == null) { AdvLogger.LogError("TTH FERCHO FX - SKY: no shader, sky effects off", (LogOptions)0); enabled = false; return; }
            blend = NewMat(sh, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha);
            additive = NewMat(sh, BlendMode.One, BlendMode.One);
            rainbowMat = NewMat(sh, BlendMode.One, BlendMode.One);
            reflectMat = NewMat(sh, BlendMode.One, BlendMode.One);
            path = BuildPath();
            moon = BuildMoon();
            rainbow = BuildRainbow();
            wakes = new Mesh { name = "Fercho Wakes" };
            wakes.MarkDynamic();
            skyCmd = new CommandBuffer { name = "Fercho Moon+Rainbow" };
            seaCmd = new CommandBuffer { name = "Fercho Glowing Sea" };
            Camera.onPreCull += Draw;
        }

        private static Material NewMat(Shader sh, BlendMode src, BlendMode dst)
        {
            var m = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            m.SetInt("_SrcBlend", (int)src);
            m.SetInt("_DstBlend", (int)dst);
            m.SetInt("_Cull", (int)CullMode.Off);
            m.SetInt("_ZWrite", 0);
            m.SetInt("_ZTest", (int)CompareFunction.LessEqual);
            return m;
        }

        private void Update()
        {
            try
            {
                // Same camera To the Horizon draws its clouds on.
                var cm = CameraManager.GetSingleton();
                Camera main = cm != null && cm.foregroundCamera != null ? cm.foregroundCamera : Camera.main;
                if (main != cam) { Detach(); cam = main; if (cam != null) { cam.AddCommandBuffer(SkyEvent, skyCmd); cam.AddCommandBuffer(SeaEvent, seaCmd); } }
                if (Time.time >= nextSample) { nextSample = Time.time + SampleEvery; SampleWakes(); }
            }
            catch (Exception ex) { Fail(ex); }
        }

        private void Draw(Camera which)
        {
            if (which != cam || cam == null) return;
            try
            {
                skyCmd.Clear();
                seaCmd.Clear();
                var cfg = FerchoConfig.Get().D;
                // The game's real sun, the same one To the Horizon reads; RenderSettings.sun is not it.
                // Never touch Instance before the game has made it: the getter creates it, too early, and the game then
                // throws in FtdEnvironmentManager.GatherDataAndUpdateUs every frame (big FPS loss).
                Transform sunT = FtdEnvironmentManager.Exists ? FtdEnvironmentManager.Instance.Sky?.Sun?.Transform : null;
                if (!logged && sunT != null)
                {
                    logged = true;
                    AdvLogger.LogInfo("TTH FERCHO FX - SKY: drawing on " + cam.name + " (far " + cam.farClipPlane.ToString("0") + " m), sun "
                        + (sunT != null ? "found" : "MISSING"), (LogOptions)0);
                }
                if (sunT == null) return;
                Vector3 toSun = -sunT.forward;
                float sunY = toSun.y;
                Vector3 camPos = cam.transform.position;
                float d = SkyDistance(cam);
                bool underwater = camPos.y < TTH_Main.Origin.y;

                moonLight = 0f;
                if (cfg.MoonOn && !underwater)
                {
                    // Opposite the sun, tilted so it rides a bit higher than the sun did.
                    Vector3 dir = (Quaternion.AngleAxis(25f, Vector3.Cross(toSun, Vector3.up).normalized) * -toSun).normalized;
                    if (Dev.ForceNight && dir.y < 0.3f) { dir.y = Mathf.Abs(dir.y) + 0.3f; dir.Normalize(); } // daytime test: lift it into view
                    if (dir.y > -0.05f)
                    {
                        // ponytail: drawn over the clouds, so cloud cover only dims it; reading TTH's cloud buffer would hide it properly.
                        float a = (Dev.ForceNight ? 1f : SkyRules.MoonAlpha(sunY)) * (1f - 0.85f * TTH_Weather.Coverage);
                        blend.color = new Color(1.7f, 1.7f, 1.75f, a); // HDR boost so tonemapping leaves it bright
                        float s = d * Mathf.Tan(MoonRadiusDeg * Mathf.Deg2Rad);
                        skyCmd.DrawMesh(moon, Matrix4x4.TRS(camPos + dir * d, Quaternion.LookRotation(dir), Vector3.one * s), blend);
                        moonDir = dir; moonLight = a;
                    }
                }

                if (cfg.RainbowOn && sunY > 0.02f) // never at night, forced or not
                {
                    float k = (Dev.ForceRainbow ? 1f : SkyRules.Rainbow(sunY, TTH_Weather.Rain, underwater)) * 0.45f;
                    if (k > 0.001f)
                    {
                        rainbowMat.color = new Color(k, k, k, 1f);
                        Vector3 anti = -toSun;
                        if (Dev.ForceRainbow && anti.y < -0.34f) // sun too high for a visible bow: pretend it sits 20 degrees up
                        {
                            Vector3 flat = new Vector3(anti.x, 0f, anti.z);
                            flat = flat.sqrMagnitude > 1e-4f ? flat.normalized : cam.transform.forward;
                            anti = (flat * 0.94f + Vector3.down * 0.34f).normalized;
                        }
                        skyCmd.DrawMesh(rainbow, Matrix4x4.TRS(camPos, Quaternion.LookRotation(anti), Vector3.one * d), rainbowMat);
                    }
                }

                float night = Dev.ForceNight ? 1f : SkyRules.Night(sunY);
                if (moonLight > 0.01f && night > 0.01f && moonDir.y > 0.02f)
                {
                    // Moon path on the water: a strip toward the moon, narrow near you and wide far out.
                    Vector3 flat = new Vector3(moonDir.x, 0f, moonDir.z).normalized;
                    float k = moonLight * night * 1.4f;
                    reflectMat.color = new Color(k, k, k, 1f);
                    Glitter();
                    // A little above the mean sea so most wave crests do not slice it into bands.
                    seaCmd.DrawMesh(path, Matrix4x4.TRS(new Vector3(camPos.x, TTH_Main.Origin.y + 2.5f, camPos.z), Quaternion.LookRotation(flat),
                        new Vector3(320f, 1f, 4000f)), reflectMat);
                }
                if (cfg.GlowingSeaOn && night > 0.01f && BuildWakes(night))
                {
                    additive.color = Color.white;
                    seaCmd.DrawMesh(wakes, Matrix4x4.identity, additive);
                }
            }
            catch (Exception ex) { Fail(ex); }
        }

        // ---- glowing wakes ----

        private void SampleWakes()
        {
            var list = StaticConstructablesManager.Constructables;
            if (list == null || cam == null) return;
            float sea = TTH_Main.Origin.y;
            Vector3 camPos = cam.transform.position;
            float now = Time.time;
            for (int i = 0; i < list.Count; i++)
            {
                MainConstruct mc = list[i];
                if (mc == null || ((AllConstruct)mc).Destroyed) continue;
                Transform tr = ((AllConstruct)mc).myTransform;
                if (tr == null) continue;
                Vector3 p = tr.position;
                Vector3 vel = ((AllConstruct)mc).Velocity;
                bool onWater = Mathf.Abs(p.y - sea) < 8f && new Vector2(vel.x, vel.z).magnitude > SkyRules.WakeMinSpeed;
                if (!onWater || (p - camPos).sqrMagnitude > 4000f * 4000f) continue;
                if (!trails.TryGetValue(mc, out var t)) trails.Add(mc, t = new Trail());
                if (t.n > 0 && (new Vector2(p.x, p.z) - new Vector2(t.p[t.n - 1].x, t.p[t.n - 1].z)).sqrMagnitude > 200f * 200f) t.n = 0; // respawned or teleported
                if (t.n == MaxPoints) { Array.Copy(t.p, 1, t.p, 0, MaxPoints - 1); Array.Copy(t.t, 1, t.t, 0, MaxPoints - 1); t.n--; }
                t.p[t.n] = new Vector3(p.x, sea + 0.3f, p.z);
                t.t[t.n] = now;
                t.n++;
                t.seen = now;
            }
            drop.Clear();
            foreach (var kv in trails) if (now - kv.Value.seen > SkyRules.WakeLife) drop.Add(kv.Key);
            foreach (var mc in drop) trails.Remove(mc);
        }

        private bool BuildWakes(float night)
        {
            v.Clear(); c.Clear(); tri.Clear();
            float now = Time.time;
            foreach (var t in trails.Values)
            {
                for (int i = 0; i < t.n; i++)
                {
                    float age = now - t.t[i];
                    float b = SkyRules.Wake(age, night) * 0.5f;
                    Vector3 fwd = i + 1 < t.n ? t.p[i + 1] - t.p[i] : (i > 0 ? t.p[i] - t.p[i - 1] : Vector3.forward);
                    fwd.y = 0f;
                    Vector3 side = Vector3.Cross(Vector3.up, fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward) * (5f + age * 1.6f);
                    int bi = v.Count;
                    v.Add(t.p[i] - side); v.Add(t.p[i]); v.Add(t.p[i] + side);
                    Color glow = new Color(0.15f * b, 0.75f * b, 1f * b, 1f);
                    c.Add(Color.clear); c.Add(glow); c.Add(Color.clear);
                    if (i > 0)
                    {
                        int a = bi - 3;
                        tri.Add(a); tri.Add(a + 1); tri.Add(bi); tri.Add(bi); tri.Add(a + 1); tri.Add(bi + 1);
                        tri.Add(a + 1); tri.Add(a + 2); tri.Add(bi + 1); tri.Add(bi + 1); tri.Add(a + 2); tri.Add(bi + 2);
                    }
                }
            }
            if (tri.Count == 0) return false;
            wakes.Clear();
            wakes.SetVertices(v);
            wakes.SetColors(c);
            wakes.SetTriangles(tri, 0);
            wakes.RecalculateBounds();
            return true;
        }

        // Distance for sky objects: inside the camera's real far plane (taken from the projection, which the game
        // and To the Horizon may set nearer than farClipPlane), else they get cut in a circle around the view centre.
        private static float SkyDistance(Camera cam)
        {
            Matrix4x4 m = cam.projectionMatrix;
            float far = m.m23 / (m.m22 + 1f);
            if (float.IsNaN(far) || far <= 0f) far = cam.farClipPlane;
            return Mathf.Clamp(Mathf.Min(far, cam.farClipPlane) * 0.8f, 300f, 20000f);
        }

        // ---- meshes ----

        // Moon path: a strip on the XZ plane, z 0..1 ahead, widening with distance. Brightness is an envelope
        // (bright centre line, soft sides and ends) times moving noise, so it glitters like light on waves.
        private const int PathRows = 64, PathCols = 13;
        private float[] pathEnv;
        private Color[] pathColors;

        private Mesh BuildPath()
        {
            var vs = new List<Vector3>(); var ts = new List<int>();
            pathEnv = new float[(PathRows + 1) * PathCols];
            for (int r = 0; r <= PathRows; r++)
            {
                float z = r / (float)PathRows;
                float w = Mathf.Lerp(0.06f, 1f, Mathf.Sqrt(z));
                float end = Mathf.Clamp01(z * 8f) * Mathf.Pow(1f - z, 0.7f);
                for (int c = 0; c < PathCols; c++)
                {
                    float x = c / (float)(PathCols - 1) * 2f - 1f;
                    vs.Add(new Vector3(x * w, 0f, z));
                    pathEnv[r * PathCols + c] = Mathf.Exp(-x * x * 5f) * end;
                    if (r > 0 && c > 0)
                    {
                        int i = r * PathCols + c, up = i - PathCols;
                        ts.Add(up - 1); ts.Add(up); ts.Add(i - 1); ts.Add(i - 1); ts.Add(up); ts.Add(i);
                    }
                }
            }
            pathColors = new Color[pathEnv.Length];
            var m = new Mesh { name = "Fercho Moon Path" };
            m.MarkDynamic();
            m.SetVertices(vs); m.SetColors(pathColors); m.SetTriangles(ts, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            return m;
        }

        private void Glitter()
        {
            float t = Time.time;
            for (int r = 0; r <= PathRows; r++)
                for (int c = 0; c < PathCols; c++)
                {
                    int i = r * PathCols + c;
                    float n = Mathf.PerlinNoise(c * 0.9f + t * 0.35f, r * 0.55f - t * 0.8f);
                    float b = pathEnv[i] * (0.25f + 1.5f * n * n * n);
                    pathColors[i] = new Color(0.8f * b, 0.86f * b, 1f * b, 1f);
                }
            path.colors = pathColors;
        }

        private static Mesh BuildMoon()
        {
            var vs = new List<Vector3>(); var cs = new List<Color>(); var ts = new List<int>();
            // Glow: a wide faint one and a tighter brighter one.
            Ring(vs, cs, ts, Vector2.zero, 1f, 6f, new Color(0.7f, 0.78f, 0.95f, 0.10f), new Color(0.7f, 0.78f, 0.95f, 0f), 64);
            Ring(vs, cs, ts, Vector2.zero, 1f, 1.8f, new Color(0.9f, 0.92f, 1f, 0.28f), new Color(0.9f, 0.92f, 1f, 0f), 64);
            // Disc: bright centre, slightly darker limb.
            Disc(vs, cs, ts, Vector2.zero, 1f, new Color(1f, 0.99f, 0.95f, 1f), new Color(0.86f, 0.85f, 0.82f, 1f), 64);
            // Maria (dark seas), placed roughly like the real near side.
            Color mare = new Color(0.55f, 0.56f, 0.6f, 0.7f), clear = new Color(0.55f, 0.56f, 0.6f, 0f);
            var maria = new (float x, float y, float r)[] {
                (-0.42f, 0.38f, 0.30f), (-0.15f, 0.42f, 0.22f), (0.12f, 0.30f, 0.20f), (0.34f, 0.18f, 0.17f), (0.28f, 0.44f, 0.14f),
                (-0.55f, 0.02f, 0.26f), (-0.30f, -0.05f, 0.18f), (0.05f, -0.02f, 0.16f), (0.45f, -0.12f, 0.13f), (-0.12f, -0.30f, 0.15f) };
            foreach (var m in maria) Disc(vs, cs, ts, new Vector2(m.x, m.y), m.r, mare, clear, 24);
            // A few bright young craters.
            Color bright = new Color(1f, 1f, 1f, 0.6f), none = new Color(1f, 1f, 1f, 0f);
            Disc(vs, cs, ts, new Vector2(-0.12f, -0.68f), 0.09f, bright, none, 16);
            Disc(vs, cs, ts, new Vector2(-0.48f, 0.22f), 0.05f, bright, none, 12);
            Disc(vs, cs, ts, new Vector2(0.55f, 0.35f), 0.05f, bright, none, 12);
            Disc(vs, cs, ts, new Vector2(0.30f, -0.50f), 0.06f, new Color(0.7f, 0.7f, 0.72f, 0.5f), new Color(0.7f, 0.7f, 0.72f, 0f), 12);
            return Make("Fercho Moon", vs, cs, ts);
        }

        // Ring of directions 40-42.5 degrees around +Z, violet inside, red outside; colours pre-multiplied for additive.
        private static Mesh BuildRainbow()
        {
            var vs = new List<Vector3>(); var cs = new List<Color>(); var ts = new List<int>();
            Color[] band = {
                new Color(0f, 0f, 0f), new Color(0.35f, 0f, 0.55f), new Color(0.1f, 0.2f, 1f), new Color(0f, 0.85f, 0.25f),
                new Color(1f, 0.95f, 0f), new Color(1f, 0.5f, 0f), new Color(0.95f, 0.05f, 0.05f), new Color(0f, 0f, 0f) };
            const int seg = 128;
            for (int j = 0; j < band.Length; j++)
            {
                float th = Mathf.Lerp(39.8f, 42.6f, j / (float)(band.Length - 1)) * Mathf.Deg2Rad;
                for (int i = 0; i <= seg; i++)
                {
                    float ph = i * Mathf.PI * 2f / seg;
                    vs.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th)));
                    cs.Add(band[j]);
                    if (j > 0 && i > 0)
                    {
                        int a = (j - 1) * (seg + 1) + i, b = j * (seg + 1) + i;
                        ts.Add(a - 1); ts.Add(a); ts.Add(b - 1); ts.Add(b - 1); ts.Add(a); ts.Add(b);
                    }
                }
            }
            return Make("Fercho Rainbow", vs, cs, ts);
        }

        private static void Disc(List<Vector3> vs, List<Color> cs, List<int> ts, Vector2 o, float r, Color centre, Color edge, int seg)
        {
            int c0 = vs.Count;
            vs.Add(new Vector3(o.x, o.y, 0f)); cs.Add(centre);
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                vs.Add(new Vector3(o.x + Mathf.Cos(a) * r, o.y + Mathf.Sin(a) * r, 0f)); cs.Add(edge);
                if (i > 0) { ts.Add(c0); ts.Add(c0 + i); ts.Add(c0 + i + 1); }
            }
        }

        private static void Ring(List<Vector3> vs, List<Color> cs, List<int> ts, Vector2 o, float r0, float r1, Color inner, Color outer, int seg)
        {
            int b = vs.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                vs.Add((Vector3)o + d * r0); cs.Add(inner);
                vs.Add((Vector3)o + d * r1); cs.Add(outer);
                if (i > 0) { int k = b + i * 2; ts.Add(k - 2); ts.Add(k - 1); ts.Add(k); ts.Add(k); ts.Add(k - 1); ts.Add(k + 1); }
            }
        }

        private static Mesh Make(string name, List<Vector3> vs, List<Color> cs, List<int> ts)
        {
            var m = new Mesh { name = name };
            m.SetVertices(vs); m.SetColors(cs); m.SetTriangles(ts, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f); // never culled
            return m;
        }

        // ---- housekeeping ----

        private void Detach()
        {
            if (cam == null) return;
            cam.RemoveCommandBuffer(SkyEvent, skyCmd);
            cam.RemoveCommandBuffer(SeaEvent, seaCmd);
        }

        private void Fail(Exception ex)
        {
            if (errors++ < 3) AdvLogger.LogError("TTH FERCHO FX - SKY: " + ex.GetType().Name + ": " + ex.Message, (LogOptions)0);
        }

        private void OnDestroy()
        {
            Camera.onPreCull -= Draw;
            Detach();
        }
    }
}
