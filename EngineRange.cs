using System.Collections.Generic;
using UnityEngine;

namespace TTHFerchoFX
{
    // The game builds engine sources with maxDistance 300 m and fades them to 0.2 % there
    // (RepetativeSoundTweak reads AS.maxDistance), so raising maxDistance on looping 3D sources
    // carries engines further through the game's own falloff.
    public class EngineRange : MonoBehaviour
    {
        private readonly Dictionary<AudioSource, float> original = new Dictionary<AudioSource, float>();
        private readonly List<AudioSource> gone = new List<AudioSource>();
        private float next;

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
                a.maxDistance = Mathf.Max(orig, range);
            }

            gone.Clear();
            foreach (var a in original.Keys) if (a == null) gone.Add(a);
            foreach (var a in gone) original.Remove(a);
        }
    }
}
