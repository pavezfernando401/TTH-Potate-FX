using System; using System.IO; using TTHPotateFX;
static void A(bool c, string m) { if (!c) throw new Exception("FAIL: " + m); }
static int Crossings(float[] s) { int n = 0; for (int i = 1; i < s.Length; i++) if ((s[i-1] < 0) != (s[i] < 0)) n++; return n; }
static void Ok(float[] s, string m) { foreach (var v in s) A(!float.IsNaN(v) && Math.Abs(v) <= 1f, m + " in range"); }
static void Wav(string path, float[] s) {
  using var w = new BinaryWriter(File.Create(path)); int r = SoundSynth.Rate;
  w.Write("RIFF"u8); w.Write(36 + s.Length * 2); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
  w.Write(r); w.Write(r * 2); w.Write((short)2); w.Write((short)16); w.Write("data"u8); w.Write(s.Length * 2);
  foreach (var v in s) w.Write((short)(v * 32000)); }

// Rules
A(Math.Abs(SoundRules.Delay(3430) - 10f) < 0.01f, "3.43 km thunder arrives after 10 s");
A(SoundRules.ThunderVolume(500) > SoundRules.ThunderVolume(5000) && SoundRules.ThunderVolume(5000) > SoundRules.ThunderVolume(15000), "thunder fades with distance");
A(SoundRules.ThunderVolume(30000) == 0f, "beyond range silent");
A(SoundRules.Surf(3, 0) > 0.5f && SoundRules.Surf(3, 400) == 0f, "surf fades with altitude");
A(SoundRules.Wind(1, 0) == 0f && SoundRules.Wind(20, 600) > 0.9f, "wind follows wind speed");

// Boom: supersonic fly-by fires once at closest approach; subsonic never.
var b = new BoomDetector(); int fired = 0;
for (int i = 0; i <= 40; i++) { float x = -2000 + i * 100; if (b.Update(MathF.Sqrt(x*x + 300*300), 400, i * 0.25f)) fired++; }
A(fired == 1, "one boom per supersonic pass, got " + fired);
var slow = new BoomDetector(); fired = 0;
for (int i = 0; i <= 40; i++) { float x = -2000 + i * 100; if (slow.Update(MathF.Sqrt(x*x + 300*300), 100, i * 0.25f)) fired++; }
A(fired == 0, "subsonic pass is silent");

// Kill cam gate
var g = new KillCamGate();
A(!g.TryStart(0, 20, 1000, 3000, false, true, false), "friendly death ignored");
A(!g.TryStart(0, 20, 4000, 3000, true, true, false), "too far ignored");
A(!g.TryStart(0, 20, 1000, 3000, true, false, false), "off-screen ignored");
A(!g.TryStart(0, 20, 1000, 3000, true, true, true), "busy (build mode, menus, video mode) ignored");
A(g.TryStart(100, 20, 1000, 3000, true, true, false), "visible enemy death in range starts");
A(!g.TryStart(110, 20, 1000, 3000, true, true, false), "second kill within 20 s waits");
A(g.TryStart(121, 20, 1000, 3000, true, true, false), "after the cooldown it starts again");

// Sky
A(SkyRules.Night(0.5f) == 0f && SkyRules.Night(-0.3f) == 1f, "night is 0 at noon, 1 after dusk");
A(SkyRules.MoonAlpha(0.5f) < 0.3f && SkyRules.MoonAlpha(-0.3f) == 1f, "moon pale by day, full at night");
A(SkyRules.Rainbow(0.2f, 0.6f, false) > 0.5f, "rainbow with rain and low sun");
A(SkyRules.Rainbow(0.2f, 0f, false) == 0f, "no rainbow without rain");
A(SkyRules.Rainbow(0.9f, 0.6f, false) == 0f, "no rainbow with the sun high");
A(SkyRules.Rainbow(-0.1f, 0.6f, false) == 0f, "no rainbow at night");
A(SkyRules.Rainbow(0.2f, 0.6f, true) == 0f, "no rainbow underwater");
A(SkyRules.Wake(0f, 1f) == 1f && SkyRules.Wake(7f, 1f) < 0.3f && SkyRules.Wake(20f, 1f) == 0f, "wake fades with age");
A(SkyRules.Wake(0f, 0f) == 0f, "no glowing wake by day");

// Synth
float[] near = SoundSynth.Thunder(100, 0f), far = SoundSynth.Thunder(103, 1f);
Ok(near, "near thunder"); Ok(far, "far thunder");
A(far.Length > near.Length, "far thunder rolls longer");
A(Crossings(far) / (float)far.Length < Crossings(near) / (float)near.Length, "far thunder is duller (fewer high frequencies)");
float[] boom = SoundSynth.SonicBoom(7); Ok(boom, "boom");
foreach (SoundSynth.Bed k in Enum.GetValues(typeof(SoundSynth.Bed))) {
  var l = SoundSynth.Loop(k, 1, 10f); Ok(l, k + " loop");
  A(Math.Abs(l[^1] - l[0]) < 0.2f, k + " loop is seamless"); }

