using System;
using BrilliantSkies.PlayerProfiles;
using BrilliantSkies.Ui.Consoles;
using BrilliantSkies.Ui.Consoles.Getters;
using BrilliantSkies.Ui.Consoles.Interpretters.Subjective.Buttons;
using BrilliantSkies.Ui.Consoles.Interpretters.Subjective.Choices;
using BrilliantSkies.Ui.Consoles.Interpretters.Subjective.Numbers;
using BrilliantSkies.Ui.Consoles.Segments;
using BrilliantSkies.Ui.Consoles.Styles;
using BrilliantSkies.Ui.Tips;
using UnityEngine;

namespace TTHPotateFX
{
    // Saved by the game with the other options, in profile.TTHPotateFX.
    public class PotateConfig : ProfileModule<PotateConfig.Data>
    {
        public class Data
        {
            public bool SoundsOn = true;
            public float ThunderVolume = 1f;
            public float BoomVolume = 1f;
            public float WindVolume = 1f;
            public float RainVolume = 1f;
            public float SurfVolume = 1f;
            public float EngineRange = 2500f;
            public float WhistleVolume = 1f;
            public float FarGunVolume = 1f;
            public bool DeeperGuns = true;
            public bool UnderwaterOn = true;
            public bool ShakeOn = true;
            public float ShakeStrength = 1f;

            public bool KillCamOn = true;
            public float KillCamSeconds = 4f;
            public bool KillCamSlowMotion = true;
            public float KillCamRange = 3000f;
            public float KillCamCooldown = 20f;

            public bool MoonOn = true;
            public bool RainbowOn = true;
            public bool GlowingSeaOn = true;
        }

        public override ModuleType ModuleType => ModuleType.Options;
        protected override string FilenameAndExtension => "profile.TTHPotateFX";

        public Data D => Internal;

        public static PotateConfig Get() => ProfileManager.Instance.GetModule<PotateConfig>();
    }

    public class PotateScreen : SuperScreen<PotateConfig>
    {
        public PotateScreen(ConsoleWindow window, PotateConfig config) : base(window, config) { }

        public override Content Name => new Content("TTH Potate FX", new ToolTip("Sounds, kill cam and sky extras", 200f));

