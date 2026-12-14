using System;
using BrilliantSkies.PlayerProfiles;
using BrilliantSkies.Ui.Consoles;
using BrilliantSkies.Ui.Consoles.Getters;
using BrilliantSkies.Ui.Consoles.Interpretters.Subjective.Choices;
using BrilliantSkies.Ui.Consoles.Interpretters.Subjective.Numbers;
using BrilliantSkies.Ui.Consoles.Segments;
using BrilliantSkies.Ui.Consoles.Styles;
using BrilliantSkies.Ui.Tips;
using UnityEngine;

namespace TTHFerchoFX
{
    // Saved by the game with the other options, in profile.TTHFerchoFX.
    public class FerchoConfig : ProfileModule<FerchoConfig.Data>
    {
        public class Data
        {
            public bool SoundsOn = true;
            public float ThunderVolume = 1f;
            public float BoomVolume = 1f;
            public float WindVolume = 1f;
            public float RainVolume = 1f;
            public float SurfVolume = 1f;
            public float EngineRange = 2000f;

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
        protected override string FilenameAndExtension => "profile.TTHFerchoFX";

        public Data D => Internal;

        public static FerchoConfig Get() => ProfileManager.Instance.GetModule<FerchoConfig>();
    }

    public class FerchoScreen : SuperScreen<FerchoConfig>
    {
        public FerchoScreen(ConsoleWindow window, FerchoConfig config) : base(window, config) { }

        public override Content Name => new Content("TTH Fercho FX", new ToolTip("Sounds, kill cam and sky extras", 200f));

        public override void Build()
        {
            var sounds = Table("Sounds (multiply the game's effects volume)");
            Toggle(sounds, "Sounds on", "Thunder, sonic booms and wind, rain and surf ambience.", (c, b) => c.D.SoundsOn = b, c => c.D.SoundsOn);
            Slider(sounds, "Thunder", 0f, 2f, 0.05f, 1f, c => c.D.ThunderVolume, (c, f) => c.D.ThunderVolume = f, "1 = normal, 2 = double.");
            Slider(sounds, "Sonic boom", 0f, 2f, 0.05f, 1f, c => c.D.BoomVolume, (c, f) => c.D.BoomVolume = f, "1 = normal, 2 = double.");
            Slider(sounds, "Wind", 0f, 2f, 0.05f, 1f, c => c.D.WindVolume, (c, f) => c.D.WindVolume = f, "1 = normal, 2 = double.");
            Slider(sounds, "Rain", 0f, 2f, 0.05f, 1f, c => c.D.RainVolume, (c, f) => c.D.RainVolume = f, "1 = normal, 2 = double.");
            Slider(sounds, "Engine sound range (m)", 300f, 4000f, 100f, 2000f, c => c.D.EngineRange, (c, f) => c.D.EngineRange = Mathf.Round(f), "How far engines can be heard. The game's own is 300 m.");
            Slider(sounds, "Surf", 0f, 2f, 0.05f, 1f, c => c.D.SurfVolume, (c, f) => c.D.SurfVolume = f, "1 = normal, 2 = double.");

            var kill = Table("Kill cam");
            Toggle(kill, "Kill cam on", "When an enemy dies close by and on screen, the camera watches it for a few seconds and then returns. Any key or click cancels it.", (c, b) => c.D.KillCamOn = b, c => c.D.KillCamOn);
            Toggle(kill, "Slow motion", "Uses the game's own slow motion during the shot; normal speed comes back by itself.", (c, b) => c.D.KillCamSlowMotion = b, c => c.D.KillCamSlowMotion);
            Slider(kill, "Duration (s)", 2f, 8f, 0.5f, 4f, c => c.D.KillCamSeconds, (c, f) => c.D.KillCamSeconds = f, "Length of the shot in real seconds.");
            Slider(kill, "Max distance (m)", 500f, 6000f, 100f, 3000f, c => c.D.KillCamRange, (c, f) => c.D.KillCamRange = Mathf.Round(f), "Only enemies dying closer than this to the camera.");
            Slider(kill, "Time between kill cams (s)", 5f, 60f, 1f, 20f, c => c.D.KillCamCooldown, (c, f) => c.D.KillCamCooldown = Mathf.Round(f), "Minimum seconds from one kill cam to the next.");

            var sky = Table("Sky and sea");
            Toggle(sky, "Moon", "A moon opposite the sun: bright at night, pale by day. Clouds pass in front of it.", (c, b) => c.D.MoonOn = b, c => c.D.MoonOn);
            Toggle(sky, "Rainbow", "Appears opposite the sun when it rains and the sun is low.", (c, b) => c.D.RainbowOn = b, c => c.D.RainbowOn);
            Toggle(sky, "Glowing sea at night", "Moving ships leave a glowing blue wake at night.", (c, b) => c.D.GlowingSeaOn = b, c => c.D.GlowingSeaOn);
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

        private void Toggle(ScreenSegmentTable t, string label, string tip, Action<FerchoConfig, bool> set, Func<FerchoConfig, bool> get)
        {
            t.AddInterpretter(SubjectiveToggle<FerchoConfig>.Quick(_focus, label, new ToolTip(tip, 200f), set, get));
        }

        private void Slider(ScreenSegmentTable t, string label, float min, float max, float step, float middle,
            Func<FerchoConfig, float> get, Action<FerchoConfig, float> set, string tip)
        {
            t.AddInterpretter(SubjectiveFloatClampedWithBarFromMiddle<FerchoConfig>.Quick(_focus, min, max, step, middle,
                M.m(get), label, set, new ToolTip(tip, 200f)));
        }
    }
}
