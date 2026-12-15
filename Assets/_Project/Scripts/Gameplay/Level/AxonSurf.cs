using System.Collections.Generic;
using HealingKnight.Core.Damage;
using HealingKnight.Gameplay.Audio;
using HealingKnight.Gameplay.CameraSystem;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Effects;
using HealingKnight.Gameplay.Flight;
using HealingKnight.Gameplay.Movement;
using HealingKnight.Gameplay.Player;
using UnityEngine;

namespace HealingKnight.Gameplay.Level
{
    /// <summary>Una cosa en el camino del surf (la coloca SceneSetup).</summary>
    [System.Serializable]
    public struct SurfObstacle
    {
        // Tipos nuevos siempre al final (las escenas guardan el número).
        public enum Kind { Lesion, Germ, Discharge, Block }
        public Kind kind;
        public float x;
        [Tooltip("Lesión: alto sobre la tabla. Germen: a qué altura flota sobre la tabla (negativo = la de siempre).")]
        public float height;
        [Tooltip("Descarga: segundos de un ciclo (prendida + apagada) y cuánto dura prendida.")]
        public float period, onTime, phase;
        [Tooltip("Fibra (carril) donde está: 0 = la de abajo. La descarga cubre de 'lane' a 'laneTo'.")]
        public int lane, laneTo;
    }

    /// <summary>Lo que se recoge surfeando (lo coloca SceneSetup).</summary>
    [System.Serializable]
    public struct SurfPickup
    {
        public enum Kind { Neurotransmitter, Myelin }
        public Kind kind;
        public float x;
        [Tooltip("Altura sobre la tabla de su fibra.")]
        public float height;
        public int lane;
    }

    /// <summary>
    /// SURF DEL IMPULSO NERVIOSO (Médula). Súbete al impulso (un rayo que corre por el axón) y te lleva sobre un hueco
    /// largo. Vas "pegado" a la tabla: saltas y caes en ella.
    ///  - Hasta 3 FIBRAS paralelas (carriles): ↑ / ↓ te cambia de fibra con un brinquito (no te puedes caer).
    ///  - → ACELERA, ← FRENA (sirve para cruzar las DESCARGAS cuando están apagadas).
    ///  - LESIONES (placas sin mielina, como en la esclerosis múltiple): sáltalas.
    ///  - BLOQUEOS DE CONDUCCIÓN (la fibra está cortada): no se saltan; cámbiate de fibra.
    ///  - GÉRMENES flotando: dispárales, sáltalos o cámbiate de fibra.
    ///  - DESCARGAS: columnas de rayo en una o varias fibras que se prenden y apagan (con aviso). No se saltan.
    ///  - NEUROTRANSMISORES: recógelos (puntos; cada 5 te curan un poco). Seguidos hacen COMBO (x2, x3...).
    ///  - Vaina de MIELINA: te protege del siguiente golpe (la mielina aísla el axón).
    ///  - Al final, la SINAPSIS te lanza a tierra firme.
    /// Si te caes, regresas al inicio del surf. Biología: el impulso corre por el axón; la mielina lo hace rapidísimo
    /// (hasta 120 m/s) y salta de nodo en nodo (nodos de Ranvier); la médula lleva miles de fibras en paralelo.
    /// </summary>
    [DefaultExecutionOrder(200)]   // después del jugador: así le "pegamos" la X a la tabla antes de la física
    public class AxonSurf : MonoBehaviour
    {
        [SerializeField] private float startX, endX, boardY, floorY;
        [SerializeField] private float cruise = 6f;
        [SerializeField] private float boardWidth = 3.2f;
        [SerializeField] private float damage = 10f;
        [Tooltip("Fibras (carriles) paralelas: 1 = un solo axón; 3 = te cambias de fibra con ↑ / ↓.")]
        [SerializeField, Range(1, 3)] private int lanes = 1;
        [Tooltip("Distancia entre una fibra y la de arriba (unidades).")]
        [SerializeField] private float laneGap = 2.3f;
        [SerializeField] private List<SurfObstacle> obstacles = new List<SurfObstacle>();
        [SerializeField] private List<SurfPickup> items = new List<SurfPickup>();
        [Tooltip("(Escenas viejas) neurotransmisores de la fibra de abajo: (x, altura sobre la tabla).")]
        [SerializeField] private List<Vector2> pickups = new List<Vector2>();
        [SerializeField] private Sprite boardArt;
        [SerializeField] private Sprite[] boardFrames;
        [SerializeField] private Sprite germArt;
        [SerializeField, TextArea] private string introMessage;

        private enum State { Waiting, Starting, Riding, Done }
        private State state;
        private float boardX, speed, timer, frameTime, emit, detachedTime;
        private float offset, launchFromX, launchTime;
        private Vector3 boardSpriteScale;
        private const float LaunchDuration = 0.55f;
        private const float Accel = 7f;                          // acelera / frena (antes 14 y con acelerones: costaba controlarlo)
        private const float SwitchTime = 0.2f, SwitchArc = 0.35f; // el brinquito de cambiar de fibra
        private bool attached, said, shielded, ownsCamera, switching, laneArmed;
        private int collected, total, combo, bestCombo;
        private float comboTimer, airTime;
        private bool wasGrounded = true;
        private int lane, laneFrom, pendingSwitch;
        private float switchT = 1f, switchFromY, boardTopNow, moveY;
        private Transform board;
        private SpriteRenderer boardSprite, halo, shieldGlow, shieldRing;
        private LightningBolt arcTop, arcLow, legBack, legFront;
        private readonly List<SpriteRenderer> nodes = new List<SpriteRenderer>();
        private readonly List<float> nodeX = new List<float>();
        private readonly List<int> nodeLane = new List<int>();
        private readonly List<ObstacleView> views = new List<ObstacleView>();
        private readonly List<PickupView> orbs = new List<PickupView>();

        private class ObstacleView
        {
            public SurfObstacle data;
            public Transform root;
            public LightningBolt bolt;
            public SpriteRenderer warn;
            public bool hit, popped;
            public bool On;
        }

