using System.Collections.Generic;
using UnityEngine;

namespace TTHFerchoFX
{
    // Engines become audible from about `range` metres and grow louder as they close in.
    // Two things fade a game engine sound: the game's own volume (RepetativeSoundTweak, an exponential
    // that reaches 0.2 % at AS.maxDistance) and Unity's rolloff. maxDistance is set to 3x range so the
    // game's fade stays gentle, and a custom rolloff curve does the real shaping, reaching 0 at range.
    public class EngineRange : MonoBehaviour
    {
        private const float Stretch = 3f;
        private readonly Dictionary<AudioSource, float> original = new Dictionary<AudioSource, float>();
        private readonly List<AudioSource> gone = new List<AudioSource>();
        private AnimationCurve curve;
        private float next;

        private void Start()
        {
            // x = distance / maxDistance. Loud up close, falling smoothly to silence at 1/Stretch (= range).
            var keys = new List<Keyframe>();
            for (int i = 0; i <= 12; i++)
            {
                float x = i / 12f / Stretch;
                float u = 1f - x * Stretch;
                keys.Add(new Keyframe(x, Mathf.Pow(u, 1.6f)));
            }
            keys.Add(new Keyframe(1f, 0f));
            curve = new AnimationCurve(keys.ToArray());
        }

        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f;
            float range = FerchoConfig.Get().D.EngineRange;

            // ponytail: scene-wide scan once a second; fine for a few hundred sources, hook AudioSourceMaker if it shows up in profiles.
            foreach (AudioSource a in FindObjectsOfType<AudioSource>())
            {
                if (!a.loop || a.spatialBlend < 0.5f) continue;
                if (!original.TryGetValue(a, out float orig))
                {
                    orig = a.maxDistance;
                    if (orig > 1000f) continue; // already a long-range sound, not ours to touch
                    original.Add(a, orig);
                }
                if (range <= orig) continue;
                a.maxDistance = range * Stretch;
                if (a.rolloffMode != AudioRolloffMode.Custom)
                {
                    a.rolloffMode = AudioRolloffMode.Custom;
                    a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, curve);
                }
            }

            gone.Clear();
            foreach (var a in original.Keys) if (a == null) gone.Add(a);
            foreach (var a in gone) original.Remove(a);
        }
    }
}
