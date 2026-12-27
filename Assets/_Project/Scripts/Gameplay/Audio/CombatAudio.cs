using UnityEngine;

namespace HealingKnight.Gameplay.Audio
{
    /// <summary>
    /// Sonidos generales del combate (los de cada medicamento van en su MedicationData).
    /// Vive en Data/Resources/CombatAudio para cargarse solo.
    /// </summary>
    [CreateAssetMenu(menuName = "Healing Knight/Sonidos de combate", fileName = "CombatAudio")]
    public class CombatAudio : ScriptableObject
    {
        public const string ResourcePath = "CombatAudio";

        [Tooltip("Cápsula ineficaz que rebota en gris.")]
        public AudioClip resistSound;

        // Medido con ebur128 sobre los archivos de verdad y las mezclas que arma el juego (ver LEEME, "Calibración
        // del sonido"). Antes la música quedaba 6 dB por debajo de los efectos y los sonidos de jefe llegaban a 0 dBFS
        // (o sea, recortaban). Ahora la música es lo más fuerte de la mezcla y el pico total queda en -3.7 dBFS.
        [Header("Volumen")]
        [Range(0f, 1f)] public float fireVolume = 0.28f;
        [Range(0f, 1f)] public float hitVolume = 0.4f;
        [Range(0f, 1f)] public float resistVolume = 0.4f;
        [Tooltip("Efectos del nivel: ácido, rayos, alvéolos, neuronas, jefes, salto, escudo, bomba...")]
        [Range(0f, 1f)] public float effectsVolume = 0.55f;
        [Tooltip("Disparos y muertes de los enemigos (son muchos: mejor más bajito).")]
        [Range(0f, 1f)] public float enemyVolume = 0.28f;
        [Tooltip("Sonidos propios de jefes y minijefes (carpetas Audio/Resources/SFX/Jefe_...).")]
        [Range(0f, 1f)] public float bossVolume = 0.45f;
        [Tooltip("Sonido de fondo de cada sistema (Ambiente_Digestivo, _Respiratorio, _Nervioso).")]
        [Range(0f, 1f)] public float ambienceVolume = 0.4f;
        [Tooltip("Música de cada nivel (Audio/Resources/Music y MusicAdaptive). Es lo más fuerte de la mezcla.")]
        [Range(0f, 1f)] public float musicVolume = 0.75f;
        [Tooltip("Variación de tono al azar para que no suene repetitivo (0.06 = ±6 %).")]
        [Range(0f, 0.3f)] public float pitchJitter = 0.06f;

        private static CombatAudio cached;
        private static bool loaded;

        public static CombatAudio Instance
        {
            get
            {
                if (!loaded)
                {
                    cached = Resources.Load<CombatAudio>(ResourcePath);
                    loaded = true;
                }
                return cached;
            }
        }

        public static float Effects => Instance != null ? Instance.effectsVolume : 0.55f;
        public static float Enemies => Instance != null ? Instance.enemyVolume : 0.28f;
        public static float Bosses => Instance != null ? Instance.bossVolume : 0.45f;
        /// <summary>Volumen de la música: el base (aquí) por el que eligió el jugador (AudioPrefs).</summary>
        public static float MusicLevel => (Instance != null ? Instance.musicVolume : 0.75f) * AudioPrefs.Music;
        /// <summary>Volumen del ambiente: el base (aquí) por el que eligió el jugador (AudioPrefs).</summary>
        public static float Ambience => (Instance != null ? Instance.ambienceVolume : 0.4f) * AudioPrefs.Ambience;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cached = null;
            loaded = false;
        }
    }
}