        private class PickupView
        {
            public SurfPickup data;
            public Vector2 pos;
            public Transform root;
            public bool taken;
        }

        private float MinSpeed => cruise * 0.6f;
        private float MaxSpeed => cruise * 1.3f;
        private float StartBoardX => startX + boardWidth * 0.5f;
        private float EndBoardX => endX - boardWidth * 0.5f;
        /// <summary>Altura de la tabla en esa fibra (0 = la de abajo).</summary>
        private float LaneTop(int index) => boardY + Mathf.Clamp(index, 0, lanes - 1) * laneGap;
        /// <summary>La fibra que cuenta para los golpes: a media vuelta del brinquito ya estás en la nueva.</summary>
        private int HitLane => switching && switchT < 0.45f ? laneFrom : lane;
        private float GermHeight(SurfObstacle o) => o.height >= 0f ? o.height : lanes > 1 ? 1.05f : 2.6f;
        private static float Smooth(float k) => k * k * (3f - 2f * k);

        public void Configure(float fromX, float toX, float topY, float floor, float cruiseSpeed, string message)
        {
            startX = fromX; endX = toX; boardY = topY; floorY = floor; cruise = cruiseSpeed; introMessage = message;
        }

        /// <summary>Cuántas fibras paralelas (1 a 3) y qué tan separadas.</summary>
        public void ConfigureLanes(int count, float gap = 2.3f)
        {
            lanes = Mathf.Clamp(count, 1, 3);
            laneGap = gap;
        }

        public void SetArt(Sprite board, Sprite[] frames, Sprite germ)
        {
            boardArt = board; boardFrames = frames; germArt = germ;
        }

        public void AddLesion(float x, float height = 1f, int lane = 0) =>
            obstacles.Add(new SurfObstacle { kind = SurfObstacle.Kind.Lesion, x = x, height = height, lane = lane, laneTo = lane });

        /// <summary>Bloqueo de conducción: la fibra está cortada (no se puede saltar): hay que cambiarse de fibra.</summary>
        public void AddBlock(float x, int lane) =>
            obstacles.Add(new SurfObstacle { kind = SurfObstacle.Kind.Block, x = x, lane = lane, laneTo = lane });

        /// <summary>Germen flotando. height &lt; 0 = a la altura del pecho con varias fibras (con una sola, arriba de la cabeza).</summary>
        public void AddGerm(float x, float height = -1f, int lane = 0) =>
            obstacles.Add(new SurfObstacle { kind = SurfObstacle.Kind.Germ, x = x, height = height, lane = lane, laneTo = lane });

        /// <summary>Descarga en las fibras 'lane' a 'laneTo' (-1 = solo 'lane').</summary>
        public void AddDischarge(float x, float period = 2f, float onTime = 0.8f, float phase = 0f, int lane = 0, int laneTo = -1) =>
            obstacles.Add(new SurfObstacle
            {
                kind = SurfObstacle.Kind.Discharge, x = x, period = period, onTime = onTime, phase = phase,
                lane = lane, laneTo = Mathf.Max(lane, laneTo)
            });

        /// <summary>Neurotransmisores en arco entre dos X (sirven para premiar un salto).</summary>
        public void AddArc(float fromX, float toX, int count, float height, int lane = 0)
        {
            for (int i = 0; i < count; i++)
            {
                float k = count == 1 ? 0.5f : i / (count - 1f);
                AddItem(SurfPickup.Kind.Neurotransmitter, Mathf.Lerp(fromX, toX, k), 0.9f + Mathf.Sin(k * Mathf.PI) * height, lane);
            }
        }

        /// <summary>Neurotransmisores en línea (a la altura del pecho).</summary>
        public void AddLine(float fromX, float toX, int count, int lane = 0)
        {
            for (int i = 0; i < count; i++)
                AddItem(SurfPickup.Kind.Neurotransmitter, Mathf.Lerp(fromX, toX, count == 1 ? 0.5f : i / (count - 1f)), 0.9f, lane);
        }

        /// <summary>Vaina de MIELINA: te protege del siguiente golpe.</summary>
        public void AddMyelin(float x, int lane = 0, float height = 0.9f) => AddItem(SurfPickup.Kind.Myelin, x, height, lane);

        private void AddItem(SurfPickup.Kind kind, float x, float height, int lane) =>
            items.Add(new SurfPickup { kind = kind, x = x, height = height, lane = lane });

        // ---------- Armado ----------

        private void Start()
        {
            // Escenas viejas: sus neurotransmisores eran (x, altura) en la única fibra.
            foreach (Vector2 p in pickups) AddItem(SurfPickup.Kind.Neurotransmitter, p.x, p.y, 0);
            pickups.Clear();

            for (int i = 0; i < lanes; i++) BuildAxon(i);
            BuildBoard();
            foreach (SurfObstacle o in obstacles) views.Add(BuildObstacle(o));
            foreach (SurfPickup p in items) orbs.Add(BuildPickup(p));
            total = 0;
            foreach (PickupView o in orbs) if (o.data.kind == SurfPickup.Kind.Neurotransmitter) total++;
            BuildShield();
            ResetRun();
        }

