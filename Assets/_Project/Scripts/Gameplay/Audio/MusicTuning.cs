using UnityEngine;

namespace HealingKnight.Gameplay.Audio
{
    /// <summary>
    /// AJUSTES de la música adaptativa (Data/Resources/MusicTuning.asset). Se pueden cambiar en el Inspector con el
    /// juego corriendo y se oyen al momento. Si el archivo no existe, se usan estos mismos valores.
    ///
    /// La INTENSIDAD (0 calma … 1 pelea fuerte) decide qué capas suenan; no es el volumen. Se calcula así:
    ///   enemigos cerca (pesados por distancia) + los que te persiguen o atacan + daño recibido
    ///   → con arena cerrada, mínimo 'arena' (+ oleada) → con élite cerca, mínimo 'elite'
    ///   → con minijefe 'miniBoss' → con jefe 1 (en la Médula sube por tramo).
    /// Sube rápido, espera y baja lento (suavizado); los ESTADOS (Exploración, Peligro, Combate…) usan histéresis.
    /// </summary>
    [CreateAssetMenu(menuName = "Healing Knight/Ajustes de música", fileName = "MusicTuning")]
    public class MusicTuning : ScriptableObject
    {
        public const string ResourcePath = "MusicTuning";

        [Header("Intensidad: enemigos")]
        [Tooltip("A qué distancia (u) un enemigo ya cuenta para la música.")]
        public float nearRadius = 11f;
        [Tooltip("Más cerca que esto, un enemigo cuenta completo; en la orilla de nearRadius cuenta 'farWeight'.")]
        public float closeRadius = 4f;
        [Range(0f, 1f)] public float farWeight = 0.4f;
        [Tooltip("Intensidad con el primer enemigo cerca (entra el Bajo).")]
        [Range(0f, 1f)] public float firstEnemy = 0.35f;
        [Tooltip("Cuánto suma cada enemigo más (pesado por distancia).")]
        [Range(0f, 0.3f)] public float perEnemy = 0.08f;
        [Tooltip("Tope de lo que suman los enemigos solos (sin arena).")]
        [Range(0f, 1f)] public float enemiesMax = 0.7f;
        [Tooltip("Extra si el enemigo más cercano está pegado a ti (closeRadius).")]
        [Range(0f, 0.3f)] public float closeBonus = 0.06f;
        [Tooltip("Extra por cada enemigo que te persigue.")]
        [Range(0f, 0.2f)] public float chasing = 0.03f;
        [Tooltip("Extra por cada enemigo que te está atacando (preparando o lanzando el golpe).")]
        [Range(0f, 0.2f)] public float attacking = 0.06f;
        [Tooltip("Tope de persecución + ataque.")]
        [Range(0f, 0.5f)] public float aggressionMax = 0.15f;
        [Tooltip("Golpe de intensidad al recibir daño; se va en 'damageFade' segundos.")]
        [Range(0f, 0.5f)] public float damage = 0.12f;
        public float damageFade = 4f;

        [Header("Intensidad: peleas")]
        [Tooltip("Mínimo mientras hay una arena cerrada.")]
        [Range(0f, 1f)] public float arena = 0.7f;
        [Tooltip("Extra en arena según la oleada (0 en la primera, completo en la última).")]
        [Range(0f, 0.3f)] public float waves = 0.12f;
        [Tooltip("Extra en arena por cada enemigo cerca (hasta 5).")]
        [Range(0f, 0.1f)] public float arenaPerEnemy = 0.04f;
        [Tooltip("Mínimo con un ÉLITE revelado cerca.")]
        [Range(0f, 1f)] public float elite = 0.78f;
        [Tooltip("Intensidad con un minijefe (sobre su versión reducida del tema de jefe).")]
        [Range(0f, 1f)] public float miniBoss = 0.9f;
        [Tooltip("Médula: intensidad de la carrera en el tramo 1 (sube hasta 1 en el tramo 5).")]
        [Range(0f, 1f)] public float surfFirstTramo = 0.75f;

        [Header("Suavizado y estados")]
        public float riseSeconds = 1.2f;
        public float fallSeconds = 4f;
        [Tooltip("Cuánto espera antes de empezar a bajar.")]
        public float holdSeconds = 3f;
        [Tooltip("Umbrales de intensidad de los estados Peligro, Combate y Combate intenso.")]
        [Range(0f, 1f)] public float dangerThreshold = 0.2f, combatThreshold = 0.5f, intenseThreshold = 0.8f;
        [Tooltip("Histéresis: para bajar de estado hay que quedar este margen abajo del umbral.")]
        [Range(0f, 0.3f)] public float hysteresis = 0.08f;
        [Tooltip("Tiempo mínimo en un estado antes de cambiar a otro.")]
        public float minStateSeconds = 1.5f;