        public override void Build()
        {
            var sounds = Table("Sounds (multiply the game's effects volume)");
            Toggle(sounds, "Sounds on", "Thunder, sonic booms and wind, rain and surf ambience.", (c, b) => c.D.SoundsOn = b, c => c.D.SoundsOn);
            Slider(sounds, "Thunder", 0f, 2f, 0.05f, 1f, c => c.D.ThunderVolume, (c, f) => c.D.ThunderVolume = f, "1 = normal, 2 = double.");
            Slider(sounds, "Sonic boom", 0f, 2f, 0.05f, 1f, c => c.D.BoomVolume, (c, f) => c.D.BoomVolume = f, "1 = normal, 2 = double.");
            Slider(sounds, "Wind", 0f, 2f, 0.05f, 1f, c => c.D.WindVolume, (c, f) => c.D.WindVolume = f, "1 = normal, 2 = double.");
            Slider(sounds, "Rain", 0f, 2f, 0.05f, 1f, c => c.D.RainVolume, (c, f) => c.D.RainVolume = f, "1 = normal, 2 = double.");
            Slider(sounds, "Engine sound range (m)", 300f, 6000f, 100f, 2500f, c => c.D.EngineRange, (c, f) => c.D.EngineRange = Mathf.Round(f), "Engines start to be heard at this distance and get louder as they come closer. The game's own is 300 m.");
            Slider(sounds, "Shell whistle", 0f, 2f, 0.05f, 1f, c => c.D.WhistleVolume, (c, f) => c.D.WhistleVolume = f, "Shells passing close to the camera whistle; the sound grows with the calibre in 50 mm steps up to 500 mm. CRAM shells rush like a train. 0 = off.");
            Slider(sounds, "Distant gunfire", 0f, 2f, 0.05f, 1f, c => c.D.FarGunVolume, (c, f) => c.D.FarGunVolume = f, "Cannons and CRAMs far away, where the game plays nothing: a low thump and echo, heard to 1.5 km (small guns) .. 6 km (500 mm). 0 = off.");
            Toggle(sounds, "Deeper big guns", "The game's own cannon sound gets deeper as the calibre grows (500 mm about a fifth lower).", (c, b) => c.D.DeeperGuns = b, c => c.D.DeeperGuns);
            Toggle(sounds, "Underwater ambience", "With the camera under the sea: hull creaks, bubbles and a far sonar ping now and then.", (c, b) => c.D.UnderwaterOn = b, c => c.D.UnderwaterOn);
            Slider(sounds, "Surf", 0f, 2f, 0.05f, 1f, c => c.D.SurfVolume, (c, f) => c.D.SurfVolume = f, "1 = normal, 2 = double.");

            var kill = Table("Kill cam");
            Toggle(kill, "Kill cam on", "When an enemy dies close by and on screen, the camera watches it for a few seconds and then returns. Any key or click cancels it.", (c, b) => c.D.KillCamOn = b, c => c.D.KillCamOn);
            Toggle(kill, "Slow motion", "Uses the game's own slow motion during the shot; normal speed comes back by itself.", (c, b) => c.D.KillCamSlowMotion = b, c => c.D.KillCamSlowMotion);
            Slider(kill, "Duration (s)", 2f, 8f, 0.5f, 4f, c => c.D.KillCamSeconds, (c, f) => c.D.KillCamSeconds = f, "Length of the shot in real seconds.");
            Slider(kill, "Max distance (m)", 500f, 6000f, 100f, 3000f, c => c.D.KillCamRange, (c, f) => c.D.KillCamRange = Mathf.Round(f), "Only enemies dying closer than this to the camera.");
            Slider(kill, "Time between kill cams (s)", 5f, 60f, 1f, 20f, c => c.D.KillCamCooldown, (c, f) => c.D.KillCamCooldown = Mathf.Round(f), "Minimum seconds from one kill cam to the next.");

            var shake = Table("Camera shake");
            Toggle(shake, "Camera shake on", "Explosions close to the camera shake it; bigger and closer shake more.", (c, b) => c.D.ShakeOn = b, c => c.D.ShakeOn);
            Slider(shake, "Strength", 0.1f, 2f, 0.05f, 1f, c => c.D.ShakeStrength, (c, f) => c.D.ShakeStrength = f, "1 = normal, 2 = double.");

            var sky = Table("Sky and sea");
            Toggle(sky, "Moon", "A moon opposite the sun: bright at night, pale by day. Clouds pass in front of it.", (c, b) => c.D.MoonOn = b, c => c.D.MoonOn);
            Toggle(sky, "Rainbow", "Appears opposite the sun when it rains and the sun is low.", (c, b) => c.D.RainbowOn = b, c => c.D.RainbowOn);
            Toggle(sky, "Glowing sea at night", "Moving ships leave a glowing blue wake at night.", (c, b) => c.D.GlowingSeaOn = b, c => c.D.GlowingSeaOn);

            var dev = Table("Developer (for testing; not saved, resets on restart)");
            Button(dev, "Play thunder (close)", "Plays a close thunder crack now.", c => SoundsRunner.Instance?.TestThunder(false));
            Button(dev, "Play thunder (far)", "Plays a far rumble now.", c => SoundsRunner.Instance?.TestThunder(true));
            Button(dev, "Play sonic boom", "Plays a sonic boom now. In play it fires when an aircraft passes within 3 km faster than 125 m/s.", c => SoundsRunner.Instance?.TestBoom());
            Button(dev, "Play shell whistle (small)", "A 0-50 mm shell passing.", c => SoundsRunner.Instance?.TestWhistle(0));
            Button(dev, "Play shell whistle (250 mm)", "A 250-300 mm shell passing.", c => SoundsRunner.Instance?.TestWhistle(5));
            Button(dev, "Play shell whistle (500 mm)", "A 500 mm shell passing.", c => SoundsRunner.Instance?.TestWhistle(SoundRules.WhistleSizes - 1));
            Button(dev, "Play CRAM rush", "A CRAM shell passing.", c => SoundsRunner.Instance?.TestWhistle(-1));
            Button(dev, "Play distant cannon (small)", "A small cannon about 1 km away.", c => SoundsRunner.Instance?.TestFarGun(0));
            Button(dev, "Play distant cannon (500 mm)", "A 500 mm gun a few km away.", c => SoundsRunner.Instance?.TestFarGun(SoundRules.FarGunSizes - 1));
            Button(dev, "Play underwater sounds", "A creak, bubbles and a sonar ping (muffled, as under water).", c => SoundsRunner.Instance?.TestUnderwater());
            Button(dev, "Shake camera", "A big explosion's shake, 2 seconds after you press it so you can close the menu.", c => Shake.Test());
            Button(dev, "Kill cam on nearest vehicle", "Runs the kill cam shot on the vehicle nearest the camera, any team. Close the menu first to watch it.", c => KillCam.Instance?.TestShot());
            Toggle(dev, "Force clear sky", "Overrides To the Horizon's weather: clear.", (c, b) => Dev.Weather = b ? Dev.Sky.Clear : Dev.Sky.Game, c => Dev.Weather == Dev.Sky.Clear);
            Toggle(dev, "Force rain", "Overrides To the Horizon's weather: rain (clouds, rain sound, rainbow chance).", (c, b) => Dev.Weather = b ? Dev.Sky.Rain : Dev.Sky.Game, c => Dev.Weather == Dev.Sky.Rain);
            Toggle(dev, "Force storm", "Overrides To the Horizon's weather: heavy storm clouds and rain. Lightning still comes from To the Horizon's storm cells.", (c, b) => Dev.Weather = b ? Dev.Sky.Storm : Dev.Sky.Game, c => Dev.Weather == Dev.Sky.Storm);
            Toggle(dev, "Force rainbow", "Shows the rainbow whatever the weather (it still sits opposite the sun, so it is under the horizon at night).", (c, b) => Dev.ForceRainbow = b, c => Dev.ForceRainbow);
            Toggle(dev, "Force night effects", "Full moon brightness and glowing wakes even by day.", (c, b) => Dev.ForceNight = b, c => Dev.ForceNight);
        }

