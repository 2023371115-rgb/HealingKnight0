using System;
using UnityEngine;

namespace HealingKnight.Gameplay.Dialogue
{
    /// <summary>
    /// Opciones de los diálogos (se guardan solas en PlayerPrefs y se cambian en "Sonido y diálogos"):
    /// volumen de las voces, velocidad del texto, efectos de las letras y avance automático.
    /// </summary>
    public static class DialogueSettings
    {
        private const string VolumeKey = "hk.voces.volumen", SpeedKey = "hk.voces.velocidad",
            EffectsKey = "hk.voces.efectos", AutoKey = "hk.voces.auto";

        public static readonly string[] SpeedNames = { "Lenta", "Normal", "Rápida", "Inmediata" };
        private static readonly float[] SpeedFactors = { 0.6f, 1f, 1.6f, 1000f };

        public static event Action Changed;

        /// <summary>Volumen de las voces (0-1), aparte de la música y los efectos.</summary>
        public static float VoiceVolume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        /// <summary>0 lenta, 1 normal, 2 rápida, 3 inmediata.</summary>
        public static int TextSpeed
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(SpeedKey, 1), 0, SpeedFactors.Length - 1);
            set { PlayerPrefs.SetInt(SpeedKey, Mathf.Clamp(value, 0, SpeedFactors.Length - 1)); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        public static float SpeedFactor => SpeedFactors[TextSpeed];
        public static bool Instant => TextSpeed == SpeedFactors.Length - 1;

        /// <summary>Letras que vibran, ondulan o rebotan. Apágalo si cuesta leer.</summary>
        public static bool LetterEffects
        {
            get => PlayerPrefs.GetInt(EffectsKey, 1) == 1;
            set { PlayerPrefs.SetInt(EffectsKey, value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        /// <summary>El cuadro de diálogo pasa solo a la siguiente línea después de dar tiempo de leer.</summary>
        public static bool AutoAdvance
        {
            get => PlayerPrefs.GetInt(AutoKey, 0) == 1;
            set { PlayerPrefs.SetInt(AutoKey, value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        }

        /// <summary>Segundos para leer una línea ya escrita (avance automático y globos).</summary>
        public static float ReadingTime(int letters) => Mathf.Clamp(1.4f + letters / 15f, 1.8f, 7f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Changed = null;
    }
}