        [Header("Poca vida")]
        [Tooltip("Con esta vida (fracción) empieza el filtro y el latido…")]
        [Range(0f, 1f)] public float lowHealthStart = 0.35f;
        [Tooltip("…y con esta ya están completos.")]
        [Range(0f, 1f)] public float lowHealthFull = 0.15f;
        [Tooltip("Corte del filtro (Hz) con la vida al mínimo: la música se oye 'bajo el agua'.")]
        public float lowHealthCutoff = 900f;
        [Range(0f, 1f)] public float heartVolume = 0.8f;
        [Tooltip("El latido se acelera con el peligro (1 = igual, 1.35 = 35 % más rápido).")]
        [Range(1f, 2f)] public float heartMaxPitch = 1.35f;

        [Header("Remates y ducking")]
        [Tooltip("Volumen de la canción mientras suena un remate de victoria o la entrada de un jefe.")]
        [Range(0f, 1f)] public float stingerDuck = 0.22f;
        [Tooltip("Volumen de la canción mientras suena el remate de un élite (más corto y discreto).")]
        [Range(0f, 1f)] public float eliteDuck = 0.6f;
        [Range(0f, 1f)] public float eliteStingerVolume = 0.85f;

        [Header("Ambiente según el estado (1 = completo)")]
        [Range(0f, 1f)] public float ambienceExploring = 1f;
        [Range(0f, 1f)] public float ambienceDanger = 0.85f, ambienceCombat = 0.65f, ambienceIntense = 0.5f, ambienceBoss = 0.45f;
        [Range(0f, 1f)] public float ambienceDuringStinger = 0.5f;

        [Header("Minijefes")]
        [Tooltip("Capas del tema de jefe con un minijefe (Ambiente, Armonía, Melodía, Bajo, Percusión, Combate): la " +
                 "melodía principal se guarda para el jefe de verdad.")]
        public float[] miniBossLayers = { 0.7f, 0.85f, 0f, 1f, 1f, 0.6f };

        [Header("Variaciones entre vueltas del loop (solo canción del nivel)")]
        public bool variations = true;
        [Tooltip("Vuelta 2 de cada 3: la melodía descansa en la parte A (8 compases) si estás explorando o en peligro.")]
        [Range(0f, 1f)] public float melodyRest = 0.35f;
        [Tooltip("Vuelta 3 de cada 3: el bajo se aparta los primeros 4 compases si estás explorando.")]
        [Range(0f, 1f)] public float bassBreak = 0.35f;

        [Header("Reacciones de la biología (cada una se puede apagar)")]
        [Tooltip("Circulatorio: cada latido del nivel acentúa la percusión y el bajo.")]
        public bool heartAccents = true;
        [Range(0f, 1f)] public float heartAccent = 0.35f;
        [Tooltip("Respiratorio: los pads (Ambiente y Armonía) respiran despacio, al ritmo de los alvéolos.")]
        public bool lungBreath = true;
        [Range(0f, 0.5f)] public float lungDepth = 0.12f;
        public float lungCycle = 5.5f;
        [Tooltip("Digestivo: las contracciones (peristalsis, movimiento de masa) suben la intensidad y dan un acento.")]
        public bool stomachContractions = true;
        [Range(0f, 1f)] public float contraction = 0.75f;
        [Tooltip("Nervioso: los impulsos (nodos de Ranvier) dan un acento.")]
        public bool nerveImpulses = true;
        [Range(0f, 1f)] public float impulseAccent = 0.5f;
        [Tooltip("Cuánto suben Percusión y Bajo en un acento completo (0.3 = 30 %).")]
        [Range(0f, 1f)] public float accentBoost = 0.3f;
        public float accentSeconds = 0.3f;

        [Header("Pelea final (Paciente 000)")]
        [Tooltip("En las salas de metástasis el tema del Homúnculo se oye lejos: filtro (Hz) y melodía baja.")]
        public float metastasisCutoff = 2200f;
        [Range(0f, 1f)] public float metastasisMelody = 0.25f;

        private static MusicTuning cached;
        private static bool loaded;

        public static MusicTuning Current
        {
            get
            {
                if (!loaded || cached == null)
                {
                    cached = Resources.Load<MusicTuning>(ResourcePath);
                    if (cached == null) cached = CreateInstance<MusicTuning>();
                    loaded = true;
                }
                return cached;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cached = null;
            loaded = false;
        }
    }
}
