using System.Collections;
using System.Collections.Generic;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.CameraSystem;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using HealingKnight.Gameplay.Dialogue;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// DIRECTOR de la pelea final (escena del Paciente 000). Lo arma SceneSetup con la arena y las 6 salas.
    ///  - Al cruzar la entrada se cierra la arena, sale el Homúnculo y empieza la fase 1.
    ///  - Al terminar cada fase (1-3) abre dos PORTALES de metástasis (salas 1-2, 3-4, 5-6); al limpiar las dos, el
    ///    jefe se transforma en la siguiente. Cada sala limpia deja un suero en la arena.
    ///  - Si mueres: en una sala, repites esa sala; en la arena, vuelves a la orilla y el jefe al principio de su fase.
    ///  - PUNTO DE REGRESO entre intentos: si se acaban las vidas y das "Reintentar", empiezas en la fase (o las salas)
    ///    donde ibas, sin la presentación. Se olvida al salir al mapa.
    ///  - Al caer el Homúnculo: sus últimas palabras, la nota de NODO y se completa el nivel.
    /// </summary>
    public class HomunculusFight : MonoBehaviour
    {
        [SerializeField] private EnemyHealth bossPrefab;
        [SerializeField] private float triggerX = 26f;
        [SerializeField] private float arenaLeft = 24f, arenaRight = 54f, floorY = 0f, bossX = 39f;
        [SerializeField] private Vector2[] portalSpots = { new Vector2(27f, 0f), new Vector2(51f, 0f) };
        [Tooltip("Las 6 salas en orden: Pulmón, Estómago (fase 1) · Médula, Arteria (fase 2) · Hipocampo, Amígdalas (fase 3).")]
        [SerializeField] private MetastasisRoom[] rooms = new MetastasisRoom[0];

        /// <summary>Lo arma SceneSetup (la escena se guarda con estos valores).</summary>
        public void Configure(EnemyHealth boss, float trigger, float left, float right, float floor, float homeX, Vector2[] portalPoints,
            MetastasisRoom[] roomList)
        {
            bossPrefab = boss;
            triggerX = trigger;
            arenaLeft = left;
            arenaRight = right;
            floorY = floor;
            bossX = homeX;
            portalSpots = portalPoints;
            rooms = roomList;
        }

        // Donde reapareces (y empiezas un reintento): fuera del portal de la orilla, lejos del jefe y debajo de donde
        // el vaso de abajo de la fase 3 ya va subiendo a la pared.
        private float SafeX => arenaLeft + 4.5f;

        // Punto de regreso entre reintentos (la escena se recarga; esto sobrevive mientras no salgas del nivel).
        private static int resumePhase;
        private static bool resumeAtMetastasis;
        private static int clearedRooms;

        private HomunculusBoss boss;
        private PlayerController hooked;
        private MetastasisRoom activeRoom;
        private MetastasisPortal activePortal;
        private readonly List<MetastasisPortal> portals = new List<MetastasisPortal>();
        private int pending;
        private bool started, ended, busy, toldPortals;
        private Transform gate;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ClearRetryCheckpoint();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void HookScenes()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // Cualquier otra escena (el mapa, el menú) borra el punto de regreso.
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && (scene.name == null || !scene.name.StartsWith("Final_"))) ClearRetryCheckpoint();
        }

        public static void ClearRetryCheckpoint()
        {
            resumePhase = 0;
            resumeAtMetastasis = false;
            clearedRooms = 0;
        }

        private void Awake()
        {
            for (int i = 0; i < rooms.Length; i++)
                if (rooms[i] != null) rooms[i].Cleared += OnRoomCleared;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < rooms.Length; i++)
                if (rooms[i] != null) rooms[i].Cleared -= OnRoomCleared;
            Hook(null);
            if (GameCamera.Override != null) GameCamera.Override = null;
        }

        private void Update()
        {
            PlayerController p = PlayerController.Current;
            if (p != hooked) Hook(p);
            if (started || p == null || !p.Health.IsAlive) return;

            // Reintento: directo a la fase donde ibas (sin pasillo ni presentación).
            if (resumePhase >= 2 || resumeAtMetastasis)
            {
                if (LevelManager.Current != null) LevelManager.Current.ExcludeFromTimeRecords();
                Begin(Mathf.Max(1, resumePhase), resumeAtMetastasis);
                p.Motor.Teleport(new Vector2(SafeX, floorY + 0.1f));
                SnapCamera(SafeX);
                GameplayEvents.RaiseMessage("NODO: Regresamos a la última fase. Este intento no cuenta para el contrarreloj.");
                return;
            }
            if (p.Position.x >= triggerX) Begin(1, false);
        }

        private void Hook(PlayerController p)
        {
            if (hooked != null) hooked.Respawned -= OnRespawned;
            hooked = p;
            if (hooked != null) hooked.Respawned += OnRespawned;
        }

        // ================================================================== la pelea

        private void Begin(int phase, bool atMetastasis)
        {
            started = true;
            HomunculusClone.ClearAll();   // los cazadores del pasillo se quedan del otro lado de la membrana
            WalkableArea.Lock(arenaLeft, arenaRight);
            if (LevelManager.Current != null) LevelManager.Current.SetCheckpoint(SafeX);
            StartCoroutine(CloseGate());
            if (bossPrefab == null) { Debug.LogError("[HomunculusFight] Falta el prefab del Homúnculo.", this); return; }
            EnemyHealth e = Instantiate(bossPrefab, new Vector3(bossX, floorY, 0f), Quaternion.identity);
            boss = e.GetComponent<HomunculusBoss>();
            if (boss == null) { Debug.LogError("[HomunculusFight] El prefab no tiene HomunculusBoss.", this); return; }
            boss.ThresholdReached += OnThreshold;
            boss.PhaseStarted += OnPhaseStarted;
            boss.Health.Died += OnBossDied;
            boss.Begin(arenaLeft, arenaRight, phase, atMetastasis);
        }

        private void OnPhaseStarted(int phase)
        {
            if (phase >= 2) { resumePhase = phase; resumeAtMetastasis = false; }
        }

        private void OnThreshold(int phase)
        {
            resumePhase = phase;
            resumeAtMetastasis = true;
            int first = (phase - 1) * 2;
            pending = 0;
            for (int i = 0; i < 2; i++)
            {
                int index = first + i;
                if (index >= rooms.Length || rooms[index] == null || (clearedRooms & (1 << index)) != 0) continue;
                pending++;
                StartCoroutine(OpenPortal(rooms[index], portalSpots[Mathf.Min(i, portalSpots.Length - 1)], 1f + i * 0.5f));
            }
            if (!toldPortals && pending > 0)
            {
                toldPortals = true;
                GameplayEvents.RaiseMessage("NODO: ¡Mandó pedazos a otros órganos: METÁSTASIS! Entra a los PORTALES y revienta cada semilla. Él no puede pelear mientras tanto.");
            }
            if (pending == 0) StartCoroutine(NextPhaseSoon());
        }

        private IEnumerator OpenPortal(MetastasisRoom room, Vector2 spot, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (ended) yield break;
            portals.Add(MetastasisPortal.Create(new Vector2(spot.x, floorY), room, this));
        }

        /// <summary>El jugador tocó un portal: fundido, a la sala.</summary>
        public void EnterRoom(MetastasisPortal portal)
        {
            if (busy || portal == null || portal.Room == null) { if (portal != null) portal.SetLocked(false); return; }
            StartCoroutine(GoToRoom(portal));
        }

        private IEnumerator GoToRoom(MetastasisPortal portal)
        {
            busy = true;
            foreach (MetastasisPortal p in portals) if (p != null) p.SetLocked(true);
            ScreenFade fade = ScreenFade.Instance;
            fade.FadeTo(1f, 0.25f);
            while (!fade.Done) yield return null;
            activePortal = portal;
            activeRoom = portal.Room;
            activeRoom.Enter(true);
            AdaptiveMusic.SetMuffled(true);   // en la metástasis el tema del Homúnculo se oye lejos
            fade.FadeTo(0f, 0.35f);
            busy = false;
        }

        private void OnRoomCleared(MetastasisRoom room)
        {
            int index = System.Array.IndexOf(rooms, room);
            if (index >= 0) clearedRooms |= 1 << index;
            StartCoroutine(ReturnFromRoom(room));
        }

        private IEnumerator ReturnFromRoom(MetastasisRoom room)
        {
            busy = true;
            yield return new WaitForSeconds(1.8f);
            ScreenFade fade = ScreenFade.Instance;
            fade.FadeTo(1f, 0.3f);
            while (!fade.Done) yield return null;
            room.Leave();
            AdaptiveMusic.SetMuffled(false);
            activeRoom = null;
            Vector2 spot = activePortal != null ? (Vector2)activePortal.transform.position : new Vector2(SafeX, floorY);
            if (activePortal != null) { portals.Remove(activePortal); activePortal.Close(); }
            activePortal = null;
            WalkableArea.Lock(arenaLeft, arenaRight);
            PlayerController p = PlayerController.Current;
            if (p != null)
            {
                p.Motor.Teleport(new Vector2(spot.x, floorY + 0.1f));
                p.Motor.SetVelocity(Vector2.zero);
            }
            SnapCamera(spot.x);
            SpawnSerum(new Vector2(Mathf.Clamp(spot.x + (spot.x < bossX ? 2.5f : -2.5f), arenaLeft + 1f, arenaRight - 1f), floorY + 1.1f));
            foreach (MetastasisPortal other in portals) if (other != null) other.SetLocked(false);
            fade.FadeTo(0f, 0.4f);
            busy = false;
            pending = Mathf.Max(0, pending - 1);
            if (pending == 0) StartCoroutine(NextPhaseSoon());
        }

        private IEnumerator NextPhaseSoon()
        {
            yield return new WaitForSeconds(1.2f);
            if (boss != null && !ended) boss.ContinueAfterMetastasis();
        }

        /// <summary>Murió y reapareció: en una sala, la repite; en la arena, el jefe vuelve al principio de su fase.</summary>
        private void OnRespawned(Vector2 at)
        {
            if (ended || !started) return;
            if (activeRoom != null)
            {
                // Ya la habías limpiado (te pegó algo que quedaba volando): solo vuelves a la entrada; ya nos vamos.
                if (activeRoom.IsCleared) activeRoom.PutPlayerAtEntry();
                else activeRoom.Restart();
                return;
            }
            PlayerController p = PlayerController.Current;
            WalkableArea.Lock(arenaLeft, arenaRight);
            if (p != null) p.Motor.Teleport(new Vector2(SafeX, floorY + 0.1f));
            SnapCamera(SafeX);
            foreach (MetastasisPortal portal in portals) if (portal != null) portal.SetLocked(false);
            if (boss != null) boss.ResetAfterPlayerDeath();
        }

        // ================================================================== final

        private void OnBossDied(EnemyHealth _)
        {
            ended = true;
            ClearRetryCheckpoint();
            foreach (MetastasisPortal p in portals) if (p != null) p.Close();
            portals.Clear();
            StartCoroutine(Outro());
        }

        private IEnumerator Outro()
        {
            yield return new WaitForSeconds(0.8f);
            // La última conversación (pausa el juego). La nota sobre el cáncer de verdad va en el final del juego.
            bool talked = false;
            DialogueEvents.Raise(HomunculusBoss.Speaker, "final", null, () => talked = true);
            while (!talked) yield return null;
            // En sus últimos instantes vuelve a hacer el mismo sonido de bebé de su primera aparición...
            yield return new WaitForSecondsRealtime(0.5f);
            DialogueEvents.Babble("homunculo_1", 3);
            yield return new WaitForSecondsRealtime(1.6f);
            // ...y después, silencio absoluto.
            Music.SilenceNow();
            yield return new WaitForSecondsRealtime(3.5f);
            if (LevelManager.Current != null) LevelManager.Current.CompleteNow();
        }

        // ================================================================== piezas

        /// <summary>La entrada de la arena se cierra con una membrana de carne.</summary>
        private IEnumerator CloseGate()
        {
            if (gate != null) yield break;
            gate = new GameObject("MembranaEntrada").transform;
            gate.position = new Vector3(arenaLeft - 0.35f, floorY, 0f);
            var parts = new List<Transform>();
            for (int i = 0; i < 7; i++)
            {
                Transform blob = new GameObject("Membrana").transform;
                blob.SetParent(gate, false);
                CodeSprites.Add(blob, CodeSprites.Circle, FinalFX.Outline, -20, Vector2.zero, new Vector2(1.5f, 1.9f), "Borde");
                CodeSprites.Add(blob, CodeSprites.Circle, Color.Lerp(FinalFX.Flesh, FinalFX.FleshDark, 0.35f + (i % 2) * 0.2f), -19, Vector2.zero, new Vector2(1.3f, 1.7f), "Carne");
                CodeSprites.Add(blob, CodeSprites.Circle, FinalFX.Nucleus, -18, new Vector2(0.1f, 0.15f), Vector2.one * 0.3f, "Nucleo");
                parts.Add(blob);
            }
            BossSfx.At(HomunculusBoss.Bank, "Membrana", gate.position);
            float k = 0f;
            while (k < 1f)
            {
                k += Time.deltaTime / 1.1f;
                for (int i = 0; i < parts.Count; i++)
                {
                    float y = Mathf.Lerp(-1f, 0.7f + i * 1.45f, Mathf.SmoothStep(0f, 1f, k));
                    parts[i].localPosition = new Vector3(Mathf.Sin(i * 1.7f) * 0.2f, y, 0f);
                }
                yield return null;
            }
        }

        private static void SnapCamera(float x) => FinalFX.SnapCamera(x);

        /// <summary>Suero de premio al volver de una sala (células sanas que soltó la semilla).</summary>
        private static void SpawnSerum(Vector2 at)
        {
            var go = new GameObject("SueroDeLaSemilla");
            go.transform.position = new Vector3(at.x, at.y, 0f);
            Transform art = new GameObject("Dibujo").transform;
            art.SetParent(go.transform, false);
            Color green = new Color(0.45f, 1f, 0.6f);
            CodeSprites.Add(art, CodeSprites.Glow, new Color(green.r, green.g, green.b, 0.45f), 20, Vector2.zero, Vector2.one * 1.6f, "Brillo");
            CodeSprites.Add(art, CodeSprites.Circle, new Color(0.08f, 0.2f, 0.12f), 21, Vector2.zero, new Vector2(0.95f, 0.62f), "Borde");
            CodeSprites.Add(art, CodeSprites.Circle, green, 22, new Vector2(-0.2f, 0f), new Vector2(0.5f, 0.5f), "MitadA");
            CodeSprites.Add(art, CodeSprites.Circle, Color.white, 22, new Vector2(0.2f, 0f), new Vector2(0.5f, 0.5f), "MitadB");
            CodeSprites.Add(art, CodeSprites.Square, Color.white, 22, new Vector2(0.1f, 0f), new Vector2(0.2f, 0.5f), "Cuerpo");
            CodeSprites.Add(art, CodeSprites.Square, green, 22, new Vector2(-0.1f, 0f), new Vector2(0.2f, 0.5f), "CuerpoB");
            go.AddComponent<HealPickup>().Configure(art, 30f, 0, "NODO: ¡La semilla soltó células sanas! +Vida");
            ParticleFX.Sparkle(at, green);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.8f, 0.3f, 1f, 0.8f);
            Gizmos.DrawLine(new Vector3(arenaLeft, floorY, 0f), new Vector3(arenaLeft, floorY + 9f, 0f));
            Gizmos.DrawLine(new Vector3(arenaRight, floorY, 0f), new Vector3(arenaRight, floorY + 9f, 0f));
            Gizmos.DrawWireSphere(new Vector3(bossX, floorY + 2.5f, 0f), 2.5f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(new Vector3(triggerX, floorY, 0f), new Vector3(triggerX, floorY + 4f, 0f));
        }
    }
}
