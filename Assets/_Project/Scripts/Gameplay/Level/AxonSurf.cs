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
        public enum Kind { Lesion, Germ, Discharge, Block, Dead }
        public Kind kind;
        public float x;
        [Tooltip("Lesión: alto sobre la tabla. Germen: a qué altura flota sobre la tabla (negativo = la de siempre).")]
        public float height;
        [Tooltip("Descarga: segundos de un ciclo (prendida + apagada) y cuánto dura prendida.")]
        public float period, onTime, phase;
        [Tooltip("Fibra (carril) donde está: 0 = la de abajo. La descarga cubre de 'lane' a 'laneTo'.")]
        public int lane, laneTo;
        [Tooltip("Fibra muerta: cuánto mide (desde x).")]
        public float length;
    }

    /// <summary>Lo que se recoge surfeando (lo coloca SceneSetup).</summary>
    [System.Serializable]
    public struct SurfPickup
    {
        public enum Kind { Neurotransmitter, Myelin, Node, Vaccine, Heal, Anesthetic, Capsid }
        public Kind kind;
        public float x;
        [Tooltip("Altura sobre la tabla de su fibra.")]
        public float height;
        public int lane;
    }

    /// <summary>
    /// SURF DEL IMPULSO NERVIOSO (Médula). Súbete al impulso (un rayo que corre por el axón) y te lleva sobre un hueco
    /// largo. Vas "pegado" a la tabla: saltas y caes en ella.
    ///  - Hasta 4 FIBRAS paralelas (carriles): ↑ / ↓ te cambia de fibra con un brinquito (no te puedes caer). La carrera
    ///    contra el Poliovirus tiene las cuatro (SurfTrack); la sala de la Médula de la pelea final, tres.
    ///  - → ACELERA, ← FRENA (sirve para cruzar las DESCARGAS cuando están apagadas).
    ///  - LESIONES (placas sin mielina, como en la esclerosis múltiple): sáltalas.
    ///  - BLOQUEOS DE CONDUCCIÓN (la fibra está cortada): no se saltan; cámbiate de fibra.
    ///  - GÉRMENES flotando: dispárales, sáltalos o cámbiate de fibra.
    ///  - DESCARGAS: columnas de rayo en una o varias fibras que se prenden y apagan (con aviso). No se saltan. Una línea
    ///    tenue marca siempre dónde caen; al cargarse parpadea. En la carrera nunca tapan todas las fibras a la vez.
    ///  - NEUROTRANSMISORES: recógelos (puntos; cada 4 te curan un poco). Seguidos hacen COMBO (x2, x3...).
    ///  - Vaina de MIELINA: te protege del siguiente golpe (la mielina aísla el axón).
    ///  - SUERO (frasco verde): te cura bastante. En las estaciones de entre tramos hay más.
    ///  - ANESTÉSICO (ampolleta azul): bloquea los canales de sodio y TODAS las descargas se apagan un rato.
    ///  - ANTICÁPSIDE (cápsula naranja): le tumba el escudo al Poliovirus y le puedes bajar otro tanto de vida.
    ///  - Un golpe te deja un momento invulnerable: dos trampas juntas ya no te pegan las dos.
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
        [SerializeField] private float damage = 7f;   // antes 10: con cuatro fibras se juntaban demasiados golpes
        [Tooltip("Fibras (carriles) paralelas: 1 = un solo axón; 3 o 4 = te cambias de fibra con ↑ / ↓.")]
        [SerializeField, Range(1, 4)] private int lanes = 1;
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
        [Tooltip("Tramo de la carrera de la médula (1 a 5): el jefe que te persigue ataca según el tramo.")]
        [SerializeField] private int tramo;
        [Tooltip("DECUSACIÓN: zonas (x inicio, x fin) donde las fibras se cruzan: al pasar el centro apareces del otro lado.")]
        [SerializeField] private List<Vector2> crossings = new List<Vector2>();
        [Tooltip("Puntos de regreso a media carrera: si te caes o mueres, vuelves a la tabla aquí y no al inicio.")]
        [SerializeField] private List<float> resumes = new List<float>();
        [Tooltip("Distribución con la que se armó la carrera (SurfTrack.Layout). Las escenas viejas (0) se rearman solas al abrir.")]
        [SerializeField, HideInInspector] private int layout;

        /// <summary>El surf que vas montando ahora (null si ninguno).</summary>
        public static AxonSurf Active { get; private set; }
        /// <summary>Se avisa al llegar a la sinapsis del final.</summary>
        public static event System.Action<AxonSurf> RunFinished;

        /// <summary>ANESTÉSICO: mientras dure, ninguna descarga prende (bloquea los canales de sodio, como la lidocaína).</summary>
        public static bool DischargesOff => Time.time < dischargesOffUntil;
        /// <summary>Segundos que le quedan al anestésico (0 = ya pasó).</summary>
        public static float AnesthesiaLeft => Mathf.Max(0f, dischargesOffUntil - Time.time);
        private static float dischargesOffUntil;

        /// <summary>Apaga las descargas ese rato (se suma al que quedaba).</summary>
        public static void SilenceDischarges(float seconds) =>
            dischargesOffUntil = Mathf.Max(Time.time, dischargesOffUntil) + seconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Active = null; RunFinished = null; dischargesOffUntil = 0f; }

        public int Tramo => tramo;
        public bool IsRiding => state == State.Riding || state == State.Starting;
        public float BoardX => boardX;
        public float BoardSpeed => state == State.Riding ? speed : 0f;
        public int Lanes => lanes;
        public int PlayerLane => lane;
        public float StartX => startX;
        public float EndX => endX;
        /// <summary>Velocidad de crucero (0.6 a 1.3 veces con ← y →).</summary>
        public float Cruise => cruise;
        /// <summary>Altura de la tabla de esa fibra en esa X (cuenta los cruces de la decusación).</summary>
        public float LaneY(int index, float x) => LaneTopAt(index, x);

        private enum State { Waiting, Starting, Riding, Done }
        private State state;
        private float boardX, speed, timer, frameTime, emit, detachedTime;
        private float offset, launchFromX, launchTime;
        private Vector3 boardSpriteScale;
        private const float LaunchDuration = 0.55f;
        private const float Accel = 7f;                          // acelera / frena (antes 14 y con acelerones: costaba controlarlo)
        private const float SwitchTime = 0.2f, SwitchArc = 0.35f; // el brinquito de cambiar de fibra
        // Descargas: avisan 0.8 s (antes 0.45), los primeros 0.1 s no pegan y la columna daña lo que se ve de ella.
        private const float DischargeWarning = 1f, DischargeGrace = 0.15f, DischargeHalfWidth = 0.5f;   // más aviso y más margen
        /// <summary>Lo que cura el suero, lo que dura la anestesia y cuánta vida de más le puedes bajar al jefe con un anticápside.</summary>
        public const float HealAmount = 28f, AnesthesiaSeconds = 10f, CapsidBonus = 0.05f;
        /// <summary>Invulnerabilidad después de un golpe de la carrera: dos trampas juntas no te pegan las dos.</summary>
        private const float HurtGrace = 1f;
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
        private float resumeBoardX = float.NaN, boostTimer, chainTimer;
        private int chain;

        private class ObstacleView
        {
            public SurfObstacle data;
            public Transform root;
            public LightningBolt bolt;
            public SpriteRenderer warn;
            public bool hit, popped;
            public bool On, charging;
            public float onSince;       // descarga: cuándo se prendió
            public bool runtime;        // lo puso el jefe durante la carrera (se borra al reiniciar)
            public float activeAt;      // fibra muerta: desde cuándo "mata" (antes avisa)
            public SpriteRenderer body; // fibra muerta: el tramo oscuro. Descarga: la línea tenue que marca dónde cae
            public Transform emitter, receiver;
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
        private float ResumeBoardX => float.IsNaN(resumeBoardX) ? StartBoardX : resumeBoardX;
        private float EndBoardX => endX - boardWidth * 0.5f;
        /// <summary>Altura de la tabla en esa fibra (0 = la de abajo).</summary>
        private float LaneTop(int index) => boardY + Mathf.Clamp(index, 0, lanes - 1) * laneGap;
        private float MidLaneY => boardY + (lanes - 1) * laneGap * 0.5f;

        /// <summary>Altura de la fibra en esa X: en un cruce todas se juntan al centro y se vuelven a abrir.</summary>
        private float LaneTopAt(int index, float x)
        {
            float y = LaneTop(index);
            foreach (Vector2 c in crossings)
            {
                if (x <= c.x || x >= c.y) continue;
                float k = 1f - Mathf.Abs(2f * (x - c.x) / Mathf.Max(0.01f, c.y - c.x) - 1f);
                return Mathf.Lerp(y, MidLaneY, Smooth(k));
            }
            return y;
        }

        private bool InCrossing(float x)
        {
            foreach (Vector2 c in crossings) if (x > c.x - 1.5f && x < c.y + 0.5f) return true;
            return false;
        }
        /// <summary>¿De aquí a allá se pasa por un cruce? (ahí no se puede cambiar de fibra)</summary>
        private bool CrossingBetween(float fromX, float toX)
        {
            foreach (Vector2 c in crossings) if (toX > c.x - 1.5f && fromX < c.y + 0.5f) return true;
            return false;
        }
        /// <summary>La fibra que cuenta para los golpes: a media vuelta del brinquito ya estás en la nueva.</summary>
        private int HitLane => switching && switchT < 0.45f ? laneFrom : lane;
        private float GermHeight(SurfObstacle o) => o.height >= 0f ? o.height : lanes > 1 ? 1.05f : 2.6f;
        private static float Smooth(float k) => k * k * (3f - 2f * k);

        public void Configure(float fromX, float toX, float topY, float floor, float cruiseSpeed, string message)
        {
            startX = fromX; endX = toX; boardY = topY; floorY = floor; cruise = cruiseSpeed; introMessage = message;
        }

        /// <summary>Cuántas fibras paralelas (1 a 4) y qué tan separadas.</summary>
        public void ConfigureLanes(int count, float gap = 2.3f)
        {
            lanes = Mathf.Clamp(count, 1, 4);
            laneGap = gap;
        }

        // ---------- La carrera contra el Poliovirus (la arma SurfTrack) ----------

        /// <summary>Cuatro líneas y más arriba. 'rise' = altura de la de abajo sobre el piso. 'speed' = crucero del tramo.</summary>
        internal void UseRaceLayout(int count, float gap, float rise, int layoutVersion, float speed)
        {
            ConfigureLanes(count, gap);
            boardY = floorY + rise;
            layout = layoutVersion;
            if (speed > 0f) cruise = speed;
        }

        /// <summary>Quita obstáculos, premios y puntos de regreso (para volver a armar la carrera).</summary>
        internal void ClearTrack()
        {
            obstacles.Clear();
            items.Clear();
            pickups.Clear();
            resumes.Clear();
        }

        /// <summary>Hasta dónde iba el armado (para deshacer un patrón que no dejaba por dónde pasar).</summary>
        internal struct TrackMark { public int obstacles, items; }

        internal TrackMark Mark() => new TrackMark { obstacles = obstacles.Count, items = items.Count };

        internal void Rewind(TrackMark mark)
        {
            obstacles.RemoveRange(mark.obstacles, obstacles.Count - mark.obstacles);
            items.RemoveRange(mark.items, items.Count - mark.items);
        }

        /// <summary>¿Esa X está en un cruce de la decusación o a menos de 'margin' de uno?</summary>
        internal bool NearCrossing(float x, float margin)
        {
            foreach (Vector2 c in crossings) if (x > c.x - margin && x < c.y + margin) return true;
            return false;
        }

        /// <summary>El obstáculo visto como regla (qué tapa y cuándo), con el ancho del caballero ya sumado.</summary>
        internal static SurfHazard HazardOf(SurfObstacle o, float activeAt = 0f)
        {
            var h = new SurfHazard { laneLow = o.lane, laneHigh = Mathf.Max(o.lane, o.laneTo), activeAt = activeAt };
            float half = 0.8f;
            switch (o.kind)
            {
                case SurfObstacle.Kind.Lesion: h.needsJump = true; break;
                case SurfObstacle.Kind.Germ: h.needsJump = true; half = 0.9f; break;   // también se le puede disparar
                case SurfObstacle.Kind.Block: half = 1f; break;
                case SurfObstacle.Kind.Discharge:
                    half = DischargeHalfWidth + 0.1f;
                    h.period = Mathf.Max(0.5f, o.period);
                    h.onTime = DischargesOff ? 0f : o.onTime;   // con anestesia no prende: deja de contar como peligro
                    h.phase = o.phase;
                    break;
                case SurfObstacle.Kind.Dead:
                    h.from = o.x;
                    h.to = o.x + o.length;
                    return h;
            }
            h.from = o.x - half;
            h.to = o.x + half;
            return h;
        }

        internal List<SurfHazard> HazardsBetween(float fromX, float toX)
        {
            var list = new List<SurfHazard>();
            foreach (SurfObstacle o in obstacles)
            {
                SurfHazard h = HazardOf(o);
                if (h.to >= fromX && h.from <= toX) list.Add(h);
            }
            return list;
        }

        private readonly List<SurfHazard> ahead = new List<SurfHazard>();

        /// <summary>
        /// ¿Queda por dónde pasar si además ponen 'extra'? Lo pregunta el jefe antes de cada ataque: mira lo que viene en
        /// los próximos 'seconds' segundos (descargas con su ritmo de verdad, fibras muertas, bloqueos...) desde donde
        /// vas ahora. canSwitch / canJump = false si esa acción está paralizada.
        /// 'anyLane' = tiene que haber salida desde CUALQUIER fibra, no solo desde la tuya: para lo que dura mucho
        /// (una fibra muerta), porque para cuando llegues puedes ir en otra.
        /// </summary>
        public bool RouteOpen(IList<SurfHazard> extra, bool canSwitch = true, bool canJump = true, float seconds = 3f, bool anyLane = false)
        {
            if (lanes <= 1) return false;
            float x = boardX + offset, reach = cruise * 1.25f * seconds + 4f;
            ahead.Clear();
            foreach (ObstacleView v in views)
            {
                if (v.hit || v.popped) continue;
                SurfHazard h = HazardOf(v.data, v.activeAt);
                if (h.to >= x - 1f && h.from <= x + reach) ahead.Add(h);
            }
            if (extra != null) for (int i = 0; i < extra.Count; i++) ahead.Add(extra[i]);
            // A la velocidad que llevas (también con el acelerón de un nodo de Ranvier) y a la de crucero: que baste con
            // cambiar de fibra o saltar, sin tener que frenar.
            // DECUSACIÓN: dentro de un cruce no te puedes cambiar de fibra. Si el tramo que viene pasa por uno, el jefe
            // tiene que dejar salida SIN cambiarse (saltando o por donde ya vas): antes atacaba creyendo que podías.
            if (canSwitch && CrossingBetween(x, x + Mathf.Max(speed, cruise) * seconds)) canSwitch = false;
            float now = Mathf.Max(speed, cruise * 0.6f);
            for (int from = anyLane ? 0 : lane; from <= (anyLane ? lanes - 1 : lane); from++)
                if (!SurfRouteRules.Exists(ahead, lanes, from, x, now, Time.time, Mathf.Min(seconds, reach / now), canSwitch, canJump, 0.3f) ||
                    !SurfRouteRules.Exists(ahead, lanes, from, x, cruise, Time.time, seconds, canSwitch, canJump, 0.3f)) return false;
            return true;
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

        public void SetTramo(int index) => tramo = index;

        /// <summary>Decusación: las fibras se cruzan entre fromX y toX.</summary>
        public void AddCrossing(float fromX, float toX) => crossings.Add(new Vector2(fromX, toX));

        /// <summary>Punto de regreso a media carrera.</summary>
        public void AddResume(float x) => resumes.Add(x);

        /// <summary>Anillo de un NODO DE RANVIER: tómalo y el impulso salta (acelerón). Seguidos, más rápido.</summary>
        public void AddNode(float x, int lane = 0, float height = 0.9f) => AddItem(SurfPickup.Kind.Node, x, height, lane);

        /// <summary>VACUNA: inmune a la parálisis un rato y tus disparos le hacen más daño al Poliovirus.</summary>
        public void AddVaccine(float x, int lane = 0, float height = 0.9f) => AddItem(SurfPickup.Kind.Vaccine, x, height, lane);

        /// <summary>SUERO: frasco de suero que te cura (<see cref="HealAmount"/>).</summary>
        public void AddHeal(float x, int lane = 0, float height = 0.9f) => AddItem(SurfPickup.Kind.Heal, x, height, lane);

        /// <summary>ANESTÉSICO: apaga todas las descargas <see cref="AnesthesiaSeconds"/> segundos.</summary>
        public void AddAnesthetic(float x, int lane = 0, float height = 0.9f) => AddItem(SurfPickup.Kind.Anesthetic, x, height, lane);

        /// <summary>ANTICÁPSIDE: le tumba el escudo al Poliovirus y le deja bajar otro tanto de vida.</summary>
        public void AddCapsid(float x, int lane = 0, float height = 0.9f) => AddItem(SurfPickup.Kind.Capsid, x, height, lane);

        /// <summary>Fibra MUERTA (el polio mató la neurona): ese tramo de la fibra no conduce. Cámbiate de fibra.</summary>
        public void AddDeadFiber(float x, int lane, float length) =>
            obstacles.Add(new SurfObstacle { kind = SurfObstacle.Kind.Dead, x = x, lane = lane, laneTo = lane, length = length });

        /// <summary>
        /// El jefe mata una fibra durante la carrera: avisa 'warn' segundos (parpadea en rojo) y luego no conduce.
        /// </summary>
        public void KillFiberAhead(float x, int lane, float length, float warn)
        {
            if (lanes <= 1 || InCrossing(x) || InCrossing(x + length)) return;
            var o = new SurfObstacle { kind = SurfObstacle.Kind.Dead, x = x, lane = Mathf.Clamp(lane, 0, lanes - 1), laneTo = lane, length = length };
            ObstacleView v = BuildObstacle(o);
            v.runtime = true;
            v.activeAt = Time.time + warn;
            views.Add(v);
        }

        private void AddItem(SurfPickup.Kind kind, float x, float height, int lane) =>
            items.Add(new SurfPickup { kind = kind, x = x, height = height, lane = lane });

        // ---------- Armado ----------

        private void Start()
        {
            // Escena armada con la distribución anterior (tres fibras, más abajo): se rearma igual que una nueva.
            if (tramo > 0 && layout < SurfTrack.Layout)
            {
                SurfTrack.Build(this, tramo);
                if (!string.IsNullOrEmpty(introMessage)) introMessage = introMessage.Replace("vete a la tercera", "vete a una libre");
            }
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
            Transform axon = new GameObject(lanes > 1 ? $"Axon_Fibra{index + 1}" : "Axon").transform;
            axon.SetParent(transform, false);
            axon.position = Vector3.zero;
            // Tramos rectos entre los cruces; en cada cruce, dos tubos en diagonal que se juntan al centro (una X).
            var sorted = new List<Vector2>(crossings);
            sorted.Sort((a, b) => a.x.CompareTo(b.x));
            float from = startX;
            foreach (Vector2 c in sorted)
            {
                Straight(axon, index, from, c.x);
                float mid = (c.x + c.y) * 0.5f;
                Tube(axon, new Vector2(c.x, LaneTop(index) - 0.65f), new Vector2(mid, MidLaneY - 0.65f));
                Tube(axon, new Vector2(mid, MidLaneY - 0.65f), new Vector2(c.y, LaneTop(index) - 0.65f));
                from = c.y;
            }
            Straight(axon, index, from, endX);
        }

        private static void Tube(Transform parent, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float len = d.magnitude + 0.3f;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            SpriteRenderer tube = CodeSprites.Add(parent, CodeSprites.Square, new Color(0.12f, 0.2f, 0.5f, 0.95f), -12, (a + b) * 0.5f, new Vector2(len, 0.42f), "Tubo");
            tube.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            SpriteRenderer shine = CodeSprites.Add(parent, CodeSprites.Square, new Color(0.45f, 0.8f, 1f, 0.8f), -11, (a + b) * 0.5f, new Vector2(len, 0.08f), "Brillo");
            shine.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void Straight(Transform axon, int index, float fromX, float toX)
        {
            if (toX - fromX < 0.1f) return;
            float y = LaneTop(index) - 0.65f;
            Tube(axon, new Vector2(fromX - 0.5f, y), new Vector2(toX + 0.5f, y));
            // Vainas de MIELINA (capsulas lilas) con NODOS DE RANVIER entre ellas, que se encienden al pasar el impulso.
            // Cada fibra las tiene un poco recorridas, para que no se vean como una cuadrícula.
            for (float x = fromX + 1.2f + index * 1.1f; x < toX - 0.6f; x += 3.4f)
            {
                CodeSprites.Add(axon, CodeSprites.Circle, new Color(0.08f, 0.05f, 0.2f, 1f), -10, new Vector2(x, y), new Vector2(3.05f, 0.95f), "MielinaBorde");
                CodeSprites.Add(axon, CodeSprites.Circle, new Color(0.62f, 0.5f, 0.95f, 1f), -9, new Vector2(x, y), new Vector2(2.9f, 0.8f), "Mielina");
                CodeSprites.Add(axon, CodeSprites.Circle, new Color(1f, 1f, 1f, 0.35f), -8, new Vector2(x - 0.6f, y + 0.18f), new Vector2(1.1f, 0.18f), "Brillo");
                float nx = x + 1.7f;
                if (nx > toX) continue;
                nodes.Add(CodeSprites.Add(axon, CodeSprites.Glow, new Color(0.6f, 0.95f, 1f, 0.25f), -7, new Vector2(nx, y), new Vector2(0.9f, 0.9f), "NodoRanvier"));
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
                case SurfObstacle.Kind.Dead:
                {
                    // Fibra MUERTA: el tramo del axón se ve gris y apagado, con chispas moradas. Antes de "morir" parpadea.
                    float len = Mathf.Max(1f, o.length);
                    v.root.position = new Vector3(o.x, top, 0f);
                    v.warn = CodeSprites.Add(v.root, CodeSprites.Glow, new Color(1f, 0.25f, 0.55f, 0f), 3, new Vector2(len * 0.5f, 0.6f), new Vector2(len + 1.5f, 2.6f), "Aviso");
                    v.body = CodeSprites.Add(v.root, CodeSprites.Square, new Color(0.16f, 0.13f, 0.2f, 0.95f), 4, new Vector2(len * 0.5f, -0.55f), new Vector2(len, 0.6f), "FibraMuerta");
                    for (float k = 0.6f; k < len; k += 1.4f)
                    {
                        SpriteRenderer crack = CodeSprites.Add(v.root, CodeSprites.Square, new Color(0.75f, 0.35f, 1f, 0.9f), 5,
                            new Vector2(k, -0.55f), new Vector2(0.4f, 0.07f), "Grieta");
                        crack.transform.localRotation = Quaternion.Euler(0f, 0f, (k * 37f) % 60f - 30f);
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
                    // La línea por donde cae: siempre se ve un poco, para saber qué fibras tapa aunque esté apagada.
                    v.body = CodeSprites.Add(v.root, CodeSprites.Square, new Color(0.5f, 0.9f, 1f, 0.12f), 4, new Vector2(0f, (emitter - 0.55f) * 0.5f),
                        new Vector2(0.14f, emitter + 0.5f), "Guia");
                    v.emitter = CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.9f, 0.85f, 0.3f, 0.9f), 5, new Vector2(0f, emitter), new Vector2(0.9f, 0.5f), "Emisor").transform;
                    v.receiver = CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.9f, 0.85f, 0.3f, 0.9f), 5, new Vector2(0f, -0.55f), new Vector2(0.9f, 0.4f), "Receptor").transform;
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
            v.root = new GameObject(p.kind.ToString()).transform;
            v.root.SetParent(transform, false);
            v.root.position = v.pos;
            if (p.kind == SurfPickup.Kind.Node)
            {
                // Nodo de Ranvier: un aro de luz turquesa (pásalo y el impulso salta).
                CodeSprites.Add(v.root, CodeSprites.Glow, new Color(0.4f, 1f, 1f, 0.55f), 10, Vector2.zero, Vector2.one * 1.9f, "Brillo");
                CodeSprites.Add(v.root, CodeSprites.Ring, new Color(0.55f, 1f, 1f, 1f), 11, Vector2.zero, new Vector2(0.7f, 1.5f), "Aro");
                CodeSprites.Add(v.root, CodeSprites.Ring, new Color(1f, 1f, 1f, 0.8f), 12, Vector2.zero, new Vector2(0.45f, 1.1f), "AroDentro");
                return v;
            }
            if (p.kind == SurfPickup.Kind.Vaccine)
            {
                // Vacuna: jeringa blanca con banda azul y una cruz.
                CodeSprites.Add(v.root, CodeSprites.Glow, new Color(0.5f, 0.85f, 1f, 0.6f), 10, Vector2.zero, Vector2.one * 1.8f, "Brillo");
                CodeSprites.Add(v.root, CodeSprites.Capsule, new Color(0.1f, 0.2f, 0.35f), 11, Vector2.zero, new Vector2(1.15f, 1.1f), "Borde");
                CodeSprites.Add(v.root, CodeSprites.Capsule, new Color(0.95f, 0.98f, 1f), 12, Vector2.zero, new Vector2(1.02f, 0.88f), "Jeringa");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(0.3f, 0.6f, 1f), 13, new Vector2(0.05f, 0f), new Vector2(0.22f, 0.44f), "Banda");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(0.95f, 0.98f, 1f), 13, new Vector2(0.62f, 0f), new Vector2(0.3f, 0.06f), "Aguja");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(1f, 0.3f, 0.35f), 14, new Vector2(-0.28f, 0f), new Vector2(0.18f, 0.05f), "Cruz1");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(1f, 0.3f, 0.35f), 14, new Vector2(-0.28f, 0f), new Vector2(0.05f, 0.18f), "Cruz2");
                return v;
            }
            if (p.kind == SurfPickup.Kind.Heal)
            {
                // Suero: frasquito verde con una cruz (cura).
                CodeSprites.Add(v.root, CodeSprites.Glow, new Color(0.45f, 1f, 0.6f, 0.6f), 10, Vector2.zero, Vector2.one * 1.7f, "Brillo");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(0.05f, 0.25f, 0.15f), 11, Vector2.zero, new Vector2(0.78f, 0.98f), "Borde");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(0.5f, 1f, 0.68f), 12, new Vector2(0f, -0.08f), new Vector2(0.62f, 0.66f), "Liquido");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(0.9f, 1f, 0.95f), 12, new Vector2(0f, 0.34f), new Vector2(0.66f, 0.2f), "Tapa");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(1f, 0.35f, 0.4f), 13, new Vector2(0f, -0.08f), new Vector2(0.34f, 0.1f), "Cruz1");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(1f, 0.35f, 0.4f), 13, new Vector2(0f, -0.08f), new Vector2(0.1f, 0.34f), "Cruz2");
                return v;
            }
            if (p.kind == SurfPickup.Kind.Anesthetic)
            {
                // Anestésico: ampolleta azul hielo con un rayo tachado (bloquea los canales de sodio).
                CodeSprites.Add(v.root, CodeSprites.Glow, new Color(0.35f, 0.8f, 1f, 0.6f), 10, Vector2.zero, Vector2.one * 1.8f, "Brillo");
                CodeSprites.Add(v.root, CodeSprites.Capsule, new Color(0.04f, 0.14f, 0.3f), 11, Vector2.zero, new Vector2(0.72f, 1.05f), "Borde");
                CodeSprites.Add(v.root, CodeSprites.Capsule, new Color(0.55f, 0.88f, 1f), 12, Vector2.zero, new Vector2(0.58f, 0.9f), "Ampolleta");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(1f, 0.95f, 0.5f), 13, new Vector2(0f, 0.05f), new Vector2(0.12f, 0.42f), "Rayo");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(0.15f, 0.25f, 0.45f), 14, Vector2.zero, new Vector2(0.62f, 0.1f), "Tache");
                return v;
            }
            if (p.kind == SurfPickup.Kind.Capsid)
            {
                // Anticápside: cápsula naranja con el veinte caras del virus roto adentro.
                CodeSprites.Add(v.root, CodeSprites.Glow, new Color(1f, 0.6f, 0.25f, 0.6f), 10, Vector2.zero, Vector2.one * 1.8f, "Brillo");
                CodeSprites.Add(v.root, CodeSprites.Circle, new Color(0.3f, 0.12f, 0.02f), 11, Vector2.zero, Vector2.one * 0.98f, "Borde");
                CodeSprites.Add(v.root, CodeSprites.Circle, new Color(1f, 0.68f, 0.25f), 12, Vector2.zero, Vector2.one * 0.84f, "Capsula");
                CodeSprites.Add(v.root, CodeSprites.Ring, new Color(0.35f, 0.18f, 0.5f, 0.95f), 13, Vector2.zero, Vector2.one * 0.56f, "Capside");
                CodeSprites.Add(v.root, CodeSprites.Square, new Color(1f, 0.95f, 0.85f), 14, new Vector2(0.02f, 0f), new Vector2(0.52f, 0.09f), "Rotura");
                return v;
            }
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
            if (Active == this) Active = null;
            SetAttached(false);
            ReleaseCamera();
            boardX = ResumeBoardX;
            boostTimer = chainTimer = 0f;
            chain = 0;
            // Lo que puso el jefe se va (al volver a empezar, empieza limpio).
            for (int i = views.Count - 1; i >= 0; i--)
            {
                if (!views[i].runtime) continue;
                if (views[i].root != null) Destroy(views[i].root.gameObject);
                views.RemoveAt(i);
            }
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

        /// <summary>Guarda el punto de regreso: si mueres en este surf, reapareces sobre la tabla aquí.</summary>
        private void SaveResume(float atBoardX)
        {
            resumeBoardX = atBoardX;
            LevelManager level = LevelManager.Current;
            if (level != null) level.SetLocalCheckpoint(this, new Vector2(atBoardX, LaneTop(0) + 1.3f));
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
                        Active = this;
                        SaveResume(boardX);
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
                    // Conducción saltatoria: el nodo de Ranvier te da un acelerón (más fuerte si los tomas seguidos).
                    if (boostTimer > 0f) { boostTimer -= dt; target = cruise * (1.6f + Mathf.Min(chain, 4) * 0.12f); }
                    if (chainTimer > 0f) { chainTimer -= dt; if (chainTimer <= 0f) chain = 0; }
                    speed = Mathf.MoveTowards(speed, target, Accel * (boostTimer > 0f ? 3f : 1f) * dt);
                    if (comboTimer > 0f) { comboTimer -= dt; if (comboTimer <= 0f) combo = 0; }
                    float before = boardX;
                    boardX += speed * dt;
                    // Puntos de regreso a media carrera.
                    foreach (float rx in resumes)
                        if (before < rx && boardX >= rx && rx > ResumeBoardX) SaveResume(rx);
                    // Decusación: al pasar el centro del cruce, tu fibra queda del otro lado.
                    foreach (Vector2 c in crossings)
                    {
                        float mid = (c.x + c.y) * 0.5f;
                        if (before < mid && boardX >= mid) MirrorLane();
                    }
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
            boardTopNow = Mathf.Lerp(LaneTopAt(laneFrom, boardX), LaneTopAt(lane, boardX), Smooth(switchT));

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
                    else if (InCrossing(boardX) && vy <= 0.5f && Mathf.Abs(y - boardTopNow) < 0.45f)
                    {
                        // En el cruce la tabla sube o baja: el caballero va pegado a ella (si no estaba saltando).
                        y = boardTopNow + 0.02f;
                        vy = 0f;
                    }
                    body.position = new Vector2(boardX + offset, y);
                    body.linearVelocity = new Vector2(0f, vy);
                    player.Motor.SetFacing(1);
                    if (player.Shooter != null) player.Shooter.Carrier = new Vector2(BoardSpeed, 0f);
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
                bool midway = !finished && ResumeBoardX > StartBoardX + 0.5f;
                if (player.Health.IsAlive)
                    player.Motor.Teleport(finished ? new Vector2(endX + 1.5f, floorY + 0.5f)
                        : midway ? new Vector2(ResumeBoardX, LaneTop(0) + 1.3f)
                        : new Vector2(startX - 1.2f, floorY + 0.5f));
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
            if (InCrossing(boardX)) return;   // en el cruce no te puedes cambiar
            if (MotorParalysis.Blocks(MotorParalysis.Ability.Lanes))
            {
                // Paralizado: la neurona motora no responde.
                ParticleFX.Play(ParticleFX.Kind.Sparkle, new Vector2(boardX, boardTopNow + 1f), new Color(0.75f, 0.4f, 1f), 6);
                return;
            }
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
            if (p == null) return;
            p.Surfing = on;
            if (!on && p.Shooter != null) p.Shooter.Carrier = Vector2.zero;
        }

        /// <summary>
        /// La cámara ve más adelante y, con varias fibras, se queda a una altura donde se ven todas. En la carrera se
        /// aleja un poco: las cuatro líneas quedan repartidas en la pantalla y la de abajo ya no va pegada a la orilla.
        /// </summary>
        private void TakeCamera()
        {
            ownsCamera = true;
            bool race = tramo > 0;
            GameCamera.ExtraLookAhead = 3f;
            GameCamera.HoldY = lanes <= 1 ? (float?)null
                : race ? LaneTop(0) + SurfTrack.ViewCenter : LaneTop(0) + (lanes - 1) * laneGap * 0.5f + 1.5f;
            GameCamera.HoldSize = race ? SurfTrack.ViewSize : (float?)null;
        }

        private void ReleaseCamera()
        {
            if (!ownsCamera) return;
            ownsCamera = false;
            GameCamera.ExtraLookAhead = 0f;
            GameCamera.HoldY = null;
            GameCamera.HoldSize = null;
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
            if (Active == this) Active = null;
            resumeBoardX = float.NaN;
            if (LevelManager.Current != null) LevelManager.Current.ClearLocalCheckpoint(this);
            boostTimer = 0f;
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
            RunFinished?.Invoke(this);
        }

        private void MirrorLane()
        {
            if (lanes <= 1) return;
            lane = lanes - 1 - lane;
            laneFrom = lane;
            switching = false;
            switchT = 1f;
            pendingSwitch = 0;
            ParticleFX.Electric(new Vector2(boardX, MidLaneY - 0.2f), 14);
            SpeedBanner.Show("¡CRUCE!", new Color(0.75f, 0.6f, 1f), 0.8f);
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
                    case SurfObstacle.Kind.Dead:
                    {
                        bool dead = t >= v.activeAt;
                        float left = v.activeAt - t;
                        if (v.warn != null)
                            v.warn.color = new Color(1f, 0.25f, 0.55f, dead ? 0.18f : Mathf.Abs(Mathf.Sin(t * 18f)) * 0.5f);
                        if (v.body != null) v.body.color = dead ? new Color(0.16f, 0.13f, 0.2f, 0.95f) : new Color(0.5f, 0.3f, 0.6f, Mathf.Clamp01(1f - left));
                        if (dead && Random.value < 0.08f) ParticleFX.Play(ParticleFX.Kind.Sparkle, new Vector2(v.data.x + Random.value * v.data.length, LaneTop(v.data.lane) - 0.5f), new Color(0.75f, 0.4f, 1f), 1);
                        break;
                    }
                    case SurfObstacle.Kind.Discharge:
                    {
                        bool numb = DischargesOff;   // anestesiadas: ni prenden ni avisan
                        float period = Mathf.Max(0.5f, v.data.period);
                        float c = Mathf.Repeat(t + v.data.phase, period);
                        bool on = c < v.data.onTime && !numb;
                        float untilOn = period - c;
                        bool charging = !on && !numb && untilOn < DischargeWarning;
                        // Solo suenan las que tienes enfrente (o apenas pasaste): si no, sería un chisporroteo continuo.
                        bool near = state == State.Riding && v.data.x > boardX - 2f && v.data.x < boardX + 13f;
                        if (on != v.On)
                        {
                            v.On = on;
                            v.onSince = t;
                            v.bolt.Show(on);
                            if (on && near) Sfx.EffectAt("Rayo_Cae", new Vector2(v.data.x, LaneTop(v.data.lane) + 2f), 0.35f);
                        }
                        v.charging = charging;
                        if (on && Random.value < 0.3f) ParticleFX.Electric(new Vector2(v.data.x, LaneTop(v.data.lane) - 0.4f), 2);
                        float load = charging ? 1f - untilOn / DischargeWarning : 0f;   // 0 a 1 mientras se carga
                        float blink = Mathf.Abs(Mathf.Sin(t * Mathf.Lerp(9f, 30f, load)));
                        if (v.warn != null)
                            v.warn.color = new Color(1f, 0.95f, 0.4f, on ? 0.35f : charging ? blink * Mathf.Lerp(0.2f, 0.5f, load) : 0f);
                        if (v.body != null)
                            v.body.color = on ? new Color(1f, 0.9f, 0.4f, 0f) : charging ? new Color(1f, 0.75f, 0.25f, 0.3f + blink * 0.5f) : new Color(0.5f, 0.9f, 1f, numb ? 0.05f : 0.12f);
                        // Dormidas se ven apagadas y azules; cuando ya va a pasar el efecto, parpadean para avisar.
                        if (v.emitter != null)
                        {
                            float back = numb && AnesthesiaLeft < 2.5f ? Mathf.Abs(Mathf.Sin(t * 12f)) : 0f;
                            Color awake = new Color(0.9f, 0.85f, 0.3f, 0.9f), sleep = new Color(0.35f, 0.5f, 0.72f, 0.75f);
                            Color tint = numb ? Color.Lerp(sleep, awake, back) : awake;
                            SpriteRenderer e = v.emitter.GetComponent<SpriteRenderer>(), r = v.receiver != null ? v.receiver.GetComponent<SpriteRenderer>() : null;
                            if (e != null) e.color = tint;
                            if (r != null) r.color = tint;
                        }
                        float swell = on ? 1.35f : 1f + load * 0.35f;
                        if (v.emitter != null) v.emitter.localScale = new Vector3(0.9f * swell, 0.5f * swell, 1f);
                        if (v.receiver != null) v.receiver.localScale = new Vector3(0.9f * swell, 0.4f * swell, 1f);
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
            float rel = feet.y - LaneTopAt(at, feet.x);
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
                    case SurfObstacle.Kind.Discharge:   // no se salta (recién prendida todavía no pega)
                        touch = v.On && Time.time - v.onSince > DischargeGrace && Mathf.Abs(feet.x - o.x) < DischargeHalfWidth;
                        break;
                    case SurfObstacle.Kind.Block:       // no se salta: hay que cambiarse de fibra
                        touch = Mathf.Abs(feet.x - o.x) < 0.9f;
                        break;
                    case SurfObstacle.Kind.Dead:        // fibra muerta: no conduce (si saltas por encima, no te pasa nada)
                        touch = Time.time >= v.activeAt && feet.x > o.x + 0.3f && feet.x < o.x + o.length - 0.3f && rel < 0.6f;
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
                if (player.Health.ApplyDamage(info).outcome != HitOutcome.Damaged) continue;
                // Un momento invulnerable: si dos trampas te caen juntas (o una descarga encima de una lesión) solo
                // cuenta una. El daño "de ambiente" normalmente no la da, y por eso esto se sentía injusto.
                player.Health.GrantInvulnerability(HurtGrace);
                ScreenFeedback.Blast(0.3f);
                ParticleFX.Electric(feet + Vector2.up * 0.8f, 14);
                speed = Mathf.Max(MinSpeed, speed * 0.75f);   // el golpe te frena
                if (o.kind == SurfObstacle.Kind.Dead) { speed = MinSpeed; SpeedBanner.Show("¡FIBRA MUERTA!", new Color(0.75f, 0.4f, 1f), 0.8f); }
            }

            Vector2 center = feet + Vector2.up * 0.9f;
            foreach (PickupView o in orbs)
            {
                if (o.taken || (o.pos - center).sqrMagnitude > 0.95f * 0.95f) continue;
                o.taken = true;
                o.root.gameObject.SetActive(false);
                if (o.data.kind == SurfPickup.Kind.Node)
                {
                    chain = chainTimer > 0f ? chain + 1 : 1;
                    chainTimer = 2.2f;
                    boostTimer = 1.1f;
                    ParticleFX.Electric(o.pos, 14);
                    Sfx.Effect("Jugador_Dash", 0.5f);
                    AdaptiveMusic.OnImpulse();   // el impulso salta: acento en la música
                    SpeedBanner.Show(chain > 1 ? $"¡SALTATORIA x{chain}!" : "¡SALTA EL IMPULSO!", new Color(0.4f, 1f, 1f), 0.6f);
                    AddScore(30 * chain, o.pos);
                    continue;
                }
                if (o.data.kind == SurfPickup.Kind.Vaccine)
                {
                    MotorParalysis.Immunize(12f);
                    ParticleFX.Play(ParticleFX.Kind.Sparkle, o.pos, new Color(0.5f, 0.85f, 1f), 18);
                    Sfx.Effect("Recoger_Vida", 0.7f);
                    SpeedBanner.Show("¡VACUNA!", new Color(0.5f, 0.85f, 1f), 1f);
                    GameplayEvents.RaiseMessage("VACUNA: tus anticuerpos reconocen al poliovirus. 12 s sin parálisis y tus disparos le hacen más daño.");
                    continue;
                }
                if (o.data.kind == SurfPickup.Kind.Heal)
                {
                    player.Health.Heal(HealAmount);
                    ParticleFX.Play(ParticleFX.Kind.Heal, center, new Color(0.5f, 1f, 0.6f), 20);
                    Sfx.Effect("Recoger_Vida", 0.8f);
                    SpeedBanner.Show("+VIDA", new Color(0.5f, 1f, 0.68f), 0.8f);
                    continue;
                }
                if (o.data.kind == SurfPickup.Kind.Anesthetic)
                {
                    SilenceDischarges(AnesthesiaSeconds);
                    ParticleFX.Play(ParticleFX.Kind.Sparkle, o.pos, new Color(0.55f, 0.88f, 1f), 22);
                    Sfx.Effect("Recoger_Vida", 0.6f);
                    SpeedBanner.Show($"¡ANESTESIA! {Mathf.RoundToInt(AnesthesiaLeft)} s", new Color(0.55f, 0.88f, 1f), 1.2f);
                    GameplayEvents.RaiseMessage("ANESTÉSICO: bloquea los canales de sodio de la fibra, como la lidocaína del dentista. Las DESCARGAS se apagan un rato.");
                    continue;
                }
                if (o.data.kind == SurfPickup.Kind.Capsid)
                {
                    Enemies.PolioBoss boss = Enemies.PolioBoss.Current;
                    if (boss != null) boss.BreakCapsid(CapsidBonus);
                    ParticleFX.Play(ParticleFX.Kind.Burst, o.pos, new Color(1f, 0.68f, 0.25f), 22);
                    Sfx.Effect("Escudo_Bloquea", 0.8f);
                    SpeedBanner.Show("¡SIN ESCUDO!", new Color(1f, 0.68f, 0.25f), 1.2f);
                    GameplayEvents.RaiseMessage("ANTICÁPSIDE: se mete en la cápside del virus y se le cae el escudo. Ahora sí le puedes bajar más vida: ¡dispárale!");
                    continue;
                }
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
                if (collected % 4 == 0) { player.Health.Heal(8f); ParticleFX.Play(ParticleFX.Kind.Heal, center, new Color(0.5f, 1f, 0.6f), 10); }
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
