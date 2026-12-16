using System;
using UnityEngine;

namespace HealingKnight.Gameplay.Audio
{
    /// <summary>
    /// Volúmenes que elige el JUGADOR (se guardan solos en PlayerPrefs; se cambian en "Sonido y diálogos"):
    /// música, efectos y ambiente, de 0 a 1 (1 = como lo mezclamos). Se multiplican sobre los volúmenes base de
    /// CombatAudio. El volumen de las VOCES sigue en DialogueSettings (no se duplica).
    /// </summary>
    public static class AudioPrefs
    {
        private const string MusicKey = "hk.audio.musica", EffectsKey = "hk.audio.efectos", AmbienceKey = "hk.audio.ambiente";

        public static event Action Changed;

        private static float music = -1f, effects = -1f, ambience = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            music = effects = ambience = -1f;
            Changed = null;
        }

        public static float Music
        {
            get => Get(ref music, MusicKey);
            set => Set(ref music, MusicKey, value);
        }

        public static float Effects
        {
            get => Get(ref effects, EffectsKey);
            set => Set(ref effects, EffectsKey, value);
        }

        public static float Ambience
        {
            get => Get(ref ambience, AmbienceKey);
            set => Set(ref ambience, AmbienceKey, value);
        }

        // Se leen de PlayerPrefs una sola vez (Sfx los usa en cada sonido).
        private static float Get(ref float cache, string key)
        {
            if (cache < 0f) cache = Mathf.Clamp01(PlayerPrefs.GetFloat(key, 1f));
            return cache;
        }

        private static void Set(ref float cache, string key, float value)
        {
            cache = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(key, cache);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