        private ScreenSegmentTable Table(string heading)
        {
            ScreenSegmentTable t = CreateTableSegment(2, 6);
            t.SqueezeTable = false;
            t.NameWhereApplicable = heading;
            t.SpaceBelow = 20f;
            t.BackgroundStyleWhereApplicable = ConsoleStyles.Instance.Styles.Segments.OptionalSegmentDarkBackgroundWithHeader.Style;
            return t;
        }

        private void Toggle(ScreenSegmentTable t, string label, string tip, Action<PotateConfig, bool> set, Func<PotateConfig, bool> get)
        {
            t.AddInterpretter(SubjectiveToggle<PotateConfig>.Quick(_focus, label, new ToolTip(tip, 200f), set, get));
        }

        private void Button(ScreenSegmentTable t, string label, string tip, Action<PotateConfig> act)
        {
            t.AddInterpretter(SubjectiveButton<PotateConfig>.Quick(_focus, label, new ToolTip(tip, 200f), act));
        }

        private void Slider(ScreenSegmentTable t, string label, float min, float max, float step, float middle,
            Func<PotateConfig, float> get, Action<PotateConfig, float> set, string tip)
        {
            t.AddInterpretter(SubjectiveFloatClampedWithBarFromMiddle<PotateConfig>.Quick(_focus, min, max, step, middle,
                M.m(get), label, set, new ToolTip(tip, 200f)));
        }
    }
}