        private void BuildAxon(int index)
        {
            float w = endX - startX, mid = (startX + endX) * 0.5f;
            Transform axon = new GameObject(lanes > 1 ? $"Axon_Fibra{index + 1}" : "Axon").transform;
            axon.SetParent(transform, false);
            axon.position = new Vector3(mid, LaneTop(index) - 0.65f, 0f);
            CodeSprites.Add(axon, CodeSprites.Square, new Color(0.12f, 0.2f, 0.5f, 0.95f), -12, Vector2.zero, new Vector2(w + 1f, 0.42f), "Tubo");
            CodeSprites.Add(axon, CodeSprites.Square, new Color(0.45f, 0.8f, 1f, 0.8f), -11, new Vector2(0f, 0.08f), new Vector2(w + 1f, 0.08f), "Brillo");
            // Vainas de MIELINA (capsulas lilas) con NODOS DE RANVIER entre ellas, que se encienden al pasar el impulso.
            // Cada fibra las tiene un poco recorridas, para que no se vean como una cuadrícula.
            for (float x = startX + 1.2f + index * 1.1f; x < endX - 0.6f; x += 3.4f)
            {
                CodeSprites.Add(axon, CodeSprites.Circle, new Color(0.08f, 0.05f, 0.2f, 1f), -10, new Vector2(x - mid, 0f), new Vector2(3.05f, 0.95f), "MielinaBorde");
                CodeSprites.Add(axon, CodeSprites.Circle, new Color(0.62f, 0.5f, 0.95f, 1f), -9, new Vector2(x - mid, 0f), new Vector2(2.9f, 0.8f), "Mielina");
                CodeSprites.Add(axon, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.35f), -8, new Vector2(x - mid - 0.6f, 0.18f), new Vector2(1.1f, 0.18f), "Brillo");
                float nx = x + 1.7f;
                nodes.Add(CodeSprites.Add(axon, CodeSprites.Glow, new Color(0.6f, 0.95f, 1f, 0.25f), -7, new Vector2(nx - mid, 0f), new Vector2(0.9f, 0.9f), "NodoRanvier"));
                nodeX.Add(nx);
                nodeLane.Add(index);
            }
        }

        private void BuildBoard()
        {
            board = new GameObject("Impulso").transform;
            board.SetParent(transform, false);
            board.gameObject.layer = PhysicsLayers.Ground;
            var box = board.gameObject.AddComponent<BoxCollider2D>();
            box.size = new Vector2(boardWidth * 0.9f, 0.3f);
            box.offset = new Vector2(0f, -0.15f);
            box.usedByEffector = true;
            var effector = board.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            halo = CodeSprites.Add(board, CodeSprites.Glow, new Color(0.5f, 0.9f, 1f, 0.45f), -6, new Vector2(0f, -0.3f), new Vector2(boardWidth * 1.7f, 1.8f), "Halo");
            Sprite first = boardFrames != null && boardFrames.Length > 0 ? boardFrames[0] : boardArt;
            if (first != null)
            {
                boardSprite = CodeSprites.Art(board, first, boardWidth * 1.15f, -4, Vector2.zero);
                // Cuadros animados: su pivote ya está en la orilla de arriba. El dibujo suelto viene centrado.
                bool animated = boardFrames != null && boardFrames.Length > 1;
                boardSprite.transform.localPosition = new Vector3(0f, animated ? 0.06f : 0.05f - boardSprite.bounds.size.y * 0.5f, 0f);
            }
            else
            {
                CodeSprites.Add(board, CodeSprites.Circle, new Color(0.1f, 0.2f, 0.55f, 1f), -6, new Vector2(0f, -0.3f), new Vector2(boardWidth + 0.15f, 0.72f));
                boardSprite = CodeSprites.Add(board, CodeSprites.Circle, new Color(0.45f, 0.88f, 1f, 1f), -5, new Vector2(0f, -0.3f), new Vector2(boardWidth, 0.58f));
            }
            boardSpriteScale = boardSprite.transform.localScale;
            // El rayo de verdad: dos arcos que tiemblan a lo largo de la tabla y dos "patas" que tocan el axón.
            arcTop = LightningBolt.Create(transform, new Color(0.5f, 0.9f, 1f, 0.55f), -3, 8, 1, 0.22f, 0.45f, 0.07f);
            arcLow = LightningBolt.Create(transform, new Color(1f, 0.95f, 0.55f, 0.5f), -3, 7, 1, 0.18f, 0.35f, 0.05f);
            legBack = LightningBolt.Create(transform, new Color(0.5f, 0.9f, 1f, 0.45f), -3, 4, 0, 0.25f, 0.35f, 0.05f);
            legFront = LightningBolt.Create(transform, new Color(0.5f, 0.9f, 1f, 0.45f), -3, 4, 0, 0.25f, 0.35f, 0.05f);
        }

        /// <summary>El brillo lila que rodea al caballero mientras la mielina lo protege.</summary>
        private void BuildShield()
        {
            shieldGlow = CodeSprites.Add(transform, CodeSprites.Glow, new Color(0.75f, 0.6f, 1f, 0.4f), 60, Vector2.zero, Vector2.one * 2.6f, "MielinaEscudo");
            shieldRing = CodeSprites.Add(shieldGlow.transform, CodeSprites.Ring, new Color(0.85f, 0.75f, 1f, 0.8f), 61, Vector2.zero, Vector2.one * 0.85f, "Aro");
            shieldGlow.enabled = shieldRing.enabled = false;
        }

