using System.Collections.Generic;
using UnityEngine;

namespace HealingKnight.Gameplay.Dialogue
{
    /// <summary>
    /// Toca las VOCES de los diálogos con sus propias bocinas (aparte de los efectos, con su propio volumen).
    /// Cada letra escoge un sonido del banco según la letra (las vocales siempre suenan igual, como en Animal
    /// Crossing) y le cambia un poco el tono al azar. Los espacios y los signos no suenan.
    /// </summary>
    public static class VoicePlayer
    {
        private const int SourceCount = 6;
        private const float MaxPerSecond = 16f;

        private static AudioSource[] sources;
        private static int next;
        private static readonly Dictionary<string, float> lastByVoice = new Dictionary<string, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            sources = null;
            next = 0;
            lastByVoice.Clear();
        }

        /// <summary>La letra número 'index' de una línea acaba de aparecer: suena (si le toca).</summary>
        public static void Letter(VoiceProfile voice, char c, int index, float volumeScale = 1f)
        {
            if (voice == null || !char.IsLetterOrDigit(c)) return;
            if (index % Mathf.Max(1, voice.cadaLetras) != 0) return;
            float now = Time.unscaledTime;
            if (lastByVoice.TryGetValue(voice.id, out float last) && now - last < 1f / MaxPerSecond) return;
            lastByVoice[voice.id] = now;
            AudioClip[] bank = VoiceSynth.Bank(voice);
            if (bank == null || bank.Length == 0) return;
            Play(bank[VariantFor(c, bank.Length)], voice, volumeScale);
        }

        /// <summary>Un sonido suelto de esa voz (para los que no hablan, como el cálculo gigante).</summary>
        public static void Blip(VoiceProfile voice, float volumeScale = 1f)
        {
            if (voice == null) return;
            AudioClip[] bank = VoiceSynth.Bank(voice);
            if (bank == null || bank.Length == 0) return;
            Play(bank[Random.Range(0, bank.Length)], voice, volumeScale);
        }

        private static void Play(AudioClip clip, VoiceProfile voice, float volumeScale)
        {
            if (clip == null) return;
            float volume = Mathf.Clamp01(voice.volumen) * DialogueSettings.VoiceVolume * volumeScale;
            if (volume <= 0.001f) return;
            AudioSource s = NextSource();
            if (s == null) return;
            float v = Mathf.Clamp(voice.variacion, 0f, 0.5f);
            s.pitch = 1f + Random.Range(-v, v);
            s.PlayOneShot(clip, volume);
        }

        /// <summary>Las vocales siempre con el mismo sonido; las consonantes, repartidas.</summary>
        private static int VariantFor(char c, int count)
        {
            char l = char.ToLowerInvariant(c);
            switch (l)
            {
                case 'a': case 'á': return 0 % count;
                case 'e': case 'é': return 1 % count;
                case 'i': case 'í': return 2 % count;
                case 'o': case 'ó': return 3 % count;
                case 'u': case 'ú': case 'ü': return 4 % count;
            }
            return (l * 7) % count;
        }

        private static AudioSource NextSource()
        {
            bool alive = sources != null;
            if (alive) foreach (AudioSource s in sources) if (s == null) { alive = false; break; }
            if (!alive)
            {
                var go = new GameObject("Voces");
                Object.DontDestroyOnLoad(go);
                sources = new AudioSource[SourceCount];
                for (int i = 0; i < SourceCount; i++)
                {
                    AudioSource s = go.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.spatialBlend = 0f;
                    s.priority = 40;               // más importante que los efectos: no se cortan
                    s.ignoreListenerPause = true;  // también suenan en los diálogos que pausan
                    sources[i] = s;
                }
            }
            AudioSource src = sources[next];
            next = (next + 1) % sources.Length;
            return src;
        }
    }
}