// Shell whistles and shake
A(SoundRules.WhistleBucket(0.03f) == 0 && SoundRules.WhistleBucket(0.06f) == 1 && SoundRules.WhistleBucket(0.25f) == 5, "calibre steps of 50 mm");
A(SoundRules.WhistleBucket(0.5f) == 9 && SoundRules.WhistleBucket(2f) == 9, "500 mm and up share the biggest whistle");
A(SoundRules.WhistleVolume(9, 0f) > SoundRules.WhistleVolume(0, 0f), "bigger calibre is louder");
A(SoundRules.WhistleVolume(9, 0f) <= 0.8f, "whistle is never overpowering");
A(SoundRules.WhistleVolume(0, 10f) < SoundRules.WhistleVolume(0, 0f) && SoundRules.WhistleVolume(0, 30f) == 0f, "whistle fades with the miss distance");
A(SoundRules.WhistleRange(9) > SoundRules.WhistleRange(0), "big shells heard from further");
var wSmall = SoundSynth.Whistle(200, 0f); var wBig = SoundSynth.Whistle(209, 1f); Ok(wSmall, "small whistle"); Ok(wBig, "big whistle");
A(wBig.Length > wSmall.Length, "big shells whistle longer");
A(Crossings(wBig) / (float)wBig.Length < Crossings(wSmall) / (float)wSmall.Length, "big shells whistle deeper");
var cramS = SoundSynth.CramRush(300); Ok(cramS, "cram");
var creakS = SoundSynth.Creak(400); Ok(creakS, "creak"); var bub = SoundSynth.Bubbles(500); Ok(bub, "bubbles"); var pingS = SoundSynth.Ping(); Ok(pingS, "ping");
A(ShakeRules.Kick(5f, 10f) > ShakeRules.Kick(5f, 100f) && ShakeRules.Kick(5f, 1000f) == 0f, "shake fades with distance");
A(ShakeRules.Kick(10f, 50f) > ShakeRules.Kick(2f, 50f), "bigger explosion shakes more");
A(ShakeRules.Kick(30f, 0f) <= 1f, "shake kick is capped");

// Gunfire
A(SoundRules.GunPitch(30f) == 1f && SoundRules.GunPitch(500f) < 0.8f && SoundRules.GunPitch(250f) < SoundRules.GunPitch(100f), "bigger guns deeper");
A(Math.Abs(SoundRules.GameGunReach(500f) - 1500f) < 1f && Math.Abs(SoundRules.GameGunReach(30f) - 166.7f) < 1f, "matches the game's gun volume check");
A(SoundRules.FarGunVolume(400f, 50f) < 0.05f, "distant layer silent up close (the game's sound plays)");
A(SoundRules.FarGunVolume(400f, 2000f) > 0.1f && SoundRules.FarGunVolume(400f, 6000f) == 0f, "distant layer heard km away, not forever");
A(SoundRules.FarGunVolume(500f, 3000f) > SoundRules.FarGunVolume(100f, 3000f), "big guns carry further");
A(SoundRules.FarGunSize(20f) == 0 && SoundRules.FarGunSize(500f) == SoundRules.FarGunSizes - 1, "far gun sizes");
var fgS = SoundSynth.DistantGun(600, 0f); var fgB = SoundSynth.DistantGun(604, 1f); Ok(fgS, "far gun small"); Ok(fgB, "far gun big");
A(fgB.Length > fgS.Length, "big far gun rolls longer");

var dir = Path.Combine("..", "preview"); Directory.CreateDirectory(dir);
Wav(Path.Combine(dir, "thunder_near.wav"), near); Wav(Path.Combine(dir, "thunder_far.wav"), far);
Wav(Path.Combine(dir, "sonic_boom.wav"), boom);
Wav(Path.Combine(dir, "wind.wav"), SoundSynth.Loop(SoundSynth.Bed.Wind, 1, 14f));
Wav(Path.Combine(dir, "rain.wav"), SoundSynth.Loop(SoundSynth.Bed.Rain, 2, 10f));
Wav(Path.Combine(dir, "surf.wav"), SoundSynth.Loop(SoundSynth.Bed.Surf, 3, 13f));
Wav(Path.Combine(dir, "whistle_small.wav"), wSmall); Wav(Path.Combine(dir, "whistle_250mm.wav"), SoundSynth.Whistle(205, 5 / 9f));
Wav(Path.Combine(dir, "whistle_500mm.wav"), wBig); Wav(Path.Combine(dir, "cram_rush.wav"), cramS);
Wav(Path.Combine(dir, "underwater_creak.wav"), creakS); Wav(Path.Combine(dir, "underwater_bubbles.wav"), bub); Wav(Path.Combine(dir, "sonar_ping.wav"), pingS);
Wav(Path.Combine(dir, "distant_cannon_small.wav"), fgS); Wav(Path.Combine(dir, "distant_cannon_500mm.wav"), fgB);
Console.WriteLine("all checks passed, previews written");