        private ObstacleView BuildObstacle(SurfObstacle o)
        {
            var v = new ObstacleView { data = o };
            v.root = new GameObject(o.kind.ToString()).transform;
            v.root.SetParent(transform, false);
            float top = LaneTop(o.lane);
            switch (o.kind)
            {
                case SurfObstacle.Kind.Lesion:
                {
                    // Placa sin mielina (lesión, como en la esclerosis múltiple): bulto gris-violeta con grietas rojas.
                    float h = Mathf.Max(0.6f, o.height);
                    v.root.position = new Vector3(o.x, top - 0.3f, 0f);
                    CodeSprites.Add(v.root, CodeSprites.Glow, new Color(1f, 0.3f, 0.35f, 0.35f), 4, new Vector2(0f, h * 0.55f), new Vector2(2.2f, h * 1.9f), "Inflamacion");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.12f, 0.06f, 0.16f, 1f), 5, new Vector2(0f, h * 0.45f), new Vector2(1.15f, h * 1.15f + 0.3f), "Borde");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.45f, 0.38f, 0.55f, 1f), 6, new Vector2(0f, h * 0.45f), new Vector2(1f, h * 1.05f + 0.2f), "Placa");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.62f, 0.55f, 0.7f, 1f), 7, new Vector2(-0.15f, h * 0.65f), new Vector2(0.45f, h * 0.45f), "Bulto");
                    for (int i = 0; i < 3; i++)
                    {
                        SpriteRenderer crack = CodeSprites.Add(v.root, CodeSprites.Square, new Color(1f, 0.3f, 0.3f, 0.9f), 8,
                            new Vector2(-0.25f + i * 0.25f, h * (0.3f + i * 0.2f)), new Vector2(0.32f, 0.06f), "Grieta");
                        crack.transform.localRotation = Quaternion.Euler(0f, 0f, 35f - i * 30f);
                    }
                    break;
                }
                case SurfObstacle.Kind.Block:
                {
                    // Bloqueo de conducción: la fibra se cortó (cicatriz sin mielina) y el impulso no pasa por ahí.
                    float h = lanes > 1 ? laneGap - 0.4f : 2.2f;
                    v.root.position = new Vector3(o.x, top - 0.3f, 0f);
                    CodeSprites.Add(v.root, CodeSprites.Square, new Color(0.02f, 0.01f, 0.05f, 1f), 3, new Vector2(0f, -0.35f), new Vector2(1.9f, 0.6f), "AxonCortado");
                    v.warn = CodeSprites.Add(v.root, CodeSprites.Glow, new Color(1f, 0.25f, 0.3f, 0.4f), 4, new Vector2(0f, h * 0.5f), new Vector2(2.6f, h * 1.6f), "Peligro");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.1f, 0.04f, 0.12f, 1f), 5, new Vector2(0f, h * 0.5f), new Vector2(1.4f, h + 0.25f), "Borde");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.36f, 0.28f, 0.44f, 1f), 6, new Vector2(0f, h * 0.5f), new Vector2(1.25f, h + 0.1f), "Cicatriz");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.5f, 0.42f, 0.58f, 1f), 7, new Vector2(-0.2f, h * 0.7f), new Vector2(0.45f, h * 0.35f), "Brillo");
                    for (int s = -1; s <= 1; s += 2)
                    {
                        // Una X roja: "por aquí no pasa".
                        SpriteRenderer bar = CodeSprites.Add(v.root, CodeSprites.Square, new Color(1f, 0.28f, 0.3f, 0.95f), 8,
                            new Vector2(0f, h * 0.5f), new Vector2(0.95f, 0.16f), "Equis");
                        bar.transform.localRotation = Quaternion.Euler(0f, 0f, s * 42f);
                    }
                    break;
                }
                case SurfObstacle.Kind.Germ:
                {
                    v.root.position = new Vector3(o.x, top + GermHeight(o), 0f);
                    CodeSprites.Add(v.root, CodeSprites.Glow, new Color(1f, 0.35f, 0.4f, 0.4f), 5, Vector2.zero, Vector2.one * 1.8f, "Aura");
                    if (germArt != null) CodeSprites.Art(v.root, germArt, 1.2f, 6, Vector2.zero);
                    else
                    {
                        CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.25f, 0.05f, 0.1f), 6, Vector2.zero, Vector2.one * 1f, "Borde");
                        CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.95f, 0.35f, 0.4f), 7, Vector2.zero, Vector2.one * 0.86f, "Germen");
                    }
                    break;
                }
                case SurfObstacle.Kind.Discharge:
                {
                    // Descarga: una columna de rayo (en una o varias fibras) que se prende y se apaga, con aviso.
                    // Pasa cuando esté apagada o cámbiate a una fibra libre.
                    float emitter = LaneTop(o.laneTo) - top + (lanes > 1 ? 1.95f : 5.2f);
                    v.root.position = new Vector3(o.x, top, 0f);
                    v.warn = CodeSprites.Add(v.root, CodeSprites.Glow, new Color(1f, 0.95f, 0.4f, 0f), 4, new Vector2(0f, (emitter - 0.55f) * 0.5f),
                        new Vector2(1.6f, emitter + 1.2f), "Aviso");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.9f, 0.85f, 0.3f, 0.9f), 5, new Vector2(0f, emitter), new Vector2(0.9f, 0.5f), "Emisor");
                    CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.9f, 0.85f, 0.3f, 0.9f), 5, new Vector2(0f, -0.55f), new Vector2(0.9f, 0.4f), "Receptor");
                    v.bolt = LightningBolt.Create(transform, new Color(1f, 0.92f, 0.45f, 0.6f), 9, 8, 2, 0.45f, 0.75f, 0.11f);
                    v.bolt.SetEnds(new Vector2(o.x, top + emitter - 0.1f), new Vector2(o.x, top - 0.5f));
                    v.bolt.Show(false);
                    break;
                }
            }
            return v;
        }

        private PickupView BuildPickup(SurfPickup p)
        {
            var v = new PickupView { data = p, pos = new Vector2(p.x, LaneTop(p.lane) + p.height) };
            v.root = new GameObject(p.kind == SurfPickup.Kind.Myelin ? "Mielina" : "Neurotransmisor").transform;
            v.root.SetParent(transform, false);
            v.root.position = v.pos;
            if (p.kind == SurfPickup.Kind.Myelin)
            {
                // Vaina de mielina: cápsula lila (como las del axón) que brilla.
                CodeSprites.Add(v.root, CodeSprites.Glow, new Color(0.8f, 0.65f, 1f, 0.6f), 10, Vector2.zero, Vector2.one * 1.5f, "Brillo");
                CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.2f, 0.1f, 0.35f), 11, Vector2.zero, new Vector2(1f, 0.6f), "Borde");
                CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.72f, 0.6f, 1f), 12, Vector2.zero, new Vector2(0.88f, 0.48f), "Vaina");
                CodeSprites.Add(v.root, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.7f), 13, new Vector2(-0.15f, 0.09f), new Vector2(0.36f, 0.1f), "Brillito");
                return v;
            }
            CodeSprites.Add(v.root, CodeSprites.Glow, new Color(1f, 0.85f, 0.35f, 0.55f), 10, Vector2.zero, Vector2.one * 1.1f, "Brillo");
            CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.45f, 0.25f, 0.05f), 11, Vector2.zero, Vector2.one * 0.42f, "Borde");
            CodeSprites.Add(v.root, CodeSprites.Circle, new Color(1f, 0.85f, 0.35f), 12, Vector2.zero, Vector2.one * 0.34f, "Vesicula");
            CodeSprites.Add(v.root, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.8f), 13, new Vector2(-0.06f, 0.07f), Vector2.one * 0.1f, "Brillito");
            return v;
        }

        // ---------- Juego ----------

        public bool practiceLane;
        private bool NeedsLane => practiceLane && !PracticeHistory.Knows(Practice.Surf);

        private void ResetRun()
        {
            state = State.Waiting;
            SetAttached(false);
            ReleaseCamera();
            boardX = StartBoardX;
            speed = 0f;
            lane = laneFrom = 0;
            pendingSwitch = 0;
            switching = false;
            switchT = 1f;
            boardTopNow = LaneTop(0);
            collected = 0;
            combo = bestCombo = 0;
            comboTimer = airTime = 0f;
            wasGrounded = true;
            SetShield(false);
            foreach (ObstacleView v in views)
            {
                v.hit = false;
                if (v.data.kind == SurfObstacle.Kind.Germ && v.popped) { v.popped = false; v.root.gameObject.SetActive(true); }
            }
            foreach (PickupView o in orbs) { o.taken = false; o.root.gameObject.SetActive(true); }
            PlaceBoard(0f);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            PlayerController player = PlayerController.Current;
            bool alive = player != null && player.Health.IsAlive && player.Motor != null;
            moveY = alive && player.Input != null ? player.Input.Move.y : 0f;

            switch (state)
            {
                case State.Waiting:
                    if (alive && OnBoard(player))
                    {
                        state = State.Starting;
                        timer = 0.45f;
                        Attach(player);
                        TakeCamera();
                        if (!said && NeedsLane) { said = true; GameplayEvents.RaisePractice(Practice.Surf, "Sube una fibra con {arriba} para impulsar la tabla."); }
                        else if (!practiceLane && !said && !string.IsNullOrEmpty(introMessage)) { said = true; GameplayEvents.RaiseMessage(introMessage); }
                        SpeedBanner.Show("¡SURF!", new Color(0.5f, 0.9f, 1f), 1.1f);
                        Sfx.Effect("Neurona_Carga", 0.8f);
                    }
                    break;
                case State.Starting:
                    timer -= dt;
                    if (timer <= 0f) { state = State.Riding; speed = cruise * 0.7f; Sfx.Effect("Jugador_Dash", 0.8f); }
                    break;
                case State.Riding:
                {
                    float input = alive && player.Input != null ? player.Input.Move.x : 0f;
                    float target = input > 0.3f ? MaxSpeed : input < -0.3f ? MinSpeed : cruise;
                    speed = Mathf.MoveTowards(speed, target, Accel * dt);
                    if (comboTimer > 0f) { comboTimer -= dt; if (comboTimer <= 0f) combo = 0; }
                    boardX += speed * dt;
                    if (NeedsLane) boardX = Mathf.Min(boardX, StartBoardX + 3f);
                    if (alive && attached) ReadLaneInput(player);
                    if (boardX >= EndBoardX) { boardX = EndBoardX; Finish(player); }
                    break;
                }
                case State.Done:
                    timer -= dt;
                    if (timer <= 0f && (player == null || player.Position.x < startX - 1f || player.Position.x > endX + 1f)) ResetRun();
                    break;
            }

            // Cambio de fibra: la tabla se va a la otra fibra con una curva suave.
            if (switching) switchT = Mathf.Min(1f, switchT + dt / SwitchTime);
            boardTopNow = Mathf.Lerp(LaneTop(laneFrom), LaneTop(lane), Smooth(switchT));

            PlaceBoard(dt);

            if (launchTime > 0f && alive)
            {
                launchTime -= dt;
                float k = 1f - Mathf.Clamp01(launchTime / LaunchDuration);
                Rigidbody2D body = player.Motor.Body;
                body.position = new Vector2(Mathf.Lerp(launchFromX, endX + 2.5f, k), body.position.y);
                body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            }

            if (attached)
            {
                if (!alive) { SetAttached(false); }
                else
                {
                    // Pegado a la tabla: la X va con el impulso (saltas derecho hacia arriba y caes en ella).
                    Rigidbody2D body = player.Motor.Body;
                    float y = body.position.y, vy = body.linearVelocity.y;
                    if (switching)
                    {
                        // El brinquito guiado a la otra fibra: no te puedes caer ni pasar de largo.
                        y = Mathf.Lerp(switchFromY, LaneTop(lane), Smooth(switchT)) + Mathf.Sin(switchT * Mathf.PI) * SwitchArc;
                        vy = 0f;
                        if (switchT >= 1f) EndSwitch(player, ref y);
                    }
                    body.position = new Vector2(boardX + offset, y);
                    body.linearVelocity = new Vector2(0f, vy);
                    player.Motor.SetFacing(1);
                    if (state == State.Riding)
                    {
                        CheckLanding(player, dt);
                        CheckHazards(player);
                    }
                }
            }

            // Si te caíste del surf (o se cortó el viaje), de regreso al inicio.
            if (state == State.Riding || state == State.Starting)
            {
                if (!attached) detachedTime += dt; else detachedTime = 0f;
                if (detachedTime > 0.6f) ResetRun();
            }
            if (alive && !attached && launchTime <= 0f && player.Position.x > startX && player.Position.x < endX && player.Position.y < LaneTop(0) - 2.4f)
            {
                DamageInfo info = DamageInfo.Create(damage, DamageKind.Environment, Team.Neutral, player.Position);
                info.blockable = false;
                if (!NeedsLane) player.Health.ApplyDamage(info);
                bool finished = state == State.Done;
                if (player.Health.IsAlive) player.Motor.Teleport(new Vector2(finished ? endX + 1.5f : startX - 1.2f, floorY + 0.5f));
                if (!finished)
                {
                    GameplayEvents.RaiseMessage("¡Te caíste del impulso! Súbete otra vez.");
                    ResetRun();
                }
            }
        }

        /// <summary>
        /// ↑ / ↓ (al presionar, no al mantener): cambia de fibra. Si ya estabas brincando, se hace al llegar. Con el
        /// stick hay que regresarlo al centro para volver a cambiar (así no tiembla entre fibras).
        /// </summary>
        private void ReadLaneInput(PlayerController player)
        {
            if (lanes <= 1) return;
            if (Mathf.Abs(moveY) < 0.3f) laneArmed = true;
            int dir = !laneArmed ? 0 : moveY > 0.6f ? 1 : moveY < -0.6f ? -1 : 0;
            if (dir == 0) return;
            laneArmed = false;
            if (switching) { pendingSwitch = dir; return; }
            StartSwitch(player, dir);
        }

        private void StartSwitch(PlayerController player, int dir)
        {
            int target = lane + dir;
            if (target < 0 || target >= lanes)
            {
                // Ya estás en la de hasta arriba (o hasta abajo): solo un chispazo.
                ParticleFX.Electric(new Vector2(boardX, boardTopNow + (dir > 0 ? 1.9f : -0.4f)), 4);
                return;
            }
            laneFrom = lane;
            lane = target;
            switchT = 0f;
            switching = true;
            switchFromY = player.Motor.Body.position.y;
            airTime = 0f;
            ParticleFX.Electric(new Vector2(boardX, LaneTop(laneFrom) - 0.2f), 8);
            Sfx.Effect("Jugador_Dash", 0.35f);
        }

        private void EndSwitch(PlayerController player, ref float y)
        {
            PracticeHistory.Used(Practice.Surf);
            switching = false;
            laneFrom = lane;
            y = LaneTop(lane) + 0.02f;
            wasGrounded = true;
            ParticleFX.Electric(new Vector2(boardX, LaneTop(lane) - 0.2f), 6);
            if (pendingSwitch == 0) return;
            int dir = pendingSwitch;
            pendingSwitch = 0;
            player.Motor.Body.position = new Vector2(player.Motor.Body.position.x, y);
            StartSwitch(player, dir);
        }

        private bool OnBoard(PlayerController p)
        {
            Vector2 feet = p.Position;
            return p.Motor.IsGrounded && Mathf.Abs(feet.x - boardX) <= boardWidth * 0.5f + 0.1f && Mathf.Abs(feet.y - LaneTop(0)) < 0.3f;
        }

        private void Attach(PlayerController p)
        {
            SetAttached(true);
            laneArmed = false;   // si venías presionando ↑ o ↓, primero suéltalo
            offset = Mathf.Clamp(p.Position.x - boardX, -boardWidth * 0.5f + 0.5f, boardWidth * 0.5f - 0.5f);
        }

        /// <summary>Pegado o no a la tabla (y el jugador sabe que surfea: abajo cambia de fibra en vez de encogerse).</summary>
        private void SetAttached(bool on)
        {
            if (attached == on) return;
            attached = on;
            PlayerController p = PlayerController.Current;
            if (p != null) p.Surfing = on;
        }

        /// <summary>La cámara ve más adelante y, con varias fibras, se queda a una altura donde se ven las tres.</summary>
        private void TakeCamera()
        {
            ownsCamera = true;
            GameCamera.ExtraLookAhead = 3f;
            GameCamera.HoldY = lanes > 1 ? LaneTop(0) + (lanes - 1) * laneGap * 0.5f + 1.5f : (float?)null;
        }

        private void ReleaseCamera()
        {
            if (!ownsCamera) return;
            ownsCamera = false;
            GameCamera.ExtraLookAhead = 0f;
            GameCamera.HoldY = null;
        }

        private void OnDisable()
        {
            SetAttached(false);
            ReleaseCamera();
        }

        private void SetShield(bool on)
        {
            shielded = on;
            if (shieldGlow != null) shieldGlow.enabled = on;
            if (shieldRing != null) shieldRing.enabled = on;
        }

        private void Finish(PlayerController player)
        {
            state = State.Done;
            timer = 2f;
            ParticleFX.Electric(new Vector2(boardX, boardTopNow), 40);
            ParticleFX.Play(ParticleFX.Kind.Burst, new Vector2(boardX + 1f, boardTopNow + 0.5f), new Color(1f, 0.9f, 0.4f), 24);
            ScreenFeedback.Blast(0.4f);
            Sfx.Effect("Secuencia_Correcta", 0.8f);
            bool wasAttached = attached;
            switching = false;
            SetAttached(false);
            ReleaseCamera();
            SetShield(false);
            if (wasAttached && player != null)
            {
                // ¡La sinapsis te avienta! Un salto guiado hasta tierra firme (la X la llevamos nosotros un momento).
                launchFromX = player.Position.x;
                launchTime = LaunchDuration;
                player.Motor.SetVelocity(new Vector2(0f, 9f));
            }
            string msg = total > 0 ? $"¡SINAPSIS! El impulso pasó a la siguiente neurona. Neurotransmisores: {collected}/{total} (mejor combo: {bestCombo})." : "¡SINAPSIS! El impulso pasó a la siguiente neurona.";
            if (total > 0 && collected == total)
            {
                msg += " ¡TODOS!";
                AddScore(500, player != null ? player.Position : (Vector2)board.position);
            }
            GameplayEvents.RaiseMessage(msg);
            SpeedBanner.Show("¡SINAPSIS!", new Color(1f, 0.9f, 0.4f), 1.2f);
        }

        private void PlaceBoard(float dt)
        {
            if (board == null) return;
            bool visible = state != State.Done;
            float bob = state == State.Riding && !switching ? Mathf.Sin(Time.time * 18f) * 0.03f : 0f;
            board.position = new Vector3(boardX, boardTopNow + bob, 0f);
            board.gameObject.SetActive(visible);

            float speed01 = state == State.Riding ? Mathf.InverseLerp(MinSpeed, MaxSpeed, speed) : 0.2f;
            if (halo != null) halo.transform.localScale = new Vector3(boardWidth * (1.5f + speed01 * 0.8f), 1.6f + Mathf.Sin(Time.time * 25f) * 0.2f, 1f);

            // Cuadros del dibujo (si hay Impulso01..), y si no, el dibujo tiembla un poquito.
            if (boardSprite != null && boardFrames != null && boardFrames.Length > 1)
            {
                frameTime += dt * (10f + speed01 * 10f);
                boardSprite.sprite = boardFrames[(int)frameTime % boardFrames.Length];
            }
            else if (boardSprite != null)
                boardSprite.transform.localScale = new Vector3(boardSpriteScale.x, boardSpriteScale.y * (1f + Mathf.Sin(Time.time * 30f) * 0.05f), 1f);

            float half = boardWidth * 0.5f;
            Vector2 c = new Vector2(boardX, boardTopNow - 0.25f);
            if (arcTop != null) { arcTop.Show(visible); arcTop.SetEnds(c + new Vector2(-half - 0.6f - speed01 * 1.2f, 0.05f), c + new Vector2(half + 0.3f, 0.1f)); }
            if (arcLow != null) { arcLow.Show(visible); arcLow.SetEnds(c + new Vector2(-half - 0.2f - speed01 * 2f, -0.15f), c + new Vector2(half, -0.1f)); }
            if (legBack != null) { legBack.Show(visible); legBack.SetEnds(c + new Vector2(-half * 0.6f, -0.1f), new Vector2(boardX - half * 0.8f, boardTopNow - 0.65f)); }
            if (legFront != null) { legFront.Show(visible); legFront.SetEnds(c + new Vector2(half * 0.6f, -0.1f), new Vector2(boardX + half * 0.7f, boardTopNow - 0.65f)); }

            // Estela de chispas y nodos de Ranvier que se encienden al pasar (solo en la fibra donde vas).
            if (state == State.Riding)
            {
                emit -= dt;
                if (emit <= 0f)
                {
                    emit = Mathf.Lerp(0.05f, 0.02f, speed01);
                    ParticleFX.Electric(new Vector2(boardX - half - 0.3f, boardTopNow - 0.25f + Random.Range(-0.2f, 0.2f)), 2);
                }
            }
            for (int i = 0; i < nodes.Count; i++)
            {
                SpriteRenderer n = nodes[i];
                if (n == null) continue;
                float d = boardX - nodeX[i];
                float lit = state == State.Riding && nodeLane[i] == lane && d > -1f && d < 3f ? 1f : 0f;
                Color col = n.color;
                col.a = Mathf.MoveTowards(col.a, lit > 0f ? 1f : 0.25f, dt * 4f);
                n.color = col;
                n.transform.localScale = Vector3.one * (0.9f + col.a * 0.9f);
            }
        }

        private void Update()
        {
            // Descargas: se prenden y se apagan con su ritmo (con aviso antes de prenderse).
            float t = Time.time;
            foreach (ObstacleView v in views)
            {
                switch (v.data.kind)
                {
                    case SurfObstacle.Kind.Germ:
                        if (v.popped) break;
                        v.root.position = new Vector3(v.data.x, LaneTop(v.data.lane) + GermHeight(v.data) + Mathf.Sin(t * 3f + v.data.x) * 0.2f, 0f);
                        ShootGerm(v);
                        break;
                    case SurfObstacle.Kind.Block:
                        if (v.warn != null) v.warn.color = new Color(1f, 0.25f, 0.3f, 0.25f + Mathf.Abs(Mathf.Sin(t * 4f + v.data.x)) * 0.3f);
                        break;
                    case SurfObstacle.Kind.Discharge:
                    {
                        float period = Mathf.Max(0.5f, v.data.period);
                        float c = Mathf.Repeat(t + v.data.phase, period);
                        bool on = c < v.data.onTime;
                        float untilOn = period - c;
                        if (on != v.On)
                        {
                            v.On = on;
                            v.bolt.Show(on);
                            if (on && Mathf.Abs(boardX - v.data.x) < 14f) Sfx.EffectAt("Rayo_Cae", new Vector2(v.data.x, LaneTop(v.data.lane) + 2f), 0.35f);
                        }
                        if (on && Random.value < 0.3f) ParticleFX.Electric(new Vector2(v.data.x, LaneTop(v.data.lane) - 0.4f), 2);
                        if (v.warn != null)
                        {
                            float a = on ? 0.35f : untilOn < 0.45f ? Mathf.Abs(Mathf.Sin(t * 30f)) * 0.45f : 0f;
                            v.warn.color = new Color(1f, 0.95f, 0.4f, a);
                        }
                        break;
                    }
                }
            }
            foreach (PickupView o in orbs)
                if (!o.taken) o.root.localScale = Vector3.one * (1f + Mathf.Sin(t * 6f + o.pos.x) * 0.1f);

            if (shielded && shieldGlow != null)
            {
                PlayerController p = PlayerController.Current;
                if (p != null) shieldGlow.transform.position = p.Motor.Center;
                shieldGlow.transform.localScale = Vector3.one * (2.6f + Mathf.Sin(t * 5f) * 0.12f);
            }
        }

        /// <summary>Tus disparos revientan a los gérmenes flotantes.</summary>
        private void ShootGerm(ObstacleView v)
        {
            Vector2 at = v.root.position;
            for (int i = Projectile.Flying.Count - 1; i >= 0; i--)
            {
                Projectile p = Projectile.Flying[i];
                if (p == null || p.SourceTeam != Team.Player) continue;
                if ((p.Position - at).sqrMagnitude > 0.5f) continue;
                p.Consume();
                Pop(v);
                AddScore(100, at);
                return;
            }
        }

        private void Pop(ObstacleView v)
        {
            v.popped = true;
            v.root.gameObject.SetActive(false);
            ParticleFX.Play(ParticleFX.Kind.Burst, v.root.position, new Color(1f, 0.4f, 0.45f), 16);
            Sfx.EffectAt("Gas_Revienta", v.root.position, 0.6f);
        }

        private void CheckHazards(PlayerController player)
        {
            // Solo te pega lo de TU fibra (si saltas muy alto no chocas con lo de la fibra de arriba). Las alturas se
            // miden desde la tabla de tu fibra.
            Vector2 feet = player.Position;
            int at = HitLane;
            float rel = feet.y - LaneTop(at);
            var body = new Rect(feet.x - 0.35f, rel, 0.7f, player.IsCrouching ? 1f : 1.7f);
            foreach (ObstacleView v in views)
            {
                if (v.hit || v.popped) continue;
                SurfObstacle o = v.data;
                if (at < o.lane || at > Mathf.Max(o.lane, o.laneTo)) continue;
                bool touch = false;
                switch (o.kind)
                {
                    case SurfObstacle.Kind.Lesion:
                        touch = body.Overlaps(new Rect(o.x - 0.45f, -0.2f, 0.9f, Mathf.Max(0.6f, o.height) + 0.1f));
                        break;
                    case SurfObstacle.Kind.Germ:
                    {
                        Vector2 g = new Vector2(v.root.position.x, v.root.position.y - LaneTop(o.lane));
                        float cx = Mathf.Clamp(g.x, body.xMin, body.xMax), cy = Mathf.Clamp(g.y, body.yMin, body.yMax);
                        touch = (new Vector2(cx, cy) - g).sqrMagnitude < 0.5f * 0.5f;
                        break;
                    }
                    case SurfObstacle.Kind.Discharge:   // no se salta
                        touch = v.On && Mathf.Abs(feet.x - o.x) < 0.6f;
                        break;
                    case SurfObstacle.Kind.Block:       // no se salta: hay que cambiarse de fibra
                        touch = Mathf.Abs(feet.x - o.x) < 0.9f;
                        break;
                }
                if (!touch) continue;
                v.hit = true;
                if (o.kind == SurfObstacle.Kind.Germ) Pop(v);
                combo = 0;
                comboTimer = 0f;
                if (shielded)
                {
                    // La mielina aísla: este golpe no te hace nada.
                    SetShield(false);
                    ParticleFX.Play(ParticleFX.Kind.Burst, player.Motor.Center, new Color(0.8f, 0.65f, 1f), 20);
                    Sfx.Effect("Escudo_Bloquea", 0.8f);
                    SpeedBanner.Show("¡MIELINA!", new Color(0.8f, 0.65f, 1f), 0.8f);
                    continue;
                }
                DamageInfo info = DamageInfo.Create(damage, DamageKind.Environment, Team.Neutral, new Vector2(o.x, feet.y + 0.8f));
                info.blockable = false;
                info.knockback = 0f;
                player.Health.ApplyDamage(info);
                ScreenFeedback.Blast(0.3f);
                ParticleFX.Electric(feet + Vector2.up * 0.8f, 14);
                speed = Mathf.Max(MinSpeed, speed * 0.75f);   // el golpe te frena
            }

            Vector2 center = feet + Vector2.up * 0.9f;
            foreach (PickupView o in orbs)
            {
                if (o.taken || (o.pos - center).sqrMagnitude > 0.95f * 0.95f) continue;
                o.taken = true;
                o.root.gameObject.SetActive(false);
                if (o.data.kind == SurfPickup.Kind.Myelin)
                {
                    SetShield(true);
                    ParticleFX.Play(ParticleFX.Kind.Sparkle, o.pos, new Color(0.8f, 0.65f, 1f), 14);
                    Sfx.Effect("Recoger_Vida", 0.6f);
                    SpeedBanner.Show("MIELINA", new Color(0.8f, 0.65f, 1f), 0.8f);
                    GameplayEvents.RaiseMessage("Vaina de MIELINA: aísla el axón. El siguiente golpe no te hace daño.");
                    continue;
                }
                collected++;
                // COMBO: neurotransmisores seguidos (sin dejar pasar 1.2 s) multiplican los puntos, hasta x5.
                combo = comboTimer > 0f ? combo + 1 : 1;
                comboTimer = 1.2f;
                bestCombo = Mathf.Max(bestCombo, combo);
                int mult = Mathf.Min(5, 1 + (combo - 1) / 2);
                ParticleFX.Sparkle(o.pos, new Color(1f, 0.85f, 0.35f));
                Sfx.Effect("Recoger_Capsula", 0.35f);
                AddScore(25 * mult, o.pos);
                if (combo >= 3 && combo % 2 == 1) SpeedBanner.Show($"COMBO x{mult}", new Color(1f, 0.85f, 0.35f), 0.7f);
                if (collected % 5 == 0) { player.Health.Heal(6f); ParticleFX.Play(ParticleFX.Kind.Heal, center, new Color(0.5f, 1f, 0.6f), 10); }
            }
        }

        /// <summary>Aterrizaje limpio después de un salto de verdad: chispas y unos puntos (ya no acelera).</summary>
        private void CheckLanding(PlayerController player, float dt)
        {
            if (switching) { airTime = 0f; wasGrounded = true; return; }   // el brinquito de cambiar de fibra no cuenta
            bool grounded = player.Motor.IsGrounded;
            if (!grounded) airTime += dt;
            else if (!wasGrounded)
            {
                if (airTime > 0.35f)
                {
                    ParticleFX.Electric(player.Position, 10);
                    AddScore(10, player.Position);
                }
                airTime = 0f;
            }
            wasGrounded = grounded;
        }

        private static void AddScore(int points, Vector2 at)
        {
            LevelManager lm = LevelManager.Current;
            if (lm != null && lm.Stats != null) lm.Stats.AddScoreAt(points, at);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.85f, 1f, 0.8f);
            for (int i = 0; i < Mathf.Max(1, lanes); i++)
                Gizmos.DrawLine(new Vector3(startX, LaneTop(i), 0f), new Vector3(endX, LaneTop(i), 0f));
            foreach (SurfObstacle o in obstacles) Gizmos.DrawWireCube(new Vector3(o.x, LaneTop(o.lane) + 1f, 0f), new Vector3(0.8f, 2f, 0f));
        }
    }
}
