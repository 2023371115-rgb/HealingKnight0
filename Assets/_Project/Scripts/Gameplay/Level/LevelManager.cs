using System.Collections;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Core.Flow;
using HealingKnight.Core.Progression;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>
    /// Dirige un nivel: límites del piso, aparición del jugador, arenas, muerte y reaparición, y la salida.
    /// Al completar el nivel lo marca en el guardado y regresa al mapa del cuerpo.
    /// Si la escena no está en el catálogo (escenas Sandbox), al terminar simplemente se reinicia.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        [Header("Límites del nivel (X = largo; yMin = caída al vacío)")]
        [SerializeField] private Rect levelBounds = new Rect(-10f, -6f, 60f, 20f);

        public PracticeGate.Lessons entranceLessons;

        [Header("Jugador")]
        [SerializeField] private PlayerController playerPrefab;
        [SerializeField] private Vector2 spawnPoint = new Vector2(-7f, 0.1f);
        [SerializeField] private float respawnDelay = 1.5f;

        [Header("Salida")]
        [Tooltip("Al cruzar esta X (sin arenas pendientes) se completa el nivel.")]
        [SerializeField] private float exitX = 48f;
        [SerializeField] private float completeDelay = 2.5f;

        [Header("Medicamentos del nivel")]
        [Tooltip("Los medicamentos que traes en este nivel: SOLO los que sirven contra sus enemigos (lo calcula SceneSetup " +
                 "al regenerar). Vacío = los de siempre (genéricos + el regional).")]
        [SerializeField] private List<MedicationData> levelLoadout = new List<MedicationData>();
        [Tooltip("Un medicamento que solo se da en este nivel (ej. ANTIPARASITARIO en el Corazón, para el T. cruzi).")]
        [SerializeField] private MedicationData levelMedication;
        [Tooltip("El genérico que deja su lugar (si no lo traes, el del nivel se agrega al final).")]
        [SerializeField] private MedicationData replacesMedication;

        [Header("Puntaje y vidas")]
        [Tooltip("Contenedor de datos con el puntaje, las vidas y sus eventos. Vacío = el del catálogo (GameSession.Stats).")]
        [SerializeField] private RunStats stats;

        [Header("Mensajes")]
        [SerializeField, TextArea] private string introMessage;
        [SerializeField] private string completeMessage = "¡ZONA DESINFECTADA!";

        private readonly List<ArenaZone> arenas = new List<ArenaZone>();
        private PlayerController player;
        private float checkpointX;
        private bool completed;
        private float elapsed;
        private bool countsForRecords = true;
        private Object localCheckpointOwner;
        private Vector2 localCheckpoint;

        /// <summary>CONTRARRELOJ: segundos jugados en este nivel (la pausa no cuenta).</summary>
        public float Elapsed => elapsed;

        public static LevelManager Current { get; private set; }
        public Rect LevelBounds => levelBounds;
        public float ExitX => exitX;
        public MedicationData LevelMedication => levelMedication;
        public IReadOnlyList<MedicationData> LevelLoadout => levelLoadout;
        public MedicationData ReplacesMedication => replacesMedication;
        public RunStats Stats => stats;
        /// <summary>Se acabaron las vidas: ya no reaparece (la pantalla de Game Over decide).</summary>
        public bool IsGameOver { get; private set; }

        /// <summary>
        /// Cosas que impiden terminar el nivel aunque llegues a la salida (la persecución de la lombriz hasta que huye).
        /// Se agregan con Block y se quitan con Unblock.
        /// </summary>
        public static readonly System.Collections.Generic.HashSet<Object> ExitBlockers = new System.Collections.Generic.HashSet<Object>();
        public static void Block(Object who) { if (who != null) ExitBlockers.Add(who); }
        public static void Unblock(Object who) => ExitBlockers.Remove(who);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBlockers() => ExitBlockers.Clear();

        private void Awake()
        {
            Current = this;
            WalkableArea.SetLevelBounds(levelBounds);
            GameSession.RegisterActiveLevel(SceneManager.GetActiveScene().name);
            #pragma warning disable CS0618 // La API cambia entre versiones de Unity 6; esta sigue funcionando.
            arenas.AddRange(FindObjectsByType<ArenaZone>(FindObjectsSortMode.None));
#pragma warning restore CS0618
            arenas.Sort((a, b) => a.triggerX.CompareTo(b.triggerX));
            checkpointX = spawnPoint.x;
            if (stats == null) stats = GameSession.Stats;
            if (stats != null)
            {
                stats.BeginLevel();
                gameObject.AddComponent<ScoreKeeper>().Init(stats);   // puntos por enemigo derrotado
            }
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (player != null && player.Health != null) player.Health.Died -= OnPlayerDied;
            foreach (ArenaZone a in arenas)
                if (a != null) a.Cleared -= OnArenaCleared;
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player == null && playerPrefab != null)
                player = Instantiate(playerPrefab, new Vector3(spawnPoint.x, spawnPoint.y, 0f), Quaternion.identity);

            if (player == null)
            {
                Debug.LogError("[LevelManager] No hay jugador en la escena ni prefab asignado.", this);
                return;
            }

            player.Motor.Teleport(spawnPoint);
            if ((levelMedication != null || levelLoadout.Count > 0) && player.Shooter != null) player.Shooter.BuildLoadout();
            player.Health.Died += OnPlayerDied;
            foreach (ArenaZone a in arenas) a.Cleared += OnArenaCleared;

            if (!string.IsNullOrEmpty(introMessage)) GameplayEvents.RaiseMessage(introMessage);
            PracticeGate.Create(player, spawnPoint, entranceLessons);
        }

        private float lastSafeY = float.NaN;

        private void Update()
        {
            // Recuerda a qué altura estabas parado por última vez: al reaparecer se busca el piso más parecido (y no,
            // por ejemplo, la parte de ARRIBA de la encía del techo en la Boca).
            if (player != null && player.Health.IsAlive && player.Motor.IsGrounded) lastSafeY = player.Position.y;
            if (!completed) elapsed += Time.deltaTime;
            if (completed || player == null || !player.Health.IsAlive) return;
            if (player.Position.x < exitX) return;
            if (ExitBlockers.Count > 0) return;   // algo del nivel todavía no termina (ej. la lombriz no ha huido)

            foreach (ArenaZone a in arenas)
            {
                if (a.triggerX < exitX && !a.IsCleared) return; // aún quedan arenas por limpiar
            }

            StartCoroutine(CompleteLevel());
        }

        /// <summary>
        /// Termina el nivel YA, sin cruzar la salida (el jefe final: al caer el Homúnculo se guarda y regresas al mapa).
        /// No hace nada si ya se completó.
        /// </summary>
        public void CompleteNow()
        {
            if (completed || player == null) return;
            StartCoroutine(CompleteLevel());
        }

        /// <summary>
        /// Este intento ya no cuenta para el contrarreloj (por ejemplo, el Paciente 000 al "Reintentar" desde la fase
        /// donde ibas: sería trampa contra el récord).
        /// </summary>
        public void ExcludeFromTimeRecords() => countsForRecords = false;

        /// <summary>¿Este intento cuenta para el contrarreloj? (el HUD esconde el reloj si no).</summary>
        public bool CanRecordTime => countsForRecords;

        /// <summary>
        /// Punto de regreso EXACTO mientras estás en una parte del nivel (el último recuerdo real que pisaste en el camino
        /// de memoria del hipocampo). Si mueres, reapareces ahí en vez del punto de regreso normal. 'owner' es quien lo
        /// puso; solo él lo quita.
        /// </summary>
        public void SetLocalCheckpoint(Object owner, Vector2 position)
        {
            if (owner == null) return;
            localCheckpointOwner = owner;
            localCheckpoint = position;
        }

        public void ClearLocalCheckpoint(Object owner)
        {
            if (owner != null && localCheckpointOwner == owner) localCheckpointOwner = null;
        }

        /// <summary>Recuperas tus vidas de inicio (minijefes de los niveles largos). Devuelve true si te dio alguna.</summary>
        public bool RefillLives() => stats != null && stats.RefillLives();

        /// <summary>Punto de reaparición nuevo (por ejemplo, la placa de Peyer). Solo avanza, nunca regresa.</summary>
        public void SetCheckpoint(float x) => checkpointX = Mathf.Max(checkpointX, x);

        /// <summary>Lista de arenas del nivel (para la Sala de jefes).</summary>
        public IReadOnlyList<ArenaZone> Arenas => arenas;

        /// <summary>
        /// Solo para pruebas (Sala de jefes): lleva al jugador a esa X, saltándose las arenas anteriores, y deja ahí el
        /// punto de regreso. 'floorY' es la altura de referencia para buscar piso (NaN = en el aire: la nave).
        /// </summary>
        public void DebugJumpTo(float x, float floorY, ArenaZone keep = null)
        {
            PlayerController player = PlayerController.Current;
            if (player == null) return;
            foreach (ArenaZone a in arenas)
                if (a != null && a != keep && a.triggerX < x + 1f) a.DebugSkip();
            checkpointX = x;
            Vector2 at;
            if (float.IsNaN(floorY)) at = new Vector2(x, player.Position.y);
            else
            {
                lastSafeY = floorY;
                at = RespawnPoint(x);
            }
            player.Respawn(at);
        }

        private void OnArenaCleared(ArenaZone arena)
        {
            checkpointX = Mathf.Max(checkpointX, arena.rightBound - 2f);
        }

        private void OnPlayerDied()
        {
            GameplayEvents.RaisePlayerDefeated();
            // Cada muerte cuesta una vida. Sin vidas: GAME OVER (lo avisa el canal de eventos del RunStats y la
            // pantalla de Game Over ofrece reintentar el nivel o volver al mapa). Sin RunStats: vidas infinitas.
            if (stats != null && !stats.LoseLife())
            {
                IsGameOver = true;
                return;
            }
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(respawnDelay);

            // Un punto de regreso exacto (camino de memoria): ahí mismo, sin buscar piso.
            if (localCheckpointOwner != null)
            {
                player.Respawn(localCheckpoint);
                yield break;
            }

            float respawnX = checkpointX;
            foreach (ArenaZone a in arenas)
            {
                if (a.IsRunning)
                {
                    respawnX = a.RespawnX;
                    a.ResetArena();
                }
            }

            // Reaparece cayendo desde arriba, un poco antes de la arena para que esta vuelva a activarse al avanzar.
            Vector2 at = RespawnPoint(respawnX - 1f);
            player.Respawn(at);
        }

        /// <summary>
        /// Dónde reaparecer cerca de esa X: un poco arriba de un piso sólido (no de una plataforma de un solo sentido)
        /// que tenga espacio libre encima, el MÁS PARECIDO a la altura donde estabas parado antes de morir. Así no
        /// apareces encima de un techo (la encía de la Boca) y funciona en partes altas (el colon transverso). Si ahí
        /// no hay piso razonable (un hueco), busca un poco más atrás.
        /// </summary>
        private Vector2 RespawnPoint(float x)
        {
            float reference = float.IsNaN(lastSafeY) ? spawnPoint.y : lastSafeY;
            for (int step = 0; step <= 12; step++)
            {
                float tryX = x - step * 0.75f;
                if (FloorNear(tryX, reference, out float y) && y < reference + 4f) return new Vector2(tryX, y + 2.5f);
            }
            return new Vector2(x, FloorNear(x, reference, out float any) ? any + 2.5f : spawnPoint.y + 3f);
        }

        private bool FloorNear(float x, float reference, out float floorY)
        {
            floorY = 0f;
            bool found = false;
            float best = float.MaxValue;
            RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(x, levelBounds.yMax + 30f), Vector2.down, levelBounds.height + 60f, 1 << PhysicsLayers.Ground);
            foreach (RaycastHit2D h in hits)
            {
                if (h.collider == null || h.collider.usedByEffector || h.point.y < levelBounds.yMin) continue;
                // Tiene que caber el jugador encima (si no, es la parte de abajo de algo).
                if (Physics2D.OverlapBox(h.point + new Vector2(0f, 1.3f), new Vector2(0.6f, 2.2f), 0f, 1 << PhysicsLayers.Ground) != null) continue;
                float d = Mathf.Abs(h.point.y - reference);
                if (d < best) { best = d; floorY = h.point.y; found = true; }
            }
            return found;
        }

        private IEnumerator CompleteLevel()
        {
            completed = true;
            if (stats != null) stats.AwardLevelClear();   // bono por terminar + por cada vida que quedó
            player.Input.Blocked = true;
            player.Motor.SetHorizontalVelocity(0f);
            GameplayEvents.RaiseLevelCompleted();
            if (!string.IsNullOrEmpty(completeMessage)) GameplayEvents.RaiseMessage(completeMessage);
            // Contrarreloj: tu tiempo y si es récord (un intento que no cuenta solo muestra el tiempo).
            if (!countsForRecords)
                GameplayEvents.RaiseMessage($"Tiempo: {GameSession.FormatTime(elapsed)}  (este intento no cuenta para el récord)");
            else
            {
                GameSession.ReportLevelTime(elapsed);
                float best = GameSession.CurrentLevel != null ? GameSession.Save.BestTime(GameSession.CurrentLevel.id) : 0f;
                bool record = GameSession.CurrentLevel != null && (best <= 0f || elapsed < best);
                GameplayEvents.RaiseMessage($"Tiempo: {GameSession.FormatTime(elapsed)}" +
                    (record ? (best > 0f ? $"  ¡NUEVO RÉCORD! (antes {GameSession.FormatTime(best)})" : "  ¡Primer récord!") : $"  (récord: {GameSession.FormatTime(best)})"));
            }

            // El progreso se guarda YA (aunque algo pause el juego o lo cierren antes de volver al mapa), y la espera es en
            // tiempo real: si otra pantalla pone el juego en pausa (timeScale 0), igual se regresa al mapa.
            bool hasLevel = GameSession.CurrentLevel != null;
            if (hasLevel) GameSession.CompleteCurrentLevel();

            yield return new WaitForSecondsRealtime(completeDelay);
            // Si un jefe se está despidiendo en un cuadro de diálogo, se le deja terminar.
            while (Dialogue.DialogueEvents.IsBlocking) yield return null;

            if (hasLevel)
            {
                Time.timeScale = 1f;
                GameSession.GoToBodyMap();
            }
            else
            {
                GameSession.ReloadCurrentScene();
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.8f);
            Vector3 c = new Vector3(levelBounds.center.x, levelBounds.center.y, 0f);
            Gizmos.DrawWireCube(c, new Vector3(levelBounds.width, levelBounds.height, 0f));
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(new Vector3(spawnPoint.x, spawnPoint.y, 0f), 0.3f);
            Gizmos.color = Color.green;
            Gizmos.DrawLine(new Vector3(exitX, levelBounds.yMin, 0f), new Vector3(exitX, levelBounds.yMin + 10f, 0f));
        }
    }
}
