using System;
using System.Collections.Generic;
using HealingKnight.Core.Combat;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.CameraSystem;
using HealingKnight.Gameplay.Enemies;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Final
{
    /// <summary>
    /// SALA DE METÁSTASIS: un pedacito de otro órgano (lo arma SceneSetup lejos de la arena, con su fondo y su tejido)
    /// adonde el Homúnculo mandó una semilla. Cada sala repasa una mecánica del viaje:
    ///  - PULMÓN: la tos te avienta hacia atrás sobre los huecos (cúbrete bajo los anillos de cartílago).
    ///  - ESTÓMAGO: el ácido SUBE: trepa hasta la semilla.
    ///  - MÉDULA: surfea el impulso nervioso; te avienta junto a la semilla.
    ///  - ARTERIA: otra vez en la NANOCÁPSULA, entre trombos; revienta 3 nódulos.
    ///  - HIPOCAMPO: el camino de memoria (recuerda las losas reales).
    ///  - AMÍGDALAS: la semilla está ACORAZADA: tus linfocitos la marcan con anticuerpos y ahí le haces el doble.
    /// Si mueres adentro, repites solo esta sala. Al reventar la(s) semilla(s) avisa con <see cref="Cleared"/>.
    /// </summary>
    public class MetastasisRoom : MonoBehaviour
    {
        public enum Kind { Lung, Stomach, Spine, Artery, Memory, Tonsil }

        [SerializeField] private Kind kind;
        [SerializeField] private string title = "PULMÓN";
        [SerializeField, TextArea] private string hint;
        [SerializeField] private float left, right, floorY;
        [SerializeField] private Vector2 entry;
        [SerializeField] private Vector2[] seedSpots = new Vector2[0];
        [SerializeField] private float seedSize = 1.4f;
        [SerializeField] private EnemyData seedData;
        [SerializeField] private EffectivenessTable table;
        [SerializeField] private Color accent = new Color(0.8f, 0.4f, 1f);
        [Tooltip("Arteria: el dibujo de la nanocápsula.")]
        [SerializeField] private Sprite shipArt;
        [Tooltip("Amígdalas: los clones cazadores que suelta la semilla.")]
        [SerializeField] private EnemyHealth minionPrefab;

        public event Action<MetastasisRoom> Cleared;

        private readonly List<MetastasisSeed> seeds = new List<MetastasisSeed>();
        private readonly List<GameObject> helpers = new List<GameObject>();
        private float clotTimer;
        private bool active, cleared;

        public Kind RoomKind => kind;
        public string Title => title;
        public Color Accent => accent;
        public bool IsActive => active;
        public bool IsCleared => cleared;

        public void Configure(Kind roomKind, string roomTitle, string message, float minX, float maxX, float floor, Vector2 start,
            Vector2[] spots, float size, EnemyData data, EffectivenessTable effectiveness, Color color)
        {
            kind = roomKind; title = roomTitle; hint = message; left = minX; right = maxX; floorY = floor; entry = start;
            seedSpots = spots; seedSize = size; seedData = data; table = effectiveness; accent = color;
        }

        public void SetShipArt(Sprite art) => shipArt = art;
        public void SetMinion(EnemyHealth prefab) => minionPrefab = prefab;

        // ---------- Entrar, salir, repetir ----------

        /// <summary>Lleva al jugador a la sala y la empieza. 'announce' = con letrero y consejo de NODO.</summary>
        public void Enter(bool announce)
        {
            active = true;
            PlayerController p = PlayerController.Current;
            WalkableArea.Lock(left, right);
            if (kind == Kind.Artery) BeginArtery(p);
            if (p != null)
            {
                p.Motor.Teleport(entry);
                p.Motor.SetVelocity(Vector2.zero);
            }
            SnapCamera(entry.x);
            SpawnSeeds();
            if (kind == Kind.Tonsil) BeginTonsil(p);
            if (!announce) return;
            SpeedBanner.Show("METÁSTASIS: " + title, Color.Lerp(accent, Color.white, 0.3f), 2.2f);
            if (!string.IsNullOrEmpty(hint)) GameplayEvents.RaiseMessage(hint);
            Sfx.Effect("Quiste_Entra", 0.8f);
        }

        /// <summary>El jugador murió adentro: la sala empieza otra vez (las semillas vuelven a nacer).</summary>
        public void Restart()
        {
            Cleanup();
            Enter(false);
            GameplayEvents.RaiseMessage("NODO: Otra vez la sala de " + title.ToLowerInvariant() + ". ¡Tú puedes!");
        }

        /// <summary>Regresa al jugador a la entrada de la sala (sin volver a empezarla).</summary>
        public void PutPlayerAtEntry()
        {
            WalkableArea.Lock(left, right);
            PlayerController p = PlayerController.Current;
            if (p != null)
            {
                p.Motor.Teleport(entry);
                p.Motor.SetVelocity(Vector2.zero);
            }
            SnapCamera(entry.x);
        }

        /// <summary>Se sale de la sala (ganada): se quitan la nave, los aliados y lo que quede.</summary>
        public void Leave()
        {
            if (kind == Kind.Artery) EndArtery();
            Cleanup();
            active = false;
        }

        private void Cleanup()
        {
            foreach (MetastasisSeed s in seeds) if (s != null) Destroy(s.gameObject);
            seeds.Clear();
            foreach (GameObject g in helpers) if (g != null) Destroy(g);
            helpers.Clear();
            DriftingClot.ClearAll();
            CellSpit.ClearAll();
            HomunculusClone.ClearAll();
        }

        private void SpawnSeeds()
        {
            if (seedData == null) return;
            foreach (Vector2 spot in seedSpots)
            {
                MetastasisSeed s = MetastasisSeed.Create(spot, seedData, table, seedSize, accent);
                switch (kind)
                {
                    case Kind.Artery: s.Floating(0.9f, 1.3f + seeds.Count * 0.35f).Shooting(2.4f + seeds.Count * 0.3f, floorY - 3f, true); break;
                    case Kind.Tonsil: s.Armored().Spawning(minionPrefab, 5f, 3, floorY); break;
                    case Kind.Stomach: break;   // el ácido ya apura bastante
                    case Kind.Memory: break;    // es un puzle: que nadie te tumbe de los recuerdos
                    default: s.Shooting(2.4f, floorY); break;
                }
                seeds.Add(s);
            }
        }

        private static void SnapCamera(float x) => FinalFX.SnapCamera(x);

        // ---------- Cada cuadro ----------

        private void Update()
        {
            if (!active || cleared) return;
            if (kind == Kind.Artery) UpdateArtery(Time.deltaTime);
            if (seeds.Count == 0) return;
            foreach (MetastasisSeed s in seeds) if (s != null && !s.IsDead) return;
            Complete();
        }

        private void Complete()
        {
            cleared = true;
            SpeedBanner.Show("¡METÁSTASIS ELIMINADA!", new Color(0.7f, 1f, 0.75f), 2f);
            GameplayEvents.RaiseMessage($"NODO: ¡{title} limpio! Regresamos con el Homúnculo.");
            Sfx.Effect("Secuencia_Correcta", 0.9f);
            Cleared?.Invoke(this);
        }

        // ---------- Arteria: la nanocápsula ----------

        private void BeginArtery(PlayerController p)
        {
            if (p == null) return;
            ShipFlight ship = p.GetComponent<ShipFlight>();
            if (ship == null) ship = p.gameObject.AddComponent<ShipFlight>();
            ship.Activate(shipArt);
            Vector2 center = new Vector2((left + right) * 0.5f, floorY + 2.5f);
            GameCamera.Override = () => center;
            clotTimer = 1.2f;
        }

        private void EndArtery()
        {
            GameCamera.Override = null;
            PlayerController p = PlayerController.Current;
            ShipFlight ship = p != null ? p.GetComponent<ShipFlight>() : null;
            if (ship != null) ship.Deactivate();
        }

        private void UpdateArtery(float dt)
        {
            clotTimer -= dt;
            if (clotTimer > 0f) return;
            clotTimer = UnityEngine.Random.Range(0.7f, 1.1f);
            float y = UnityEngine.Random.Range(floorY + 0.3f, floorY + 5.6f);
            DriftingClot.Spawn(new Vector2(right + 1f, y), UnityEngine.Random.Range(4f, 6.5f), left - 1f, UnityEngine.Random.Range(0.8f, 1.3f));
        }

        // ---------- Amígdalas: linfocitos que marcan ----------

        private void BeginTonsil(PlayerController p)
        {
            Vector2 at = p != null ? p.Position : entry;
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("LinfocitoAliado");
                go.transform.position = new Vector3(at.x - 1f - i, at.y + 2.4f + i * 0.5f, 0f);
                go.AddComponent<AllyLymphocyte>().Configure(null, 0f, 1.3f, 0f, true, true);
                helpers.Add(go);
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(accent.r, accent.g, accent.b, 0.8f);
            Gizmos.DrawWireCube(new Vector3((left + right) * 0.5f, floorY + 4f, 0f), new Vector3(right - left, 9f, 0f));
            Gizmos.DrawWireSphere(new Vector3(entry.x, entry.y, 0f), 0.4f);
        }
    }
}
