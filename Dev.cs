using ToTheHorizon.Clouds;

namespace TTHPotateFX
{
    // Developer switches from the options menu. Not saved: everything is back to normal after a restart.
    public static class Dev
    {
        public enum Sky { Game, Clear, Rain, Storm }

        public static Sky Weather = Sky.Game;
        public static bool ForceRainbow;
        public static bool ForceNight;

        // Postfix on TTH_Weather.Sample: overrides what To the Horizon read from the game's weather.
        public static void WeatherPostfix()
        {
            switch (Weather)
            {
                case Sky.Clear: Set(0.15f, 0f, 0f, 0f, 0.35f); TTH_Weather.Mist = 0f; break;
                case Sky.Rain: Set(0.9f, 0.6f, 0.7f, 0.7f, 0.9f); break;
                case Sky.Storm: Set(1f, 1f, 1f, 1f, 1f); break;
            }
        }

        private static void Set(float coverage, float rain, float towers, float dim, float humidity)
        {
            TTH_Weather.Coverage = coverage;
            TTH_Weather.Rain = rain;
            TTH_Weather.Towers = towers;
            TTH_Weather.Dim = dim;
            TTH_Weather.Humidity = humidity;
        }
    }
}
